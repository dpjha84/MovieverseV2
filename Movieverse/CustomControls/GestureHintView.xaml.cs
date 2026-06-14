namespace Movieverse.CustomControls;

public partial class GestureHintView : ContentView
{
    private CancellationTokenSource _cts = new();

    public static readonly BindableProperty HintTextProperty =
        BindableProperty.Create(nameof(HintText), typeof(string),
            typeof(GestureHintView), "Swipe to explore");

    public static readonly BindableProperty HintTypeProperty =
        BindableProperty.Create(nameof(HintType), typeof(string),
            typeof(GestureHintView), "swipe");

    public string HintText
    {
        get => (string)GetValue(HintTextProperty);
        set => SetValue(HintTextProperty, value);
    }

    public string HintType
    {
        get => (string)GetValue(HintTypeProperty);
        set => SetValue(HintTypeProperty, value);
    }

    public GestureHintView()
    {
        InitializeComponent();
        BackgroundColor = Colors.Transparent;
    }

    public async Task ShowAsync()
    {
        _cts = new CancellationTokenSource();
        IsVisible = true;
        Opacity = 0;

        // Show correct container based on hint type
        if (HintType == "scroll")
        {
            ScrollHintLabel.Text = HintText;
            ScrollContainer.IsVisible = true;
            SwipeContainer.IsVisible = false;
        }
        else
        {
            HintLabel.Text = HintText;
            SwipeContainer.IsVisible = true;
            ScrollContainer.IsVisible = false;
        }

        await this.FadeToAsync(1, 300);
        await RunAnimation(_cts.Token);
        await DismissAsync();
    }

    public async Task DismissAsync()
    {
        _cts?.Cancel();
        await this.FadeToAsync(0, 300);
        IsVisible = false;

        // Reset positions
        HandLabel.TranslationX = 0;
        HandLabel.TranslationY = 0;
        ScrollHandLabel.TranslationY = 0;
    }

    private async Task RunAnimation(CancellationToken ct)
    {
        for (int i = 0; i < 3; i++)
        {
            if (ct.IsCancellationRequested) return;

            if (HintType == "scroll")
                await AnimateScrollDown(ct);
            else
                await AnimateSwipe(ct);

            await Task.Delay(400);
        }
    }

    private async Task AnimateSwipe(CancellationToken ct)
    {
        // ✅ Left to right — start from left, move to right
        HandLabel.TranslationX = -40;
        await HandLabel.TranslateToAsync(40, 0, 600, Easing.CubicInOut);
        await Task.Delay(200);
        HandLabel.TranslationX = -40;
    }

    private async Task AnimateScrollDown(CancellationToken ct)
    {
        ScrollHandLabel.TranslationY = -10;
        await ScrollHandLabel.TranslateToAsync(0, 20, 600, Easing.CubicInOut);
        await Task.Delay(200);
        ScrollHandLabel.TranslationY = -10;
    }
}