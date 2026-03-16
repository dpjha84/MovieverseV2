using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Polly;
using Polly.RateLimit;

namespace Movieverse.Services;

public class TmdbRetryHandler : DelegatingHandler
{
    private readonly AsyncPolicy<HttpResponseMessage> _policy;
    private readonly ILogger<TmdbRetryHandler> _logger;

    public TmdbRetryHandler(ILogger<TmdbRetryHandler> logger)
    {
        _logger = logger;

        // Retry policy with exponential backoff and jitter. Also handle 429 (TooManyRequests).
        var retry = Policy<HttpResponseMessage>
            .Handle<HttpRequestException>()
            .OrResult(msg => ((int)msg.StatusCode) >= 500 || msg.StatusCode == HttpStatusCode.RequestTimeout || msg.StatusCode == HttpStatusCode.TooManyRequests)
            .WaitAndRetryAsync(3,
                retryAttempt =>
                {
                    // Exponential backoff base
                    var baseDelay = TimeSpan.FromSeconds(Math.Pow(2, retryAttempt));
                    // Add small jitter up to 1s
                    var jitter = TimeSpan.FromMilliseconds(Random.Shared.Next(0, 1000));
                    return baseDelay + jitter;
                },
                onRetry: (outcome, timespan, retryAttempt, context) =>
                {
                    try
                    {
                        if (outcome.Exception != null)
                            _logger?.LogWarning(outcome.Exception, "TMDb request failed. Retry {RetryAttempt} in {Delay}ms", retryAttempt, timespan.TotalMilliseconds);
                        else
                        {
                            var status = (int)outcome.Result.StatusCode;
                            var reason = outcome.Result.ReasonPhrase;
                            // Log Retry-After if present
                            if (outcome.Result.Headers?.RetryAfter != null)
                            {
                                _logger?.LogWarning("TMDb returned {Status} {Reason} with Retry-After header. Retry {RetryAttempt} in {Delay}ms", status, reason, retryAttempt, timespan.TotalMilliseconds);
                            }
                            else
                            {
                                _logger?.LogWarning("TMDb request returned {Status} {Reason}. Retry {RetryAttempt} in {Delay}ms", status, reason, retryAttempt, timespan.TotalMilliseconds);
                            }
                        }
                    }
                    catch { }
                });

        // Circuit breaker: open after 5 consecutive failures, reset after 30s
        var circuit = Policy<HttpResponseMessage>
            .Handle<HttpRequestException>()
            .OrResult(msg => ((int)msg.StatusCode) >= 500 || msg.StatusCode == HttpStatusCode.RequestTimeout || msg.StatusCode == HttpStatusCode.TooManyRequests)
            .CircuitBreakerAsync(5, TimeSpan.FromSeconds(30),
                onBreak: (outcome, breakDelay) => _logger?.LogWarning("TMDb circuit breaker opened for {Delay}ms due to {Outcome}", breakDelay.TotalMilliseconds, outcome.Exception ?? (object)outcome.Result?.StatusCode),
                onReset: () => _logger?.LogInformation("TMDb circuit breaker reset"),
                onHalfOpen: () => _logger?.LogInformation("TMDb circuit breaker half-open: testing"));

        _policy = Policy.WrapAsync(circuit, retry);
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        return _policy.ExecuteAsync(ct => base.SendAsync(request, ct), cancellationToken);
    }
}
