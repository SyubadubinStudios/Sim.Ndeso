using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Styling;

namespace SimNdeso.Desktop.Theme;

/// <summary>
/// Pendopo Teak &amp; Gamelan Brass design token system for Sim Ndeso.
/// Grounded in Indonesian Nusantara architectural materials: aged dark teakwood lacquer,
/// antique gamelan brass gold, emerald paddy fields, terracotta soka clay, and Malam Kliwon spectral jade.
/// </summary>
public static class NusantaraTheme
{
    // Core Material Palette
    public static readonly Color TeakVoid = Color.Parse("#110D0A");
    public static readonly Color TeakOuter = Color.Parse("#1A140F");
    public static readonly Color TeakSurface = Color.Parse("#231B14");
    public static readonly Color TeakElevated = Color.Parse("#2E241B");
    public static readonly Color TeakHover = Color.Parse("#3A2D22");
    public static readonly Color TeakRim = Color.Parse("#4A3A2B");

    public static readonly Color BrassGold = Color.Parse("#DDA742");
    public static readonly Color BrassBright = Color.Parse("#F6D076");
    public static readonly Color BrassDim = Color.Parse("#7E5F29");

    public static readonly Color PaddyGreen = Color.Parse("#52AA6A");
    public static readonly Color SpectralJade = Color.Parse("#56E3B8");
    public static readonly Color GentengRed = Color.Parse("#DF5C3C");
    public static readonly Color SkyCyan = Color.Parse("#52C4DF");
    public static readonly Color BatikViolet = Color.Parse("#B485F2");

    public static readonly Color LontarText = Color.Parse("#F5ECDD");
    public static readonly Color LontarSub = Color.Parse("#C4B49D");
    public static readonly Color LontarMuted = Color.Parse("#8E7F6B");

    // Typography Roles (distinctive pairing — no generic Arial/Roboto/Inter!)
    public static readonly FontFamily DisplayFont = new("Sitka Display, Georgia, Cambria, Serif");
    public static readonly FontFamily BodyFont = new("Bahnschrift, Segoe UI");
    public static readonly FontFamily MonoFont = new("Cascadia Mono, Consolas, Courier New");

    // Cached Brushes (zero redundant SolidColorBrush allocations)
    public static readonly IBrush TeakVoidBrush = new SolidColorBrush(TeakVoid);
    public static readonly IBrush TeakOuterBrush = new SolidColorBrush(TeakOuter, 0.94);
    public static readonly IBrush TeakSurfaceBrush = new SolidColorBrush(TeakSurface, 0.96);
    public static readonly IBrush TeakElevatedBrush = new SolidColorBrush(TeakElevated);
    public static readonly IBrush TeakRimBrush = new SolidColorBrush(TeakRim);
    public static readonly IBrush BrassGoldBrush = new SolidColorBrush(BrassGold);
    public static readonly IBrush BrassBrightBrush = new SolidColorBrush(BrassBright);
    public static readonly IBrush BrassDimBrush = new SolidColorBrush(BrassDim);
    public static readonly IBrush PaddyGreenBrush = new SolidColorBrush(PaddyGreen);
    public static readonly IBrush SpectralJadeBrush = new SolidColorBrush(SpectralJade);
    public static readonly IBrush GentengRedBrush = new SolidColorBrush(GentengRed);
    public static readonly IBrush SkyCyanBrush = new SolidColorBrush(SkyCyan);
    public static readonly IBrush LontarTextBrush = new SolidColorBrush(LontarText);
    public static readonly IBrush LontarSubBrush = new SolidColorBrush(LontarSub);
    public static readonly IBrush LontarMutedBrush = new SolidColorBrush(LontarMuted);

    public static IBrush Brush(Color c, double opacity = 1.0) => new SolidColorBrush(c, opacity);
    public static IBrush HexBrush(string hex, double opacity = 1.0) => new SolidColorBrush(Color.Parse(hex), opacity);

    public static Bitmap LoadAssetBitmap(string fileName)
        => new(AssetLoader.Open(new Uri($"avares://SimNdeso.Desktop/Assets/{fileName}")));

