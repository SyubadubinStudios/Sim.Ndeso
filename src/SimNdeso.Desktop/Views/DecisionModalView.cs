using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using SimNdeso.Core.Localization;
using SimNdeso.Core.Models;
using SimNdeso.Desktop.Theme;

namespace SimNdeso.Desktop.Views;

/// <summary>
/// Editorial Kepala Desa Dilemma Modal displaying bespoke Rodin MCP portraits
/// (Carik Desa or Kuburan RW 04 Pocong folklore card) and meaningful decree choices.
/// </summary>
public sealed class DecisionModalView : Grid
{
    private readonly Bitmap _advisorBmp;
    private readonly Bitmap _pocongBmp;
    private readonly Action<string> _onResolve;

    public DecisionModalView(Action<string> onResolve)
    {
        _onResolve = onResolve;
        _advisorBmp = NusantaraTheme.LoadAssetBitmap("advisor-lurah.png");
        _pocongBmp = NusantaraTheme.LoadAssetBitmap("mystical-pocong.png");
        IsVisible = false;
        Background = new SolidColorBrush(Color.FromArgb(178, 8, 6, 4));
    }

    public void Show(DecisionEvent ev, Language lang)
    {
        Children.Clear();

        var grid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("220,*"),
            MaxWidth = 820
        };

        // Artwork frame
        var artFrame = new Border
        {
            Width = 204,
            Height = 256,
            CornerRadius = new CornerRadius(14),
            ClipToBounds = true,
            BorderBrush = ev.UseMysticalArtwork ? NusantaraTheme.SpectralJadeBrush : NusantaraTheme.BrassGoldBrush,
            BorderThickness = new Thickness(1.6),
            Margin = new Thickness(0, 0, 18, 0),
            VerticalAlignment = VerticalAlignment.Center,
            Child = new Image
            {
                Source = ev.UseMysticalArtwork ? _pocongBmp : _advisorBmp,
                Stretch = Stretch.UniformToFill
            }
        };
        Grid.SetColumn(artFrame, 0);
        grid.Children.Add(artFrame);

        // Editorial right copy & choice list
        var right = new StackPanel { Spacing = 10, VerticalAlignment = VerticalAlignment.Center };
        right.Children.Add(NusantaraTheme.Eyebrow(
            Loc.T(lang, ev.TagId, ev.TagEn),
            ev.UseMysticalArtwork ? NusantaraTheme.SpectralJadeBrush : NusantaraTheme.BrassBrightBrush));
        right.Children.Add(NusantaraTheme.Heading(Loc.T(lang, ev.TitleId, ev.TitleEn), 22));
        right.Children.Add(new TextBlock
        {
            Text = Loc.T(lang, ev.BodyId, ev.BodyEn),
            FontFamily = NusantaraTheme.BodyFont,
            FontSize = 13.5,
            Foreground = NusantaraTheme.LontarSubBrush,
            TextWrapping = TextWrapping.Wrap,
            LineHeight = 21
        });

        var choicesStack = new StackPanel { Spacing = 8, Margin = new Thickness(0, 8, 0, 0) };
        foreach (var ch in ev.Choices)
        {
            var c = ch;
            var body = new StackPanel { Spacing = 2 };
            body.Children.Add(new TextBlock
            {
                Text = Loc.T(lang, c.LabelId, c.LabelEn),
                FontFamily = NusantaraTheme.BodyFont,
                FontSize = 13.5,
                FontWeight = FontWeight.Bold,
                Foreground = NusantaraTheme.LontarTextBrush
            });
            body.Children.Add(new TextBlock
            {
                Text = Loc.T(lang, c.EffectHintId, c.EffectHintEn),
                FontFamily = NusantaraTheme.MonoFont,
                FontSize = 11,
                Foreground = NusantaraTheme.BrassBrightBrush
            });

            var btn = new Button
            {
                Content = body,
                Background = NusantaraTheme.TeakElevatedBrush,
                BorderBrush = NusantaraTheme.Brush(NusantaraTheme.BrassGold, 0.55),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(14, 9),
                HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Left,
                Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Hand)
            };
            btn.Classes.Add("pill-secondary");
            btn.Click += (_, _) =>
            {
                IsVisible = false;
                _onResolve(c.Id);
            };
            choicesStack.Children.Add(btn);
        }
        right.Children.Add(choicesStack);

        Grid.SetColumn(right, 1);
        grid.Children.Add(right);

        var card = NusantaraTheme.DoubleBezel(grid, outerRadius: 22, innerPadding: new Thickness(22, 20),
            rimBrush: ev.UseMysticalArtwork ? NusantaraTheme.SpectralJadeBrush : NusantaraTheme.BrassGoldBrush);
        card.HorizontalAlignment = HorizontalAlignment.Center;
        card.VerticalAlignment = VerticalAlignment.Center;
        Children.Add(card);
        IsVisible = true;
    }
}
