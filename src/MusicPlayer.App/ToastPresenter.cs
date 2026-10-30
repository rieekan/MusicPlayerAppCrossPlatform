namespace MusicPlayer.App;

// A short message at the bottom of a page that fades on its own (the Android app's Toast),
// so a background check that failed says why without blocking the screen.
public sealed class ToastPresenter
{
    private readonly Border _box;
    private readonly Label _text;
    private int _shown;

    // root is the page's outermost Grid; the message is laid over all its rows.
    public ToastPresenter(Grid root)
    {
        _text = new Label { TextColor = Palette.White, FontSize = 14, LineBreakMode = LineBreakMode.WordWrap };
        _box = new Border
        {
            Content = _text,
            BackgroundColor = Color.FromArgb("#E0202020"),
            StrokeThickness = 0,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 18 },
            Padding = new Thickness(16, 10),
            Margin = new Thickness(24, 0, 24, 48),
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.End,
            InputTransparent = true,
            IsVisible = false,
            ZIndex = 100,
        };
        root.Add(_box);
        Grid.SetRowSpan(_box, Math.Max(1, root.RowDefinitions.Count));
        Grid.SetColumnSpan(_box, Math.Max(1, root.ColumnDefinitions.Count));
    }

    public async void Show(string message, bool longer = false)
    {
        int mine = ++_shown;
        _text.Text = message;
        _box.Opacity = 1;
        _box.IsVisible = true;
        await Task.Delay(longer ? 3500 : 2000);
        if (mine != _shown) return;
        await _box.FadeTo(0, 250);
        if (mine == _shown) _box.IsVisible = false;
    }
}
