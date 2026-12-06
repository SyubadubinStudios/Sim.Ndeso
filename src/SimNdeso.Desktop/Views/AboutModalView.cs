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
/// About, Controls &amp; Syubadubin Studios Credits Modal.
/// </summary>
public sealed class AboutModalView : Grid
{
    private readonly Bitmap _iconBmp;

    public AboutModalView()
    {
        _iconBmp = NusantaraTheme.LoadAssetBitmap("simndeso-icon.png");
        IsVisible = false;
        Background = new SolidColorBrush(Color.FromArgb(176, 8, 6, 4));
    }

    public void Show(Language lang)
    {
        Children.Clear();

        var stack = new StackPanel { Spacing = 14, MaxWidth = 540 };
        var top = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 16, VerticalAlignment = VerticalAlignment.Center };
        top.Children.Add(new Border
        {
            Width = 68, Height = 68, CornerRadius = new CornerRadius(34), ClipToBounds = true,
            BorderBrush = NusantaraTheme.BrassGoldBrush, BorderThickness = new Thickness(2),
            Child = new Image { Source = _iconBmp, Stretch = Stretch.UniformToFill }
        });
        var titleCol = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Spacing = 2 };
        titleCol.Children.Add(NusantaraTheme.Eyebrow("SYUBADUBIN STUDIOS · v1.2.0"));
        titleCol.Children.Add(NusantaraTheme.Heading("Sim Ndeso", 26));
        top.Children.Add(titleCol);
        stack.Children.Add(top);

        stack.Children.Add(new TextBlock
        {
            Text = Loc.T(lang,
                "Dibuat oleh Ariana Mischa Fadhila dari Syubadubin Studios.",
                "Created by Ariana Mischa Fadhila from Syubadubin Studios."),
            FontFamily = NusantaraTheme.DisplayFont,
            FontSize = 17,
            FontWeight = FontWeight.Bold,
            Foreground = NusantaraTheme.BrassBrightBrush
        });

        stack.Children.Add(new TextBlock
        {
            Text = Loc.T(lang,
                "City builder 2D isometrik kampung Indonesia yang memadukan simulasi ekonomi, RT/RW, budaya Nusantara, Pilkades, gosip Grup WA, dan fenomena mistis Kuburan RW 04. Dibangun dengan .NET 10, Avalonia UI, dan Blitz.Net.",
                "An Indonesian village 2D isometric city builder blending dynamic commodity economics, RT/RW governance, Nusantara culture, Pilkades elections, WhatsApp gossip, and RW 04 mystical folklore. Built with .NET 10, Avalonia UI, and Blitz.Net."),
            FontFamily = NusantaraTheme.BodyFont,
            FontSize = 13,
            Foreground = NusantaraTheme.LontarSubBrush,
            TextWrapping = TextWrapping.Wrap,
            LineHeight = 20
        });

        var keys = new Border
        {
            Background = NusantaraTheme.TeakElevatedBrush,
            BorderBrush = NusantaraTheme.TeakRimBrush,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(14, 10),
            Child = new TextBlock
            {
                Text = Loc.T(lang,
                    "KONTROL PETA & PINTASAN:\n• Klik Kiri        : Bangun / Inspeksi / Bongkar petak\n• Klik Kanan Seret : Geser kamera peta (atau WASD / Panah)\n• Roda Mouse       : Zoom masuk / keluar peta\n• Tombol K         : Bunyikan Kentongan Ronda Malam!\n• Tombol G         : Tampilkan / sembunyikan grid petak\n• Spasi            : Jeda / Lanjutkan simulasi",
                    "MAP CONTROLS & SHORTCUTS:\n• Left Click       : Build / Inspect / Bulldoze tile\n• Right-Drag / WASD: Pan village camera\n• Mouse Wheel      : Zoom in / out\n• Key K            : Strike Kentongan Night-Watch Alarm!\n• Key G            : Toggle isometric tile grid\n• Space            : Pause / Resume simulation"),
                FontFamily = NusantaraTheme.MonoFont,
                FontSize = 11.5,
                Foreground = NusantaraTheme.LontarTextBrush,
                LineHeight = 19
            }
        };
        stack.Children.Add(keys);

        var closeBtn = NusantaraTheme.PillButton(Loc.T(lang, "Tutup", "Close"), () => IsVisible = false, primary: true);
        closeBtn.HorizontalAlignment = HorizontalAlignment.Right;
        stack.Children.Add(closeBtn);

        var card = NusantaraTheme.DoubleBezel(stack, outerRadius: 20, innerPadding: new Thickness(22, 20), rimBrush: NusantaraTheme.BrassGoldBrush);
        card.HorizontalAlignment = HorizontalAlignment.Center;
        card.VerticalAlignment = VerticalAlignment.Center;
        Children.Add(card);
        IsVisible = true;
    }
}