    /// <summary>
    /// Creates our signature "Double-Bezel" machined Pendopo wood-and-brass container:
    /// an outer smoked teak rim housing an inner concentric carved lacquer core.
    /// </summary>
    public static Border DoubleBezel(Control content, double outerRadius = 16, Thickness? innerPadding = null, IBrush? rimBrush = null)
    {
        double innerRadius = Math.Max(4, outerRadius - 3);
        var inner = new Border
        {
            Background = TeakSurfaceBrush,
            BorderBrush = Brush(BrassGold, 0.14),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(innerRadius),
            Padding = innerPadding ?? new Thickness(10, 8),
            Child = content
        };

        return new Border
        {
            Background = TeakOuterBrush,
            BorderBrush = rimBrush ?? Brush(TeakRim, 0.85),
            BorderThickness = new Thickness(1.2),
            CornerRadius = new CornerRadius(outerRadius),
            Padding = new Thickness(3),
            BoxShadow = new BoxShadows(new BoxShadow
            {
                Blur = 22,
                OffsetY = 8,
                Color = Color.FromArgb(130, 8, 6, 4)
            }),
            Child = inner
        };
    }

    public static TextBlock Eyebrow(string text, IBrush? foreground = null) => new()
    {
        Text = text.ToUpperInvariant(),
        FontFamily = MonoFont,
        FontSize = 10,
        FontWeight = FontWeight.SemiBold,
        LetterSpacing = 1.6,
        Foreground = foreground ?? BrassGoldBrush
    };

    public static TextBlock Heading(string text, double size = 18) => new()
    {
        Text = text,
        FontFamily = DisplayFont,
        FontSize = size,
        FontWeight = FontWeight.Bold,
        Foreground = LontarTextBrush,
        TextWrapping = TextWrapping.Wrap
    };

    public static TextBlock MonoValue(string text, double size = 13, IBrush? fg = null) => new()
    {
        Text = text,
        FontFamily = MonoFont,
        FontSize = size,
        FontWeight = FontWeight.SemiBold,
        Foreground = fg ?? LontarTextBrush
    };

    public static Button PillButton(string text, Action onClick, bool primary = false, IBrush? accentBg = null, double fontSize = 12)
    {
        var btn = new Button
        {
            Content = text,
            FontFamily = BodyFont,
            FontSize = fontSize,
            FontWeight = primary ? FontWeight.Bold : FontWeight.SemiBold,
            Foreground = primary ? TeakVoidBrush : LontarTextBrush,
            Background = accentBg ?? (primary ? BrassGoldBrush : TeakElevatedBrush),
            BorderBrush = primary ? BrassBrightBrush : TeakRimBrush,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(999),
            Padding = new Thickness(12, 6),
            Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Hand),
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center
        };
        btn.Classes.Add(primary ? "pill-primary" : "pill-secondary");
        btn.Click += (_, _) => onClick();
        return btn;
    }

    public static void ApplyGlobalStyles(Application app)
    {
        app.Resources["SystemAccentColor"] = BrassGold;
        var smoothEase = new SplineEasing(0.32, 0.72, 0.0, 1.0);

        // Smooth interactive button micro-physics
        app.Styles.Add(new Style(x => x.OfType<Button>())
        {
            Setters =
            {
                new Setter(Animatable.TransitionsProperty, new Transitions
                {
                    new BrushTransition { Property = Border.BackgroundProperty, Duration = TimeSpan.FromMilliseconds(180), Easing = smoothEase },
                    new BrushTransition { Property = Border.BorderBrushProperty, Duration = TimeSpan.FromMilliseconds(180), Easing = smoothEase },
                    new DoubleTransition { Property = Visual.OpacityProperty, Duration = TimeSpan.FromMilliseconds(160), Easing = smoothEase }
                })
            }
        });

        app.Styles.Add(new Style(x => x.OfType<Button>().Class("pill-secondary").Class(":pointerover"))
        {
            Setters =
            {
                new Setter(Avalonia.Controls.Primitives.TemplatedControl.BackgroundProperty, Brush(TeakHover)),
                new Setter(Avalonia.Controls.Primitives.TemplatedControl.BorderBrushProperty, BrassGoldBrush)
            }
        });

        app.Styles.Add(new Style(x => x.OfType<Button>().Class("pill-primary").Class(":pointerover"))
        {
            Setters =
            {
                new Setter(Avalonia.Controls.Primitives.TemplatedControl.BackgroundProperty, BrassBrightBrush)
            }
        });

        app.Styles.Add(new Style(x => x.OfType<Button>().Class(":pressed"))
        {
            Setters =
            {
                new Setter(Visual.OpacityProperty, 0.86)
            }
        });
    }
}
