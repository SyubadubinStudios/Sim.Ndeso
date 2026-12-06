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
/// Full-bleed atmospheric Nusantara title &amp; scenario selector featuring the Rodin MCP
/// twilight kampung diorama, burnished brass crest emblem, bilingual toggle, and studio attribution.
/// </summary>
public sealed class TitleOverlayView : Grid
{
    private readonly Bitmap _heroBmp;
    private readonly Bitmap _iconBmp;
    private readonly Action<ScenarioId> _onStartScenario;
    private readonly Action _onLoadSave;
    private readonly Action<Language> _onChangeLanguage;
    private readonly Action _onExitGame;
    private readonly Action _onResume;
    private Language _lang;
    private bool _hasActiveSession;

    public TitleOverlayView(
        Language initialLang,
        Action<ScenarioId> onStartScenario,
        Action onLoadSave,
        Action<Language> onChangeLanguage,
        Action onExitGame,
        Action onResume)
    {
        _lang = initialLang;
        _onStartScenario = onStartScenario;
        _onLoadSave = onLoadSave;
        _onChangeLanguage = onChangeLanguage;
        _onExitGame = onExitGame;
        _onResume = onResume;
        _heroBmp = NusantaraTheme.LoadAssetBitmap("simndeso-hero.png");
        _iconBmp = NusantaraTheme.LoadAssetBitmap("simndeso-icon.png");

        Rebuild();
    }

    public void SetHasActiveSession(bool active)
    {
        if (_hasActiveSession == active) return;
        _hasActiveSession = active;
        Rebuild();
    }

    public void SetLanguage(Language lang)
    {
        _lang = lang;
        Rebuild();
    }

    private void Rebuild()
    {
        Children.Clear();

        // 1. Full-bleed Rodin MCP Key Art backdrop
        Children.Add(new Image
        {
            Source = _heroBmp,
            Stretch = Stretch.UniformToFill,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch
        });

        // 2. Editorial dark smoked-teak gradient veil for razor-sharp typography legibility
        Children.Add(new Border
        {
            Background = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
                GradientStops =
                {
                    new GradientStop(Color.FromArgb(236, 17, 13, 10), 0.0),
                    new GradientStop(Color.FromArgb(196, 22, 16, 12), 0.48),
                    new GradientStop(Color.FromArgb(148, 14, 18, 20), 1.0)
                }
            }
        });

