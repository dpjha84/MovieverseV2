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

    // "swipe" or "scroll"
    public string HintType
    {
        get => (string)GetValue(HintTypeProperty);
        set => SetValue(HintTypeProperty, value);
    }

    public GestureHintView()
    {
        InitializeComponent();
    }

    public async Task ShowAsync()
    {
        _cts = new CancellationTokenSource();
        HintLabel.Text = HintText;
        HandLabel.Text = HintType == "scroll" ? "👇" : "👆";
        IsVisible = true;
        Opacity = 0;

        await this.FadeTo(1, 300);
        await RunAnimation(_cts.Token);
        await DismissAsync();
    }

    public async Task DismissAsync()
    {
        _cts?.Cancel();
        await this.FadeTo(0, 300);
        IsVisible = false;
        HandLabel.TranslationX = 0;
        HandLabel.TranslationY = 0;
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
        HandLabel.TranslationX = 40;
        await HandLabel.TranslateTo(-40, 0, 600, Easing.CubicInOut);
        await Task.Delay(200);
        HandLabel.TranslationX = 40;
    }

    private async Task AnimateScrollDown(CancellationToken ct)
    {
        HandLabel.TranslationY = -20;
        await HandLabel.TranslateTo(0, 30, 600, Easing.CubicInOut);
        await Task.Delay(200);
        HandLabel.TranslationY = -20;
    }
}