        // 3. Asymmetric Editorial Split layout (Typography & Crest Left | Scenario Cards Right)
        var contentGrid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("1.15*,1*"),
            Margin = new Thickness(56, 44, 56, 36),
            MaxWidth = 1280,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };

        // Left Thesis Hero Column
        var leftStack = new StackPanel { Spacing = 18, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 36, 0) };

        var headerRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 18, VerticalAlignment = VerticalAlignment.Center };
        headerRow.Children.Add(new Border
        {
            Width = 86,
            Height = 86,
            CornerRadius = new CornerRadius(43),
            ClipToBounds = true,
            BorderBrush = NusantaraTheme.BrassGoldBrush,
            BorderThickness = new Thickness(2.2),
            BoxShadow = new BoxShadows(new BoxShadow { Blur = 24, Color = Color.FromArgb(150, 221, 167, 66) }),
            Child = new Image { Source = _iconBmp, Stretch = Stretch.UniformToFill }
        });

        var titlePair = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Spacing = 2 };
        titlePair.Children.Add(NusantaraTheme.Eyebrow(
            Loc.T(_lang, "SYUBADUBIN STUDIOS · NUSANTARA CITY BUILDER", "SYUBADUBIN STUDIOS · NUSANTARA CITY BUILDER"),
            NusantaraTheme.BrassBrightBrush));
        titlePair.Children.Add(new TextBlock
        {
            Text = "SIM NDESO",
            FontFamily = NusantaraTheme.DisplayFont,
            FontSize = 52,
            FontWeight = FontWeight.Black,
            LetterSpacing = 2,
            Foreground = NusantaraTheme.LontarTextBrush
        });
        headerRow.Children.Add(titlePair);
        leftStack.Children.Add(headerRow);

        leftStack.Children.Add(new TextBlock
        {
            Text = Loc.T(_lang,
                "“Bangun kampung, hadapi takdir, kelola warga...\ndan jangan lupa, ada pocong di kuburan RW 04.”",
                "“Build the village, face destiny, guide your citizens...\nand don't forget, there's a Pocong in RW 04 Graveyard.”"),
            FontFamily = NusantaraTheme.DisplayFont,
            FontStyle = FontStyle.Italic,
            FontSize = 20,
            Foreground = NusantaraTheme.BrassBrightBrush,
            TextWrapping = TextWrapping.Wrap,
            LineHeight = 29
        });

        leftStack.Children.Add(new TextBlock
        {
            Text = Loc.T(_lang,
                "Kelola ekonomi komoditas, tuntutan RT/RW, budaya 17-an, Pilkades, gosip Grup WA, hingga ronda malam menghadapi fenomena mistis & UFO dalam simulasi 2D isometrik bertenaga .NET 10 + Blitz.Net.",
                "Balance dynamic crop markets, RT/RW neighborhood demands, cultural festivals, Pilkades elections, WhatsApp rumors, and nighttime Ronda patrols against Nusantara spirits & UFOs — powered by .NET 10 + Blitz.Net."),
            FontFamily = NusantaraTheme.BodyFont,
            FontSize = 14,
            Foreground = NusantaraTheme.LontarSubBrush,
            TextWrapping = TextWrapping.Wrap,
            LineHeight = 22
        });

        // Feature badges row
        var pills = new WrapPanel { Margin = new Thickness(0, 4, 0, 4) };
        string[] tags = _lang == Language.Indonesian
            ? ["48 Bangunan Nusantara", "Kalender Weton & Kliwon", "6 Makhluk Mistis & UFO", "Pilkades & Grup WA", "Gamelan Prosedural"]
            : ["48 Nusantara Structures", "Javanese Weton Cycle", "6 Spirits & UFOs", "Pilkades & Rumor Feed", "Procedural Gamelan"];
        foreach (var tag in tags)
        {
            pills.Children.Add(new Border
            {
                Background = NusantaraTheme.Brush(NusantaraTheme.TeakElevated, 0.9),
                BorderBrush = NusantaraTheme.Brush(NusantaraTheme.BrassGold, 0.45),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(999),
                Padding = new Thickness(11, 5),
                Margin = new Thickness(0, 0, 8, 8),
                Child = new TextBlock { Text = tag, FontFamily = NusantaraTheme.MonoFont, FontSize = 11, Foreground = NusantaraTheme.LontarTextBrush }
            });
        }
        leftStack.Children.Add(pills);

        // Action row (Resume + Load Saved + Language switcher + Exit Game)
        var actionRow = new WrapPanel { Margin = new Thickness(0, 6, 0, 0) };
        if (_hasActiveSession)
        {
            var resumeBtn = NusantaraTheme.PillButton(
                Loc.T(_lang, "▶ Lanjutkan Desa", "▶ Resume Village"),
                _onResume, primary: true, fontSize: 13);
            resumeBtn.Margin = new Thickness(0, 0, 10, 8);
            actionRow.Children.Add(resumeBtn);
        }
        var loadBtn = NusantaraTheme.PillButton(
            Loc.T(_lang, "📂 Muat Desa Tersimpan", "📂 Load Saved Village"),
            _onLoadSave, primary: false, fontSize: 13);
        loadBtn.Margin = new Thickness(0, 0, 10, 8);
        actionRow.Children.Add(loadBtn);

        var langBtn = NusantaraTheme.PillButton(
            _lang == Language.Indonesian ? "🌐 ID / EN" : "🌐 EN / ID",
            () => _onChangeLanguage(_lang == Language.Indonesian ? Language.English : Language.Indonesian),
            primary: false, fontSize: 13);
        langBtn.Margin = new Thickness(0, 0, 10, 8);
        actionRow.Children.Add(langBtn);

        var exitBtn = NusantaraTheme.PillButton(
            Loc.T(_lang, "⏻ Keluar Game", "⏻ Exit Game"),
            _onExitGame, primary: false,
            accentBg: NusantaraTheme.Brush(NusantaraTheme.GentengRed, 0.28),
            fontSize: 13);
        exitBtn.BorderBrush = NusantaraTheme.GentengRedBrush;
        exitBtn.Foreground = NusantaraTheme.LontarTextBrush;
        exitBtn.Margin = new Thickness(0, 0, 0, 8);
        actionRow.Children.Add(exitBtn);
        leftStack.Children.Add(actionRow);

        // Proud developer & studio credit
        leftStack.Children.Add(new Border
        {
            Margin = new Thickness(0, 12, 0, 0),
            Padding = new Thickness(14, 10),
            CornerRadius = new CornerRadius(12),
            Background = NusantaraTheme.Brush(NusantaraTheme.TeakOuter, 0.85),
            BorderBrush = NusantaraTheme.Brush(NusantaraTheme.BrassGold, 0.35),
            BorderThickness = new Thickness(1),
            Child = new TextBlock
            {
                Text = Loc.T(_lang,
                    "Dibuat oleh Ariana Mischa Fadhila dari Syubadubin Studios  ·  .NET 10 + Avalonia UI + Blitz.Net",
                    "Created by Ariana Mischa Fadhila from Syubadubin Studios  ·  .NET 10 + Avalonia UI + Blitz.Net"),
                FontFamily = NusantaraTheme.MonoFont,
                FontSize = 11.5,
                Foreground = NusantaraTheme.BrassBrightBrush,
                TextWrapping = TextWrapping.Wrap
            }
        });

        Grid.SetColumn(leftStack, 0);
        contentGrid.Children.Add(leftStack);

        // Right Column: Double-Bezel Scenario Launcher Card
        var rightContent = new StackPanel { Spacing = 12 };
        rightContent.Children.Add(NusantaraTheme.Eyebrow(Loc.T(_lang, "PILIH SKEMA PEMERINTAHAN DESA", "SELECT STARTING VILLAGE SCENARIO")));
        rightContent.Children.Add(NusantaraTheme.Heading(Loc.T(_lang, "Mulai Masa Jabatan Kepala Desa", "Begin Your Term as Village Head"), 21));

        rightContent.Children.Add(BuildScenarioCard(
            ScenarioId.Sukamaju,
            Loc.T(_lang, "Desa Sukamaju (Direkomendasikan)", "Desa Sukamaju (Recommended)"),
            Loc.T(_lang, "Kampung seimbang di tepi Kali Ndeso dengan sawah, warung kopi, Pos Kamling, dan Kuburan RW 04.",
                         "Balanced riverside kampung with paddies, warung kopi, Night Watch, and RW 04 Graveyard."),
            "Rp 12,5 jt", NusantaraTheme.BrassGold, recommended: true));

        rightContent.Children.Add(BuildScenarioCard(
            ScenarioId.KeramatRw04,
            Loc.T(_lang, "Desa Keramat RW 04 · Tantangan Mistis", "Keramat RW 04 · Mystical Challenge"),
            Loc.T(_lang, "Dimulai tepat saat Malam Jumat Kliwon berkabut! Pocong & Kuntilanak sudah berkeliaran!",
                         "Starts right at foggy Jumat Kliwon night! Pocong & Kuntilanak are already roaming!"),
            "Rp 10,0 jt", NusantaraTheme.SpectralJade));

        rightContent.Children.Add(BuildScenarioCard(
            ScenarioId.TaniMakmur,
            Loc.T(_lang, "Desa Tani Makmur · Jalur Agropolitan", "Tani Makmur · Agropolitan Path"),
            Loc.T(_lang, "Lahan subur luas siap panen raya padi, cabai rawit, bawang, sapi & kolam lele.",
                         "Expansive fertile lowlands primed for paddy, chili, cattle & fishpond boom."),
            "Rp 14,0 jt", NusantaraTheme.PaddyGreen));

        rightContent.Children.Add(BuildScenarioCard(
            ScenarioId.SandboxSultan,
            Loc.T(_lang, "Sandbox Sultan Nusantara", "Nusantara Sultan Sandbox"),
            Loc.T(_lang, "Dana Desa melimpah (Rp 99,9 jt) + Alun-Alun, Masjid Agung & Pasar Malam langsung berdiri!",
                         "Abundant Rp 99.9M treasury + Alun-Alun, Grand Mosque & Pasar Malam ready from day one!"),
            "Rp 99,9 jt", NusantaraTheme.SkyCyan));

        var rightCard = NusantaraTheme.DoubleBezel(rightContent, outerRadius: 20, innerPadding: new Thickness(18, 16));
        rightCard.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(rightCard, 1);
        contentGrid.Children.Add(rightCard);

        Children.Add(contentGrid);
    }

    private Button BuildScenarioCard(ScenarioId id, string title, string desc, string budget, Color accent, bool recommended = false)
    {
        var row = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        var textCol = new StackPanel { Spacing = 3 };
        textCol.Children.Add(new TextBlock
        {
            Text = title,
            FontFamily = NusantaraTheme.BodyFont,
            FontSize = 14.5,
            FontWeight = FontWeight.Bold,
            Foreground = recommended ? NusantaraTheme.BrassBrightBrush : NusantaraTheme.LontarTextBrush
        });
        textCol.Children.Add(new TextBlock
        {
            Text = desc,
            FontFamily = NusantaraTheme.BodyFont,
            FontSize = 12,
            Foreground = NusantaraTheme.LontarSubBrush,
            TextWrapping = TextWrapping.Wrap
        });
        Grid.SetColumn(textCol, 0);
        row.Children.Add(textCol);

        // Button-in-Button trailing brass badge!
        var rightPill = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Right, Spacing = 4, Margin = new Thickness(12, 0, 0, 0) };
        rightPill.Children.Add(new Border
        {
            Background = NusantaraTheme.Brush(accent, 0.18),
            BorderBrush = NusantaraTheme.Brush(accent, 0.7),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(999),
            Padding = new Thickness(9, 3),
            Child = new TextBlock { Text = budget, FontFamily = NusantaraTheme.MonoFont, FontSize = 11, FontWeight = FontWeight.Bold, Foreground = NusantaraTheme.Brush(accent) }
        });
        rightPill.Children.Add(new TextBlock
        {
            Text = Loc.T(_lang, "MAIN →", "PLAY →"),
            FontFamily = NusantaraTheme.MonoFont,
            FontSize = 10.5,
            FontWeight = FontWeight.Bold,
            HorizontalAlignment = HorizontalAlignment.Right,
            Foreground = NusantaraTheme.BrassBrightBrush
        });
        Grid.SetColumn(rightPill, 1);
        row.Children.Add(rightPill);

        var btn = new Button
        {
            Content = row,
            Background = NusantaraTheme.Brush(recommended ? NusantaraTheme.TeakHover : NusantaraTheme.TeakElevated, 0.92),
            BorderBrush = NusantaraTheme.Brush(recommended ? NusantaraTheme.BrassGold : NusantaraTheme.TeakRim, recommended ? 0.9 : 0.7),
            BorderThickness = new Thickness(recommended ? 1.5 : 1),
            CornerRadius = new CornerRadius(14),
            Padding = new Thickness(14, 11),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Hand)
        };
        btn.Classes.Add("pill-secondary");
        btn.Click += (_, _) => _onStartScenario(id);
        return btn;
    }
}
