using System.IO;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;
using Blitz.Net.Avalonia;
using SimNdeso.Core.Catalog;
using SimNdeso.Core.Localization;
using SimNdeso.Core.Models;
using SimNdeso.Core.Serialization;
using SimNdeso.Core.Simulation;
using SimNdeso.Desktop.Controls;
using SimNdeso.Desktop.Theme;
using SimNdeso.Desktop.Views;
using SimNdeso.Engine;

namespace SimNdeso.Desktop;

public sealed class MainWindow : Window
{
    private readonly SimNdesoGame _game;
    private readonly BlitzView _blitzView;
    private readonly MinimapControl _minimap;
    private readonly TitleOverlayView _titleOverlay;
    private readonly DecisionModalView _decisionModal;
    private readonly AboutModalView _aboutModal;
    private readonly Bitmap _iconBmp;

    private Language _lang = Language.Indonesian;
    private ZoneCategory _activeCategory = ZoneCategory.Pemukiman;
    private int _activeRightTab; // 0=Inspeksi, 1=RT/RW, 2=Pasar, 3=Pilkades, 4=Mistis/Budaya, 5=Takdir
    private bool _leftDockOpen = true;
    private bool _rightDockOpen = true;
    private readonly string? _captureDir;
    private readonly string _saveFilePath;

    // Live-updated HUD elements
    private readonly TextBlock _villageNameTxt = new();
    private readonly TextBlock _moneyTxt = new();
    private readonly TextBlock _netIncomeTxt = new();
    private readonly TextBlock _popTxt = new();
    private readonly TextBlock _happyTxt = new();
    private readonly TextBlock _moralTxt = new();
    private readonly TextBlock _secTxt = new();
    private readonly TextBlock _mysticTxt = new();
    private readonly TextBlock _wetonTxt = new();
    private readonly TextBlock _clockWeatherTxt = new();
    private Border _wetonBadge = null!;

    private readonly StackPanel _categoryWrap = new();
    private readonly StackPanel _buildingListPanel = new();
    private readonly StackPanel _rightTabButtons = new();
    private readonly StackPanel _rightContentPanel = new();
    private readonly StackPanel _gossipPanel = new();
    private readonly StackPanel _overlayBar = new();
    private readonly Border _toastBorder = new();
    private readonly TextBlock _toastText = new();
    private Button _btnKentongan = null!;
    private Button _btnMute = null!;
    private Button _btnLang = null!;
    private Button _btnToolBuild = null!;
    private Button _btnToolInspect = null!;
    private Button _btnToolBulldoze = null!;
    private Border _leftDockShell = null!;
    private Border _rightDockShell = null!;
    private TextBlock _creditFooterTxt = null!;
    private TextBlock _topSubtitleTxt = null!;
    private TextBlock _leftHeaderTxt = null!;
    private TextBlock _rightHeaderTxt = null!;
    private TextBlock _gossipHeaderTxt = null!;
    private TextBlock _kentonganSubTxt = null!;
    private readonly Button[] _speedButtons = new Button[4];

    private readonly DispatcherTimer _uiTimer;
    private DateTime _toastHideAt;
    private bool _rightPanelDirty = true;

    public MainWindow(string[] args)
    {
        int capIdx = Array.IndexOf(args, "--capture-screenshots");
        _captureDir = capIdx >= 0 && capIdx + 1 < args.Length ? args[capIdx + 1] : null;

        _saveFilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "SyubadubinStudios", "SimNdeso", "village-save.json");

        _iconBmp = NusantaraTheme.LoadAssetBitmap("simndeso-icon.png");

        bool enableAudio = _captureDir is null; // Silent during automated headless/screenshot capture
        _game = new SimNdesoGame(new VillageSimulation(), enableHardwareAudio: enableAudio);
        _blitzView = new BlitzView
        {
            Game = _game,
            ScaleMode = ScaleMode.Resize,
            PixelScale = 1,
            IsRunning = true
        };
        _minimap = new MinimapControl(_game);

        Title = "Sim Ndeso — Syubadubin Studios";
        Icon = new WindowIcon(AssetLoader.Open(new Uri("avares://SimNdeso.Desktop/Assets/simndeso.ico")));
        Width = 1360;
        Height = 748;
        MinWidth = 1080;
        MinHeight = 660;
        Background = NusantaraTheme.TeakVoidBrush;
        FontFamily = NusantaraTheme.BodyFont;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        _titleOverlay = new TitleOverlayView(
            _lang,
            onStartScenario: StartScenario,
            onLoadSave: LoadVillageFromDisk,
            onChangeLanguage: SetLanguage,
            onExitGame: Close,
            onResume: () =>
            {
                if (_titleOverlay is not null) _titleOverlay.IsVisible = false;
                _blitzView.Focus();
            });

        _decisionModal = new DecisionModalView(choiceId =>
        {
            _game.Simulation.ResolveDecision(choiceId);
            _rightPanelDirty = true;
            RefreshHud();
            _blitzView.Focus();
        });

        _aboutModal = new AboutModalView();

        Content = BuildRootLayout();

        // Hook simulation & engine events cleanly back to UI thread
        _game.TileClicked += (_, _) => Dispatcher.UIThread.Post(() =>
        {
            _rightPanelDirty = true;
            RefreshHud();
        });
        _game.ActionFeedback += (idMsg, enMsg, isErr) => Dispatcher.UIThread.Post(() =>
            ShowToast(Loc.T(_lang, idMsg, enMsg), isErr));
        _game.Simulation.DecisionTriggered += ev => Dispatcher.UIThread.Post(() =>
            _decisionModal.Show(ev, _lang));
        _game.Simulation.StateChanged += () => _rightPanelDirty = true;

        _blitzView.Ticked += _ => _minimap.RefreshFromGame();

        // Smooth 250ms HUD sync timer (avoids touching Avalonia layout tree at 60 FPS!)
        _uiTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(260) };
        _uiTimer.Tick += (_, _) => RefreshHud();
        _uiTimer.Start();

        RebuildCategories();
        RebuildBuildingList();
        RebuildOverlayBar();
        RebuildRightTabs();
        RefreshHud();

        if (_captureDir is not null)
        {
            Opened += async (_, _) => await CaptureShowcaseScreenshotsAsync(_captureDir);
        }
    }

    private Control BuildRootLayout()
    {
        var root = new Grid();

        // Layer 0: Full-bleed Blitz.Net 2D Isometric Viewport
        root.Children.Add(_blitzView);

        // Layer 1: Floating Nusantara HUD Shell (non-blocking transparent grid)
        var hudGrid = new Grid
        {
            RowDefinitions = new RowDefinitions("Auto,*,Auto"),
            ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"),
            Margin = new Thickness(12, 10, 12, 10)
        };

        // TOP FLOATING PENDOPO BAR
        var topBar = BuildTopPendopoBar();
        Grid.SetRow(topBar, 0);
        Grid.SetColumnSpan(topBar, 3);
        hudGrid.Children.Add(topBar);

        // LEFT FLOATING BUILD DOCK
        _leftDockShell = BuildLeftBuildDock();
        Grid.SetRow(_leftDockShell, 1);
        Grid.SetColumn(_leftDockShell, 0);
        hudGrid.Children.Add(_leftDockShell);

        // CENTER TOAST BANNER
        _toastBorder.Background = NusantaraTheme.Brush(NusantaraTheme.TeakOuter, 0.94);
        _toastBorder.BorderBrush = NusantaraTheme.BrassGoldBrush;
        _toastBorder.BorderThickness = new Thickness(1.2);
        _toastBorder.CornerRadius = new CornerRadius(999);
        _toastBorder.Padding = new Thickness(18, 8);
        _toastBorder.HorizontalAlignment = HorizontalAlignment.Center;
        _toastBorder.VerticalAlignment = VerticalAlignment.Top;
        _toastBorder.Margin = new Thickness(0, 14, 0, 0);
        _toastBorder.IsVisible = false;
        _toastBorder.IsHitTestVisible = false;
        _toastText.FontFamily = NusantaraTheme.BodyFont;
        _toastText.FontSize = 13;
        _toastText.FontWeight = FontWeight.SemiBold;
        _toastText.Foreground = NusantaraTheme.LontarTextBrush;
        _toastBorder.Child = _toastText;
        Grid.SetRow(_toastBorder, 1);
        Grid.SetColumn(_toastBorder, 1);
        hudGrid.Children.Add(_toastBorder);

        // RIGHT FLOATING BALAI DESA COMMAND DRAWER
        _rightDockShell = BuildRightBalaiDrawer();
        Grid.SetRow(_rightDockShell, 1);
        Grid.SetColumn(_rightDockShell, 2);
        hudGrid.Children.Add(_rightDockShell);

        // BOTTOM FLOATING COMMAND STRIP (Minimap | Grup WA + Kentongan | Overlays + Credit)
        var bottomBar = BuildBottomStrip();
        Grid.SetRow(bottomBar, 2);
        Grid.SetColumnSpan(bottomBar, 3);
        hudGrid.Children.Add(bottomBar);

        root.Children.Add(hudGrid);

        // Layer 2: Interactive Decision Modal
        root.Children.Add(_decisionModal);

        // Layer 3: About / Credits Modal
        root.Children.Add(_aboutModal);

        // Layer 4: Full-bleed Title & Scenario Screen (visible on startup!)
        root.Children.Add(_titleOverlay);

        return root;
    }

    // ==================== TOP PENDOPO BAR ====================

    private Border BuildTopPendopoBar()
    {
        var dock = new DockPanel { LastChildFill = true };

        // Left: Crest + Village Title + Home Button
        var left = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, VerticalAlignment = VerticalAlignment.Center };
        var crestBtn = new Button
        {
            Padding = new Thickness(0),
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Cursor = new Cursor(StandardCursorType.Hand),
            Content = new Border
            {
                Width = 38, Height = 38, CornerRadius = new CornerRadius(19), ClipToBounds = true,
                BorderBrush = NusantaraTheme.BrassGoldBrush, BorderThickness = new Thickness(1.6),
                Child = new Image { Source = _iconBmp, Stretch = Stretch.UniformToFill }
            }
        };
        crestBtn.Click += (_, _) =>
        {
            _titleOverlay.SetHasActiveSession(true);
            _titleOverlay.IsVisible = true;
        };
        left.Children.Add(crestBtn);

        var titleCol = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Spacing = 0 };
        _villageNameTxt.FontFamily = NusantaraTheme.DisplayFont;
        _villageNameTxt.FontSize = 16;
        _villageNameTxt.FontWeight = FontWeight.Bold;
        _villageNameTxt.Foreground = NusantaraTheme.BrassBrightBrush;
        titleCol.Children.Add(_villageNameTxt);
        _topSubtitleTxt = NusantaraTheme.Eyebrow("SIM NDESO · KEPALA DESA", NusantaraTheme.LontarMutedBrush);
        titleCol.Children.Add(_topSubtitleTxt);
        left.Children.Add(titleCol);
        DockPanel.SetDock(left, Dock.Left);
        dock.Children.Add(left);

        // Right: Speed, Save, Audio, Lang, About
        var right = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, VerticalAlignment = VerticalAlignment.Center };

        (string label, float spd)[] speeds = [("⏸", 0f), ("1x", 1f), ("2x", 2.2f), ("4x", 4.5f)];
        for (int i = 0; i < speeds.Length; i++)
        {
            int idx = i;
            float s = speeds[i].spd;
            var b = NusantaraTheme.PillButton(speeds[i].label, () => SetSpeed(s, idx), primary: idx == 1, fontSize: 11);
            b.Padding = new Thickness(9, 4);
            _speedButtons[i] = b;
            right.Children.Add(b);
        }

        _btnMute = NusantaraTheme.PillButton("🔊", ToggleMute, fontSize: 12);
        _btnMute.Padding = new Thickness(9, 4);
        right.Children.Add(_btnMute);

        var btnSave = NusantaraTheme.PillButton("💾", SaveVillageToDisk, fontSize: 12);
        btnSave.Padding = new Thickness(9, 4);
        right.Children.Add(btnSave);

        _btnLang = NusantaraTheme.PillButton("ID", () => SetLanguage(_lang == Language.Indonesian ? Language.English : Language.Indonesian), fontSize: 11);
        _btnLang.Padding = new Thickness(9, 4);
        right.Children.Add(_btnLang);

        var btnAbout = NusantaraTheme.PillButton("?", () => _aboutModal.Show(_lang), fontSize: 12);
        btnAbout.Padding = new Thickness(10, 4);
        right.Children.Add(btnAbout);

        DockPanel.SetDock(right, Dock.Right);
        dock.Children.Add(right);

        // Center: Resource Chips + Signature Weton & Clock Medallion
        var center = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 10,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };

        center.Children.Add(BuildStatChip("💰", _moneyTxt, _netIncomeTxt, NusantaraTheme.BrassBrightBrush));
        center.Children.Add(BuildCompactChip("👥", _popTxt, NusantaraTheme.LontarTextBrush));
        center.Children.Add(BuildCompactChip("😊", _happyTxt, NusantaraTheme.PaddyGreenBrush));
        center.Children.Add(BuildCompactChip("🕌", _moralTxt, NusantaraTheme.SkyCyanBrush));
        center.Children.Add(BuildCompactChip("🛡️", _secTxt, NusantaraTheme.BrassGoldBrush));
        center.Children.Add(BuildCompactChip("👻", _mysticTxt, NusantaraTheme.SpectralJadeBrush));

        // Signature Javanese Weton Medallion
        var wetonStack = new StackPanel { Spacing = 0, VerticalAlignment = VerticalAlignment.Center };
        _wetonTxt.FontFamily = NusantaraTheme.MonoFont;
        _wetonTxt.FontSize = 11.5;
        _wetonTxt.FontWeight = FontWeight.Bold;
        _wetonTxt.Foreground = NusantaraTheme.BrassBrightBrush;
        _clockWeatherTxt.FontFamily = NusantaraTheme.MonoFont;
        _clockWeatherTxt.FontSize = 10.5;
        _clockWeatherTxt.Foreground = NusantaraTheme.LontarSubBrush;
        wetonStack.Children.Add(_wetonTxt);
        wetonStack.Children.Add(_clockWeatherTxt);

        _wetonBadge = new Border
        {
            Background = NusantaraTheme.TeakElevatedBrush,
            BorderBrush = NusantaraTheme.Brush(NusantaraTheme.BrassGold, 0.7),
            BorderThickness = new Thickness(1.2),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(12, 4),
            Child = wetonStack
        };
        center.Children.Add(_wetonBadge);

        dock.Children.Add(center);

        return NusantaraTheme.DoubleBezel(dock, outerRadius: 16, innerPadding: new Thickness(12, 6));
    }

    private static Border BuildStatChip(string icon, TextBlock main, TextBlock sub, IBrush color)
    {
        main.FontFamily = NusantaraTheme.MonoFont;
        main.FontSize = 12.5;
        main.FontWeight = FontWeight.Bold;
        main.Foreground = color;
        sub.FontFamily = NusantaraTheme.MonoFont;
        sub.FontSize = 10;
        sub.Foreground = NusantaraTheme.PaddyGreenBrush;

        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, VerticalAlignment = VerticalAlignment.Center };
        row.Children.Add(new TextBlock { Text = icon, FontSize = 14, VerticalAlignment = VerticalAlignment.Center });
        var col = new StackPanel { Spacing = 0 };
        col.Children.Add(main);
        col.Children.Add(sub);
        row.Children.Add(col);

        return new Border
        {
            Background = NusantaraTheme.TeakElevatedBrush,
            BorderBrush = NusantaraTheme.TeakRimBrush,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(10, 4),
            Child = row
        };
    }

    private static Border BuildCompactChip(string icon, TextBlock value, IBrush color)
    {
        value.FontFamily = NusantaraTheme.MonoFont;
        value.FontSize = 12;
        value.FontWeight = FontWeight.SemiBold;
        value.Foreground = color;

        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 5, VerticalAlignment = VerticalAlignment.Center };
        row.Children.Add(new TextBlock { Text = icon, FontSize = 13, VerticalAlignment = VerticalAlignment.Center });
        row.Children.Add(value);

        return new Border
        {
            Background = NusantaraTheme.TeakElevatedBrush,
            BorderBrush = NusantaraTheme.TeakRimBrush,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(8, 5),
            Child = row
        };
    }

    // ==================== LEFT BUILD DOCK ====================

    private Border BuildLeftBuildDock()
    {
        var dock = new DockPanel { Width = 264, LastChildFill = true };

        // Header + Collapse Toggle
        var header = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
        var toggleBtn = NusantaraTheme.PillButton("◀", ToggleLeftDock, fontSize: 10);
        toggleBtn.Padding = new Thickness(7, 3);
        DockPanel.SetDock(toggleBtn, Dock.Right);
        header.Children.Add(toggleBtn);
        _leftHeaderTxt = NusantaraTheme.Eyebrow(Loc.T(_lang, "TATA RUANG & BANGUNAN", "VILLAGE CONSTRUCTION"));
        header.Children.Add(_leftHeaderTxt);
        DockPanel.SetDock(header, Dock.Top);
        dock.Children.Add(header);

        // Tool Switcher (Build / Inspect / Bulldoze)
        var toolGrid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*,*"), Margin = new Thickness(0, 0, 0, 8) };
        _btnToolBuild = NusantaraTheme.PillButton("🔨 Bangun", () => SetTool(ToolMode.Build), primary: true, fontSize: 11);
        _btnToolInspect = NusantaraTheme.PillButton("🔍 Cek", () => SetTool(ToolMode.Inspect), fontSize: 11);
        _btnToolBulldoze = NusantaraTheme.PillButton("💥 Hapus", () => SetTool(ToolMode.Bulldoze), fontSize: 11);
        _btnToolBuild.HorizontalAlignment = HorizontalAlignment.Stretch;
        _btnToolInspect.HorizontalAlignment = HorizontalAlignment.Stretch;
        _btnToolBulldoze.HorizontalAlignment = HorizontalAlignment.Stretch;
        _btnToolInspect.Margin = new Thickness(4, 0);
        Grid.SetColumn(_btnToolBuild, 0);
        Grid.SetColumn(_btnToolInspect, 1);
        Grid.SetColumn(_btnToolBulldoze, 2);
        toolGrid.Children.Add(_btnToolBuild);
        toolGrid.Children.Add(_btnToolInspect);
        toolGrid.Children.Add(_btnToolBulldoze);
        DockPanel.SetDock(toolGrid, Dock.Top);
        dock.Children.Add(toolGrid);

        // 10-Zone Category selector (compact 2-column grid)
        DockPanel.SetDock(_categoryWrap, Dock.Top);
        dock.Children.Add(_categoryWrap);

        // Scrollable building cards
        var scroll = new ScrollViewer
        {
            Margin = new Thickness(0, 8, 0, 0),
            Content = _buildingListPanel
        };
        dock.Children.Add(scroll);

        var shell = NusantaraTheme.DoubleBezel(dock, outerRadius: 16, innerPadding: new Thickness(10, 10));
        shell.Margin = new Thickness(0, 10, 0, 10);
        shell.VerticalAlignment = VerticalAlignment.Stretch;
        return shell;
    }

    private void RebuildCategories()
    {
        _categoryWrap.Children.Clear();
        var cats = Enum.GetValues<ZoneCategory>();
        var grid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,*"),
            RowDefinitions = new RowDefinitions("Auto,Auto,Auto,Auto,Auto")
        };

        for (int i = 0; i < cats.Length; i++)
        {
            var cat = cats[i];
            bool active = cat == _activeCategory;
            var btn = new Button
            {
                Content = Loc.CategoryName(cat, _lang),
                FontFamily = NusantaraTheme.BodyFont,
                FontSize = 10.5,
                FontWeight = active ? FontWeight.Bold : FontWeight.SemiBold,
                Foreground = active ? NusantaraTheme.TeakVoidBrush : NusantaraTheme.LontarSubBrush,
                Background = active ? NusantaraTheme.BrassGoldBrush : NusantaraTheme.TeakElevatedBrush,
                BorderBrush = active ? NusantaraTheme.BrassBrightBrush : NusantaraTheme.TeakRimBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(6, 4),
                Margin = new Thickness(2),
                HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Center,
                Cursor = new Cursor(StandardCursorType.Hand)
            };
            btn.Click += (_, _) =>
            {
                _activeCategory = cat;
                SetTool(ToolMode.Build);
                RebuildCategories();
                RebuildBuildingList();
            };
            Grid.SetRow(btn, i / 2);
            Grid.SetColumn(btn, i % 2);
            grid.Children.Add(btn);
        }
        _categoryWrap.Children.Add(grid);
    }

    private void RebuildBuildingList()
    {
        _buildingListPanel.Children.Clear();
        _buildingListPanel.Spacing = 6;

        if (!BuildingCatalog.ByCategory.TryGetValue(_activeCategory, out var defs)) return;

        foreach (var def in defs)
        {
            if (def.Type == BuildingType.KuburanKeramat) continue; // Sacred landmark, not buildable
            bool selected = _game.ActiveTool == ToolMode.Build && _game.SelectedBuilding == def.Type;

            var row = new Grid { ColumnDefinitions = new ColumnDefinitions("4,Auto,*,Auto") };

            var stripe = new Border
            {
                Width = 4,
                CornerRadius = new CornerRadius(2),
                Background = NusantaraTheme.HexBrush(def.AccentHex),
                Margin = new Thickness(0, 2, 8, 2)
            };
            Grid.SetColumn(stripe, 0);
            row.Children.Add(stripe);

            var glyph = new TextBlock
            {
                Text = def.Glyph,
                FontSize = 18,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 8, 0)
            };
            Grid.SetColumn(glyph, 1);
            row.Children.Add(glyph);

            var info = new StackPanel { Spacing = 1 };
            info.Children.Add(new TextBlock
            {
                Text = def.GetName(_lang),
                FontFamily = NusantaraTheme.BodyFont,
                FontSize = 12.5,
                FontWeight = FontWeight.Bold,
                Foreground = selected ? NusantaraTheme.BrassBrightBrush : NusantaraTheme.LontarTextBrush
            });

            string stat = BuildQuickStatLabel(def);
            info.Children.Add(new TextBlock
            {
                Text = stat,
                FontFamily = NusantaraTheme.MonoFont,
                FontSize = 10,
                Foreground = NusantaraTheme.LontarMutedBrush,
                TextTrimming = TextTrimming.CharacterEllipsis
            });
            Grid.SetColumn(info, 2);
            row.Children.Add(info);

            var cost = new TextBlock
            {
                Text = Loc.FormatRupiah(def.Cost),
                FontFamily = NusantaraTheme.MonoFont,
                FontSize = 11,
                FontWeight = FontWeight.Bold,
                Foreground = NusantaraTheme.BrassGoldBrush,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(6, 0, 0, 0)
            };
            Grid.SetColumn(cost, 3);
            row.Children.Add(cost);

            var card = new Button
            {
                Content = row,
                Background = selected ? NusantaraTheme.Brush(NusantaraTheme.TeakHover) : NusantaraTheme.TeakElevatedBrush,
                BorderBrush = selected ? NusantaraTheme.BrassGoldBrush : NusantaraTheme.TeakRimBrush,
                BorderThickness = new Thickness(selected ? 1.5 : 1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(8, 7),
                HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Stretch,
                Cursor = new Cursor(StandardCursorType.Hand)
            };
            ToolTip.SetTip(card, def.GetDescription(_lang));
            card.Classes.Add("pill-secondary");
            var captured = def.Type;
            card.Click += (_, _) =>
            {
                _game.ActiveTool = ToolMode.Build;
                _game.SelectedBuilding = captured;
                UpdateToolButtons();
                RebuildBuildingList();
                _blitzView.Focus();
            };
            _buildingListPanel.Children.Add(card);
        }
    }

    private string BuildQuickStatLabel(BuildingDefinition d)
    {
        if (d.HousingCapacity > 0) return $"+{d.HousingCapacity} {Loc.T(_lang, "Warga", "Pop")} · +{Loc.FormatRupiah(d.BaseDailyIncome)}";
        if (d.MysticalWardPower > 0) return Loc.T(_lang, $"Tolak Gaib {d.MysticalWardPower:0} · Lampu {d.LightRadius:0.#}", $"Ward {d.MysticalWardPower:0} · Light {d.LightRadius:0.#}");
        if (d.IrrigationRadius > 0) return Loc.T(_lang, $"Irigasi R{d.IrrigationRadius:0.#} · Panen +40%", $"Irrig R{d.IrrigationRadius:0.#} · Yield +40%");
        if (d.Category == ZoneCategory.ZonaAbuAbu) return Loc.T(_lang, $"+{Loc.FormatRupiah(d.BaseDailyIncome)} · Moral {d.MoralityImpact:0}", $"+{Loc.FormatRupiah(d.BaseDailyIncome)} · Moral {d.MoralityImpact:0}");
        if (d.BaseDailyIncome > 0) return $"+{Loc.FormatRupiah(d.BaseDailyIncome)}/{Loc.T(_lang, "hr", "d")} · {d.JobCapacity} {Loc.T(_lang, "Kerja", "Jobs")}";
        return Loc.T(_lang, $"Bahagia +{d.HappinessImpact:0.#}", $"Happy +{d.HappinessImpact:0.#}");
    }

    // ==================== RIGHT BALAI DESA COMMAND DRAWER ====================

    private Border BuildRightBalaiDrawer()
    {
        var dock = new DockPanel { Width = 318, LastChildFill = true };

        var header = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
        var toggle = NusantaraTheme.PillButton("▶", ToggleRightDock, fontSize: 10);
        toggle.Padding = new Thickness(7, 3);
        DockPanel.SetDock(toggle, Dock.Right);
        header.Children.Add(toggle);
        _rightHeaderTxt = NusantaraTheme.Eyebrow(Loc.T(_lang, "BALAI DESA · KOMANDO", "VILLAGE HALL · COMMAND"));
        header.Children.Add(_rightHeaderTxt);
        DockPanel.SetDock(header, Dock.Top);
        dock.Children.Add(header);

        DockPanel.SetDock(_rightTabButtons, Dock.Top);
        dock.Children.Add(_rightTabButtons);

        var scroll = new ScrollViewer
        {
            Margin = new Thickness(0, 8, 0, 0),
            Content = _rightContentPanel
        };
        dock.Children.Add(scroll);

        var shell = NusantaraTheme.DoubleBezel(dock, outerRadius: 16, innerPadding: new Thickness(10, 10));
        shell.Margin = new Thickness(0, 10, 0, 10);
        shell.VerticalAlignment = VerticalAlignment.Stretch;
        return shell;
    }

    private void RebuildRightTabs()
    {
        _rightTabButtons.Children.Clear();
        string[] labels = _lang == Language.Indonesian
            ? ["Inspeksi", "RT/RW", "Pasar", "Pilkades", "Mistis", "Takdir"]
            : ["Inspect", "RT/RW", "Market", "Pilkades", "Mystic", "Endgame"];

        var grid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,*,*"),
            RowDefinitions = new RowDefinitions("Auto,Auto")
        };

        for (int i = 0; i < labels.Length; i++)
        {
            int idx = i;
            bool active = idx == _activeRightTab;
            var btn = new Button
            {
                Content = labels[i],
                FontFamily = NusantaraTheme.BodyFont,
                FontSize = 11,
                FontWeight = active ? FontWeight.Bold : FontWeight.SemiBold,
                Foreground = active ? NusantaraTheme.TeakVoidBrush : NusantaraTheme.LontarSubBrush,
                Background = active ? NusantaraTheme.BrassGoldBrush : NusantaraTheme.TeakElevatedBrush,
                BorderBrush = active ? NusantaraTheme.BrassBrightBrush : NusantaraTheme.TeakRimBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(6, 5),
                Margin = new Thickness(2),
                HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Center,
                Cursor = new Cursor(StandardCursorType.Hand)
            };
            btn.Click += (_, _) =>
            {
                _activeRightTab = idx;
                _rightPanelDirty = true;
                RebuildRightTabs();
                RebuildRightTabContent();
            };
            Grid.SetRow(btn, i / 3);
            Grid.SetColumn(btn, i % 3);
            grid.Children.Add(btn);
        }

        _rightTabButtons.Children.Add(grid);
    }

    private void RebuildRightTabContent()
    {
        _rightContentPanel.Children.Clear();
        _rightContentPanel.Spacing = 10;

        switch (_activeRightTab)
        {
            case 0: BuildInspectorTab(); break;
            case 1: BuildRtRwTab(); break;
            case 2: BuildMarketTab(); break;
            case 3: BuildPilkadesTab(); break;
            case 4: BuildMysticalAndCultureTab(); break;
            case 5: BuildEndGameTab(); break;
        }
    }

    private void BuildInspectorTab()
    {
        var sim = _game.Simulation;
        var (sx, sy) = _game.SelectedTile;
        if (!sim.InBounds(sx, sy)) { sx = 17; sy = 14; }
        var tile = sim.GetTile(sx, sy);
        var def = BuildingCatalog.Get(tile.Building);

        var tileCard = new StackPanel { Spacing = 6 };
        tileCard.Children.Add(NusantaraTheme.Eyebrow($"PETAK ({sx}, {sy}) · RW 0{tile.RwId} / RT 0{tile.RtId}"));
        tileCard.Children.Add(NusantaraTheme.Heading(
            def is not null ? $"{def.Glyph} {def.GetName(_lang)}" : Loc.T(_lang, $"Lahan {tile.Terrain}", $"{tile.Terrain} Terrain"), 17));
        if (def is not null)
        {
            tileCard.Children.Add(new TextBlock
            {
                Text = def.GetDescription(_lang),
                FontSize = 11.5, Foreground = NusantaraTheme.LontarSubBrush, TextWrapping = TextWrapping.Wrap
            });
        }

        tileCard.Children.Add(BuildMeterBar(Loc.T(_lang, "Penerangan Lampu", "Street Lighting"), tile.LightCoverage, NusantaraTheme.BrassBrightBrush));
        tileCard.Children.Add(BuildMeterBar(Loc.T(_lang, "Keamanan Ronda", "Ronda Security"), tile.SecurityCoverage, NusantaraTheme.PaddyGreenBrush));
        tileCard.Children.Add(BuildMeterBar(Loc.T(_lang, "Aura Mistis", "Mystical Aura"), tile.MysticalAura, NusantaraTheme.SpectralJadeBrush));
        tileCard.Children.Add(BuildMeterBar(Loc.T(_lang, "Irigasi Air", "Irrigation"), tile.IrrigationCoverage, NusantaraTheme.SkyCyanBrush));
        tileCard.Children.Add(BuildMeterBar(Loc.T(_lang, "Nilai Lahan", "Land Value"), tile.LandValue, NusantaraTheme.BrassGoldBrush));

        _rightContentPanel.Children.Add(WrapSubCard(tileCard));

        // Villagers census sample
        var vStack = new StackPanel { Spacing = 6 };
        vStack.Children.Add(NusantaraTheme.Eyebrow(Loc.T(_lang, $"WARGA KAMPUNG AKTIF ({sim.Villagers.Count})", $"ACTIVE CITIZENS ({sim.Villagers.Count})")));

        foreach (var v in sim.Villagers.Take(9))
        {
            var captured = v;
            var row = new DockPanel();
            var mood = NusantaraTheme.MonoValue($"😊{v.Happiness:0}", 10.5, NusantaraTheme.PaddyGreenBrush);
            DockPanel.SetDock(mood, Dock.Right);
            row.Children.Add(mood);
            var leftInfo = new StackPanel { Spacing = 1 };
            leftInfo.Children.Add(new TextBlock
            {
                Text = $"{v.Name} {v.FamilyName} ({v.Age})",
                FontSize = 12, FontWeight = FontWeight.SemiBold, Foreground = NusantaraTheme.LontarTextBrush
            });
            leftInfo.Children.Add(new TextBlock
            {
                Text = $"{Loc.ProfessionName(v.Profession, _lang)} · RW 0{v.RwId} · {Loc.T(_lang, "Iman", "Faith")} {v.Faith:0}",
                FontFamily = NusantaraTheme.MonoFont, FontSize = 10, Foreground = NusantaraTheme.LontarMutedBrush
            });
            row.Children.Add(leftInfo);

            var btn = new Button
            {
                Content = row,
                Background = NusantaraTheme.TeakElevatedBrush,
                BorderBrush = NusantaraTheme.TeakRimBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(8, 5),
                HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Stretch,
                Cursor = new Cursor(StandardCursorType.Hand)
            };
            btn.Click += (_, _) => _game.CenterCameraOnTile(captured.PosX, captured.PosY);
            vStack.Children.Add(btn);
        }

        _rightContentPanel.Children.Add(WrapSubCard(vStack));
    }

    private void BuildRtRwTab()
    {
        var sim = _game.Simulation;
        (int X, int Y)[] rwCenters = [(12, 12), (10, 22), (24, 12), (26, 25)];

        for (int i = 0; i < sim.RwStatuses.Length; i++)
        {
            var rw = sim.RwStatuses[i];
            int idx = i;
            var stack = new StackPanel { Spacing = 5 };

            var topRow = new DockPanel();
            var jump = NusantaraTheme.PillButton(Loc.T(_lang, "Lihat", "Focus"), () => _game.CenterCameraOnTile(rwCenters[idx].X, rwCenters[idx].Y), fontSize: 10);
            jump.Padding = new Thickness(8, 3);
            DockPanel.SetDock(jump, Dock.Right);
            topRow.Children.Add(jump);
            topRow.Children.Add(NusantaraTheme.Heading(Loc.T(_lang, rw.NameId, rw.NameEn), 15));
            stack.Children.Add(topRow);

            stack.Children.Add(BuildMeterBar(Loc.T(_lang, "Kepuasan Warga", "Satisfaction"), rw.Satisfaction,
                rw.Satisfaction >= 65 ? NusantaraTheme.PaddyGreenBrush : NusantaraTheme.GentengRedBrush));
            stack.Children.Add(new TextBlock
            {
                Text = Loc.T(_lang,
                    $"Aspal {rw.AsphaltCoverage:0}% · Lampu {rw.LightingCoverage:0}% · Irigasi {rw.IrrigationCoverage:0}% · Gaib {rw.MysticalThreat:0}%",
                    $"Asphalt {rw.AsphaltCoverage:0}% · Light {rw.LightingCoverage:0}% · Irrig {rw.IrrigationCoverage:0}% · Mystic {rw.MysticalThreat:0}%"),
                FontFamily = NusantaraTheme.MonoFont, FontSize = 10, Foreground = NusantaraTheme.LontarSubBrush
            });

            var demands = _lang == Language.Indonesian ? rw.DemandsId : rw.DemandsEn;
            if (demands.Count == 0)
            {
                stack.Children.Add(new TextBlock
                {
                    Text = Loc.T(_lang, "✅ Semua kebutuhan dasar RW terpenuhi!", "✅ All core RW needs satisfied!"),
                    FontSize = 11, Foreground = NusantaraTheme.PaddyGreenBrush
                });
            }
            else
            {
                var wrap = new WrapPanel();
                foreach (var d in demands)
                {
                    wrap.Children.Add(new Border
                    {
                        Background = NusantaraTheme.Brush(NusantaraTheme.GentengRed, 0.2),
                        BorderBrush = NusantaraTheme.Brush(NusantaraTheme.GentengRed, 0.65),
                        BorderThickness = new Thickness(1),
                        CornerRadius = new CornerRadius(999),
                        Padding = new Thickness(7, 2),
                        Margin = new Thickness(0, 2, 4, 2),
                        Child = new TextBlock { Text = d, FontSize = 10, Foreground = NusantaraTheme.LontarTextBrush }
                    });
                }
                stack.Children.Add(wrap);
            }

            _rightContentPanel.Children.Add(WrapSubCard(stack));
        }
    }

    private void BuildMarketTab()
    {
        var sim = _game.Simulation;
        var led = sim.Ledger;

        // Village Budget Ledger
        var bud = new StackPanel { Spacing = 4 };
        bud.Children.Add(NusantaraTheme.Eyebrow(Loc.T(_lang, "BUKU KAS DESA (PER HARI)", "DAILY VILLAGE BUDGET")));
        bud.Children.Add(BuildLedgerRow(Loc.T(_lang, "Pajak Pemukiman", "Housing Taxes"), led.TaxHousing, true));
        bud.Children.Add(BuildLedgerRow(Loc.T(_lang, "Retribusi Usaha & Warung", "Commerce Stalls"), led.TaxCommerce, true));
        bud.Children.Add(BuildLedgerRow(Loc.T(_lang, "Hasil Tani, Ternak & Ikan", "Harvest & Fisheries"), led.HarvestAndFish, true));
        bud.Children.Add(BuildLedgerRow(Loc.T(_lang, "Wisata & Event Budaya", "Tourism & Events"), led.TourismAndEvents, true));
        if (led.GreyZoneCut > 0)
            bud.Children.Add(BuildLedgerRow(Loc.T(_lang, "Setoran Zona Abu-Abu", "Grey-Zone Revenue"), led.GreyZoneCut, true));
        bud.Children.Add(BuildLedgerRow(Loc.T(_lang, "Operasional & Perawatan", "Daily Upkeep"), -led.TotalUpkeep, false));
        if (led.TuyulLoss > 0)
            bud.Children.Add(BuildLedgerRow(Loc.T(_lang, "Dicuri Tuyul!!", "Stolen by Tuyul!!"), -led.TuyulLoss, false));

        bud.Children.Add(new Border { Height = 1, Background = NusantaraTheme.TeakRimBrush, Margin = new Thickness(0, 3) });
        bud.Children.Add(BuildLedgerRow(Loc.T(_lang, "SALDO BERSIH / HARI", "NET DAILY BALANCE"), led.NetDaily, led.NetDaily >= 0, bold: true));
        _rightContentPanel.Children.Add(WrapSubCard(bud));

        // Dynamic Commodity Market with Live Sparklines!
        var mkt = new StackPanel { Spacing = 6 };
        mkt.Children.Add(NusantaraTheme.Eyebrow(Loc.T(_lang, "HARGA KOMODITAS DINAMIS", "DYNAMIC COMMODITY MARKET")));
        mkt.Children.Add(new TextBlock
        {
            Text = $"{Loc.SeasonName(sim.Season, _lang)} · {Loc.WeatherName(sim.Weather, _lang)}",
            FontFamily = NusantaraTheme.MonoFont, FontSize = 10.5, Foreground = NusantaraTheme.BrassBrightBrush
        });

        foreach (var entry in sim.Market.Values)
        {
            bool up = entry.TrendPercent >= 0f;
            var row = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto") };

            var nameCol = new StackPanel { Spacing = 0 };
            nameCol.Children.Add(new TextBlock { Text = Loc.CommodityName(entry.Type, _lang), FontSize = 12, FontWeight = FontWeight.SemiBold, Foreground = NusantaraTheme.LontarTextBrush });
            nameCol.Children.Add(new TextBlock
            {
                Text = $"{Loc.FormatRupiahFull(entry.CurrentPrice)}/kg",
                FontFamily = NusantaraTheme.MonoFont, FontSize = 10.5, Foreground = NusantaraTheme.BrassBrightBrush
            });
            Grid.SetColumn(nameCol, 0);
            row.Children.Add(nameCol);

            var spark = new SparklineControl { Margin = new Thickness(6, 0) };
            spark.UpdateData(entry.PriceHistory, entry.HistoryCount, up);
            Grid.SetColumn(spark, 1);
            row.Children.Add(spark);

            var pct = NusantaraTheme.MonoValue($"{(up ? "+" : "")}{entry.TrendPercent:0.#}%", 10.5,
                up ? NusantaraTheme.PaddyGreenBrush : NusantaraTheme.GentengRedBrush);
            pct.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(pct, 2);
            row.Children.Add(pct);

            mkt.Children.Add(row);
        }

        _rightContentPanel.Children.Add(WrapSubCard(mkt));
    }

    private void BuildPilkadesTab()
    {
        var pil = _game.Simulation.Pilkades;
        var top = new StackPanel { Spacing = 6 };
        top.Children.Add(NusantaraTheme.Eyebrow(Loc.T(_lang, $"PILKADES TAHUN KE-{pil.NextElectionYear} · PERIODE #{pil.TermsWon}", $"PILKADES YEAR {pil.NextElectionYear} · TERM #{pil.TermsWon}")));
        top.Children.Add(NusantaraTheme.Heading(Loc.T(_lang, "Survei Elektabilitas Desa", "Village Election Polling"), 16));
        top.Children.Add(new TextBlock
        {
            Text = Loc.T(_lang, pil.LastResultId, pil.LastResultEn),
            FontSize = 11.5, Foreground = NusantaraTheme.LontarSubBrush, TextWrapping = TextWrapping.Wrap
        });

        foreach (var cand in pil.Candidates)
        {
            var cStack = new StackPanel { Spacing = 2, Margin = new Thickness(0, 3, 0, 2) };
            var line = new DockPanel();
            var pct = NusantaraTheme.MonoValue($"{cand.VoteShare:0.#}%", 11.5, NusantaraTheme.HexBrush(cand.ColorHex));
            DockPanel.SetDock(pct, Dock.Right);
            line.Children.Add(pct);
            line.Children.Add(new TextBlock
            {
                Text = $"{cand.Name} · {Loc.T(_lang, cand.TitleId, cand.TitleEn)}",
                FontSize = 11.5, FontWeight = FontWeight.SemiBold, Foreground = NusantaraTheme.LontarTextBrush
            });
            cStack.Children.Add(line);
            cStack.Children.Add(BuildThinBar(cand.VoteShare, NusantaraTheme.HexBrush(cand.ColorHex)));
            cStack.Children.Add(new TextBlock
            {
                Text = $"“{Loc.T(_lang, cand.SloganId, cand.SloganEn)}”",
                FontSize = 10, FontStyle = FontStyle.Italic, Foreground = NusantaraTheme.LontarMutedBrush
            });
            top.Children.Add(cStack);
        }
        _rightContentPanel.Children.Add(WrapSubCard(top));

        // Campaign actions
        var camp = new StackPanel { Spacing = 7 };
        camp.Children.Add(NusantaraTheme.Eyebrow(Loc.T(_lang, "AKSI KAMPANYE & BLUSUKAN", "CAMPAIGN ACTIONS")));
        camp.Children.Add(NusantaraTheme.PillButton(Loc.T(_lang, "🚶 Blusukan Sawah & Warung (Rp 250 rb)", "🚶 Grassroots Tour (Rp 250k)"), () => RunCampaign("blusukan")));
        camp.Children.Add(NusantaraTheme.PillButton(Loc.T(_lang, "🍚 Bazar Sembako Murah (Rp 650 rb)", "🍚 Subsidized Groceries Fair (Rp 650k)"), () => RunCampaign("sembako")));
        camp.Children.Add(NusantaraTheme.PillButton(Loc.T(_lang, "🎙️ Debat Terbuka Balai Warga (Rp 350 rb)", "🎙️ Open Town-Hall Debate (Rp 350k)"), () => RunCampaign("debat")));
        _rightContentPanel.Children.Add(WrapSubCard(camp));
    }

    private void BuildMysticalAndCultureTab()
    {
        var sim = _game.Simulation;

        // Active Supernatural Radar
        var myst = new StackPanel { Spacing = 6 };
        myst.Children.Add(NusantaraTheme.Eyebrow(Loc.T(_lang, "RADAR MISTIS & PENANGKAL GAIB", "MYSTICAL RADAR & COUNTERMEASURES"), NusantaraTheme.SpectralJadeBrush));

        if (sim.MysticalEntities.Count == 0)
        {
            myst.Children.Add(new TextBlock
            {
                Text = Loc.T(_lang, "✨ Kampung tenang — tidak ada penampakan saat ini. Waspada saat Malam Jumat Kliwon!", "✨ Village is calm — no sightings right now. Stay alert on Jumat Kliwon nights!"),
                FontSize = 11.5, Foreground = NusantaraTheme.LontarSubBrush, TextWrapping = TextWrapping.Wrap
            });
        }
        else
        {
            foreach (var sp in sim.MysticalEntities)
            {
                var captured = sp;
                var btn = NusantaraTheme.PillButton(
                    $"👻 {Loc.CreatureName(sp.Type, _lang)} (RW 0{sp.OriginRw}) · {sp.Health:0}% →",
                    () => _game.CenterCameraOnTile(captured.PosX, captured.PosY),
                    accentBg: NusantaraTheme.Brush(NusantaraTheme.SpectralJade, 0.22), fontSize: 11);
                btn.HorizontalAlignment = HorizontalAlignment.Stretch;
                myst.Children.Add(btn);
            }
        }

        var rondaBtn = NusantaraTheme.PillButton(
            Loc.T(_lang, "🔔 Bunyikan Kentongan & Kerahkan Ronda!", "🔔 Sound Kentongan & Rally Night Watch!"),
            TriggerKentongan, primary: true);
        rondaBtn.HorizontalAlignment = HorizontalAlignment.Stretch;
        myst.Children.Add(rondaBtn);
        _rightContentPanel.Children.Add(WrapSubCard(myst, NusantaraTheme.Brush(NusantaraTheme.SpectralJade, 0.45)));

        // Cultural Events Launcher (All 6 Events from solution-design.md!)
        var cult = new StackPanel { Spacing = 6 };
        cult.Children.Add(NusantaraTheme.Eyebrow(Loc.T(_lang, "EVENT BUDAYA & KEAGAMAAN", "CULTURAL & RELIGIOUS EVENTS")));
        (CulturalEventType ev, string price)[] events =
        [
            (CulturalEventType.Pengajian, "Rp 400 rb"),
            (CulturalEventType.Karnaval17Agustus, "Rp 850 rb"),
            (CulturalEventType.WayangKulit, "Rp 600 rb"),
            (CulturalEventType.Hajatan, "Rp 350 rb"),
            (CulturalEventType.Pernikahan, "Rp 500 rb"),
            (CulturalEventType.Sunatan, "Rp 300 rb")
        ];
        foreach (var (ev, price) in events)
        {
            var e = ev;
            var b = NusantaraTheme.PillButton($"{Loc.EventName(e, _lang)} ({price})", () =>
            {
                if (sim.TryTriggerCulturalEvent(e, out var idM, out var enM))
                    ShowToast(Loc.T(_lang, idM, enM), false);
                else
                    ShowToast(Loc.T(_lang, idM, enM), true);
                _rightPanelDirty = true;
                RefreshHud();
            }, fontSize: 11);
            b.HorizontalAlignment = HorizontalAlignment.Stretch;
            cult.Children.Add(b);
        }
        _rightContentPanel.Children.Add(WrapSubCard(cult));

        // Takdir & Fenomena Langka Sandbox Simulator Triggers
        var story = new StackPanel { Spacing = 6 };
        story.Children.Add(NusantaraTheme.Eyebrow(Loc.T(_lang, "SIMULASI TAKDIR & FENOMENA LANGKA", "DESTINY & RARE PHENOMENA LAB")));
        var row1 = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*") };
        var bKliwon = NusantaraTheme.PillButton(Loc.T(_lang, "🌙 Malam Kliwon", "🌙 Kliwon Night"), () =>
        {
            sim.SetTimePreset(21.2f, setJumatKliwon: true);
            _game.CenterCameraOnTile(26, 25);
            ShowToast(Loc.T(_lang, "Malam Jumat Kliwon dimulai di RW 04!", "Jumat Kliwon night descends on RW 04!"), false);
            _rightPanelDirty = true; RefreshHud();
        }, fontSize: 10.5);
        var bPagi = NusantaraTheme.PillButton(Loc.T(_lang, "☀️ Pagi Cerah", "☀️ Bright Morning"), () =>
        {
            sim.SetTimePreset(9.5f);
            sim.Weather = WeatherType.Cerah;
            _rightPanelDirty = true; RefreshHud();
        }, fontSize: 10.5);
        bKliwon.HorizontalAlignment = HorizontalAlignment.Stretch; bKliwon.Margin = new Thickness(0, 0, 3, 0);
        bPagi.HorizontalAlignment = HorizontalAlignment.Stretch; bPagi.Margin = new Thickness(3, 0, 0, 0);
        Grid.SetColumn(bKliwon, 0); Grid.SetColumn(bPagi, 1);
        row1.Children.Add(bKliwon); row1.Children.Add(bPagi);
        story.Children.Add(row1);

        var row2 = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*") };
        var bUfo = NusantaraTheme.PillButton("🛸 UFO Ternak", () =>
        {
            sim.TriggerRarePhenomenon(RarePhenomenonType.UfoAbduction);
            _game.CenterCameraOnTile(sim.RarePhenomenon.TargetX, sim.RarePhenomenon.TargetY);
            _rightPanelDirty = true; RefreshHud();
        }, fontSize: 10.5);
        var bCrop = NusantaraTheme.PillButton("🌾 Crop Circle", () =>
        {
            sim.TriggerRarePhenomenon(RarePhenomenonType.CropCircle);
            _game.CenterCameraOnTile(sim.RarePhenomenon.TargetX, sim.RarePhenomenon.TargetY);
            _rightPanelDirty = true; RefreshHud();
        }, fontSize: 10.5);
        bUfo.HorizontalAlignment = HorizontalAlignment.Stretch; bUfo.Margin = new Thickness(0, 0, 3, 0);
        bCrop.HorizontalAlignment = HorizontalAlignment.Stretch; bCrop.Margin = new Thickness(3, 0, 0, 0);
        Grid.SetColumn(bUfo, 0); Grid.SetColumn(bCrop, 1);
        row2.Children.Add(bUfo); row2.Children.Add(bCrop);
        story.Children.Add(row2);

        var row3 = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*") };
        var bBanjir = NusantaraTheme.PillButton(Loc.T(_lang, "🌊 Uji Banjir", "🌊 Test Flood"), () =>
        {
            sim.TriggerDisaster(DisasterType.Banjir);
            _rightPanelDirty = true; RefreshHud();
        }, fontSize: 10.5);
        var bHoax = NusantaraTheme.PillButton(Loc.T(_lang, "📱 Hoax WA!", "📱 WA Hoax!"), () =>
        {
            sim.TriggerInteractiveDecision(DisasterType.HoaxWhatsApp);
        }, fontSize: 10.5);
        bBanjir.HorizontalAlignment = HorizontalAlignment.Stretch; bBanjir.Margin = new Thickness(0, 0, 3, 0);
        bHoax.HorizontalAlignment = HorizontalAlignment.Stretch; bHoax.Margin = new Thickness(3, 0, 0, 0);
        Grid.SetColumn(bBanjir, 0); Grid.SetColumn(bHoax, 1);
        row3.Children.Add(bBanjir); row3.Children.Add(bHoax);
        story.Children.Add(row3);

        _rightContentPanel.Children.Add(WrapSubCard(story));
    }

    private void BuildEndGameTab()
    {
        var head = new StackPanel { Spacing = 4 };
        head.Children.Add(NusantaraTheme.Eyebrow(Loc.T(_lang, "5 JALUR KEJAYAAN DESA (END GAME)", "5 VILLAGE SPECIALIZATION PATHS")));
        head.Children.Add(new TextBlock
        {
            Text = Loc.T(_lang, "Arahkan pembangunan kampung untuk meraih gelar prestisius Nusantara!", "Steer village development toward prestigious Nusantara specializations!"),
            FontSize = 11.5, Foreground = NusantaraTheme.LontarSubBrush, TextWrapping = TextWrapping.Wrap
        });
        _rightContentPanel.Children.Add(WrapSubCard(head));

        IBrush[] colors = [NusantaraTheme.BrassBrightBrush, NusantaraTheme.PaddyGreenBrush, NusantaraTheme.SpectralJadeBrush, NusantaraTheme.GentengRedBrush, NusantaraTheme.SkyCyanBrush];
        for (int i = 0; i < _game.Simulation.EndGamePaths.Length; i++)
        {
            var eg = _game.Simulation.EndGamePaths[i];
            var card = new StackPanel { Spacing = 4 };
            var line = new DockPanel();
            var badge = NusantaraTheme.MonoValue(eg.Unlocked ? "🏆 TERCAPAI" : $"{eg.ProgressPercent:0}%", 11.5, colors[i]);
            DockPanel.SetDock(badge, Dock.Right);
            line.Children.Add(badge);
            line.Children.Add(new TextBlock
            {
                Text = Loc.EndGameName(eg.Path, _lang),
                FontSize = 13, FontWeight = FontWeight.Bold, Foreground = NusantaraTheme.LontarTextBrush
            });
            card.Children.Add(line);
            card.Children.Add(BuildThinBar(eg.ProgressPercent, colors[i]));
            card.Children.Add(new TextBlock
            {
                Text = Loc.T(_lang, eg.RequirementSummaryId, eg.RequirementSummaryEn),
                FontFamily = NusantaraTheme.MonoFont, FontSize = 10, Foreground = NusantaraTheme.LontarMutedBrush, TextWrapping = TextWrapping.Wrap
            });
            _rightContentPanel.Children.Add(WrapSubCard(card));
        }
    }

    // ==================== BOTTOM COMMAND STRIP ====================

    private Grid BuildBottomStrip()
    {
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto") };

        // Bottom-Left: Live Minimap + Quick Jump Buttons
        var miniStack = new StackPanel { Spacing = 5 };
        var miniFrame = new Border
        {
            CornerRadius = new CornerRadius(10),
            ClipToBounds = true,
            BorderBrush = NusantaraTheme.BrassGoldBrush,
            BorderThickness = new Thickness(1.2),
            Child = _minimap
        };
        miniStack.Children.Add(miniFrame);

        var jumpRow = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*") };
        var bBalai = NusantaraTheme.PillButton("🏛️ Balai", () => _game.CenterCameraOnTile(18, 15), fontSize: 10);
        var bRw04 = NusantaraTheme.PillButton("🪦 RW 04", () => _game.CenterCameraOnTile(27, 26), fontSize: 10);
        bBalai.Padding = new Thickness(5, 3); bBalai.HorizontalAlignment = HorizontalAlignment.Stretch; bBalai.Margin = new Thickness(0, 0, 2, 0);
        bRw04.Padding = new Thickness(5, 3); bRw04.HorizontalAlignment = HorizontalAlignment.Stretch; bRw04.Margin = new Thickness(2, 0, 0, 0);
        Grid.SetColumn(bBalai, 0); Grid.SetColumn(bRw04, 1);
        jumpRow.Children.Add(bBalai); jumpRow.Children.Add(bRw04);
        miniStack.Children.Add(jumpRow);

        var miniBezel = NusantaraTheme.DoubleBezel(miniStack, outerRadius: 16, innerPadding: new Thickness(7));
        miniBezel.VerticalAlignment = VerticalAlignment.Bottom;
        Grid.SetColumn(miniBezel, 0);
        grid.Children.Add(miniBezel);

        // Bottom-Center: Signature "Grup WA Warga" Gossip Feed + Prominent Kentongan Button!
        var centerRow = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,Auto"),
            Margin = new Thickness(12, 0, 12, 0),
            VerticalAlignment = VerticalAlignment.Bottom
        };

        var gossipContent = new StackPanel { Spacing = 4 };
        _gossipHeaderTxt = NusantaraTheme.Eyebrow(Loc.T(_lang, "💬 GRUP WA WARGA & GOSIP KAMPUNG", "💬 VILLAGE WHATSAPP RUMOR FEED"), NusantaraTheme.PaddyGreenBrush);
        gossipContent.Children.Add(_gossipHeaderTxt);
        gossipContent.Children.Add(_gossipPanel);
        var gossipBezel = NusantaraTheme.DoubleBezel(gossipContent, outerRadius: 16, innerPadding: new Thickness(12, 8));
        Grid.SetColumn(gossipBezel, 0);
        centerRow.Children.Add(gossipBezel);

        // Tactile Brass Kentongan Button
        _kentonganSubTxt = new TextBlock { Text = "RONDA MALAM (K)", FontFamily = NusantaraTheme.MonoFont, FontSize = 9.5, FontWeight = FontWeight.Bold, HorizontalAlignment = HorizontalAlignment.Center, Foreground = NusantaraTheme.TeakOuterBrush };
        _btnKentongan = new Button
        {
            Content = new StackPanel
            {
                Spacing = 2,
                HorizontalAlignment = HorizontalAlignment.Center,
                Children =
                {
                    new TextBlock { Text = "🔔 KENTONGAN", FontFamily = NusantaraTheme.DisplayFont, FontSize = 13.5, FontWeight = FontWeight.Black, HorizontalAlignment = HorizontalAlignment.Center, Foreground = NusantaraTheme.TeakVoidBrush },
                    _kentonganSubTxt
                }
            },
            Background = NusantaraTheme.BrassGoldBrush,
            BorderBrush = NusantaraTheme.BrassBrightBrush,
            BorderThickness = new Thickness(1.6),
            CornerRadius = new CornerRadius(16),
            Padding = new Thickness(16, 12),
            Margin = new Thickness(10, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Bottom,
            Cursor = new Cursor(StandardCursorType.Hand)
        };
        _btnKentongan.Classes.Add("pill-primary");
        _btnKentongan.Click += (_, _) => TriggerKentongan();
        Grid.SetColumn(_btnKentongan, 1);
        centerRow.Children.Add(_btnKentongan);

        Grid.SetColumn(centerRow, 1);
        grid.Children.Add(centerRow);

        // Bottom-Right: Map Overlays + Zoom + Syubadubin Studios Attribution
        var rightStack = new StackPanel
        {
            Spacing = 6,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Bottom
        };
        var ovInner = new StackPanel { Spacing = 6 };
        ovInner.Children.Add(_overlayBar);

        var bottomTools = new DockPanel();
        var zoomTools = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 };
        var bOut = NusantaraTheme.PillButton("−", () => _game.ZoomBy(-0.2f), fontSize: 12); bOut.Padding = new Thickness(8, 2);
        var bIn = NusantaraTheme.PillButton("+", () => _game.ZoomBy(0.2f), fontSize: 12); bIn.Padding = new Thickness(8, 2);
        var bGrid = NusantaraTheme.PillButton("#", () => _game.ShowTileGrid = !_game.ShowTileGrid, fontSize: 11); bGrid.Padding = new Thickness(8, 2);
        zoomTools.Children.Add(bOut); zoomTools.Children.Add(bIn); zoomTools.Children.Add(bGrid);
        DockPanel.SetDock(zoomTools, Dock.Right);
        bottomTools.Children.Add(zoomTools);

        _creditFooterTxt = new TextBlock
        {
            Text = "Ariana Mischa Fadhila · Syubadubin Studios",
            FontFamily = NusantaraTheme.MonoFont,
            FontSize = 10,
            Foreground = NusantaraTheme.LontarMutedBrush,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 10, 0)
        };
        bottomTools.Children.Add(_creditFooterTxt);
        ovInner.Children.Add(bottomTools);

        var ovBezel = NusantaraTheme.DoubleBezel(ovInner, outerRadius: 16, innerPadding: new Thickness(10, 7));
        ovBezel.VerticalAlignment = VerticalAlignment.Bottom;
        rightStack.Children.Add(ovBezel);
        Grid.SetColumn(rightStack, 2);
        grid.Children.Add(rightStack);

        return grid;
    }

    private void RebuildOverlayBar()
    {
        _overlayBar.Children.Clear();
        _overlayBar.Orientation = Orientation.Horizontal;
        _overlayBar.Spacing = 4;

        foreach (MapOverlayMode mode in Enum.GetValues<MapOverlayMode>())
        {
            var m = mode;
            bool active = _game.OverlayMode == m;
            var btn = NusantaraTheme.PillButton(Loc.OverlayName(m, _lang), () =>
            {
                _game.OverlayMode = m;
                RebuildOverlayBar();
            }, primary: active, fontSize: 10.5);
            btn.Padding = new Thickness(8, 4);
            _overlayBar.Children.Add(btn);
        }
    }

    // ==================== LIVE HUD REFRESH ====================

    private void RefreshHud()
    {
        var sim = _game.Simulation;
        _villageNameTxt.Text = sim.VillageName;
        _moneyTxt.Text = Loc.FormatRupiah(sim.Money);
        long net = sim.Ledger.NetDaily;
        _netIncomeTxt.Text = $"{(net >= 0 ? "+" : "")}{Loc.FormatRupiah(net)}/{Loc.T(_lang, "hr", "d")}";
        _netIncomeTxt.Foreground = net >= 0 ? NusantaraTheme.PaddyGreenBrush : NusantaraTheme.GentengRedBrush;

        _popTxt.Text = $"{sim.Population}/{sim.HousingCapacity}";
        _happyTxt.Text = $"{sim.Happiness:0}%";
        _moralTxt.Text = $"{sim.Morality:0}%";
        _secTxt.Text = $"{sim.Security:0}%";
        _mysticTxt.Text = $"{sim.MysticalThreat:0}%";

        // Signature Weton & Clock Medallion update
        int hh = (int)sim.TimeOfDay;
        int mm = (int)((sim.TimeOfDay - hh) * 60f);
        string dayName = Loc.DayName(sim.TotalDays, _lang);
        string skyIcon = sim.IsNight ? (sim.IsJumatKliwon ? "🌒" : "🌙") : "☀️";
        _wetonTxt.Text = $"{skyIcon} {dayName} {sim.Pasaran} · {hh:00}:{mm:00}";
        _clockWeatherTxt.Text = $"{Loc.T(_lang, "Thn", "Yr")} {sim.Year} · {Loc.WeatherName(sim.Weather, _lang)}";
        _wetonBadge.BorderBrush = sim.IsJumatKliwon
            ? NusantaraTheme.SpectralJadeBrush
            : NusantaraTheme.Brush(NusantaraTheme.BrassGold, 0.7);
        _wetonTxt.Foreground = sim.IsJumatKliwon ? NusantaraTheme.SpectralJadeBrush : NusantaraTheme.BrassBrightBrush;

        // Refresh Grup WA Gossip (top 2 recent entries)
        _gossipPanel.Children.Clear();
        _gossipPanel.Spacing = 4;
        foreach (var g in sim.GossipFeed.Take(2))
        {
            var entry = g;
            var row = new DockPanel();
            if (entry.CanClarify && !entry.Clarified)
            {
                var clarBtn = NusantaraTheme.PillButton(Loc.T(_lang, "Klarifikasi", "Clarify"), () =>
                {
                    sim.TryClarifyGossip(entry.Id);
                    RefreshHud();
                }, fontSize: 10);
                clarBtn.Padding = new Thickness(7, 2);
                clarBtn.Margin = new Thickness(8, 0, 0, 0);
                DockPanel.SetDock(clarBtn, Dock.Right);
                row.Children.Add(clarBtn);
            }

            var txt = new TextBlock
            {
                Text = $"[{entry.TimeLabel}] {entry.SenderName} ({entry.SenderBadge}): {Loc.T(_lang, entry.MessageId, entry.MessageEn)}",
                FontSize = 11.5,
                Foreground = entry.Category == GossipCategory.Mistis ? NusantaraTheme.SpectralJadeBrush : NusantaraTheme.LontarTextBrush,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            row.Children.Add(txt);
            _gossipPanel.Children.Add(row);
        }

        if (_toastBorder.IsVisible && DateTime.UtcNow > _toastHideAt)
            _toastBorder.IsVisible = false;

        if (_rightPanelDirty && _rightDockOpen)
        {
            _rightPanelDirty = false;
            RebuildRightTabContent();
        }
    }

    // ==================== ACTIONS & HELPERS ====================

    private void StartScenario(ScenarioId scenario)
    {
        _game.Simulation.LoadScenario(scenario);
        _game.ResetAmbientTraffic();
        _game.CenterCameraOnTile(scenario == ScenarioId.KeramatRw04 ? 24 : 18, scenario == ScenarioId.KeramatRw04 ? 22 : 16);
        _titleOverlay.SetHasActiveSession(true);
        _titleOverlay.IsVisible = false;
        _rightPanelDirty = true;
        RefreshHud();
        _blitzView.Focus();
    }

    private void SetLanguage(Language lang)
    {
        _lang = lang;
        _btnLang.Content = lang == Language.Indonesian ? "ID" : "EN";
        _topSubtitleTxt.Text = Loc.T(lang, "SIM NDESO · KEPALA DESA", "SIM NDESO · VILLAGE HEAD");
        _leftHeaderTxt.Text = Loc.T(lang, "TATA RUANG & BANGUNAN", "VILLAGE CONSTRUCTION");
        _rightHeaderTxt.Text = Loc.T(lang, "BALAI DESA · KOMANDO", "VILLAGE HALL · COMMAND");
        _gossipHeaderTxt.Text = Loc.T(lang, "💬 GRUP WA WARGA & GOSIP KAMPUNG", "💬 VILLAGE WHATSAPP RUMOR FEED");
        _kentonganSubTxt.Text = Loc.T(lang, "RONDA MALAM (K)", "NIGHT WATCH (K)");
        _titleOverlay.SetLanguage(lang);
        UpdateToolButtons();
        RebuildCategories();
        RebuildBuildingList();
        RebuildOverlayBar();
        RebuildRightTabs();
        _rightPanelDirty = true;
        RefreshHud();
    }

    private void SetTool(ToolMode mode)
    {
        _game.ActiveTool = mode;
        UpdateToolButtons();
        RebuildBuildingList();
    }

    private void UpdateToolButtons()
    {
        _btnToolBuild.Content = Loc.T(_lang, "🔨 Bangun", "🔨 Build");
        _btnToolInspect.Content = Loc.T(_lang, "🔍 Cek", "🔍 Inspect");
        _btnToolBulldoze.Content = Loc.T(_lang, "💥 Hapus", "💥 Clear");

        ApplyActiveStyle(_btnToolBuild, _game.ActiveTool == ToolMode.Build);
        ApplyActiveStyle(_btnToolInspect, _game.ActiveTool == ToolMode.Inspect);
        ApplyActiveStyle(_btnToolBulldoze, _game.ActiveTool == ToolMode.Bulldoze);
    }

    private static void ApplyActiveStyle(Button b, bool active)
    {
        b.Background = active ? NusantaraTheme.BrassGoldBrush : NusantaraTheme.TeakElevatedBrush;
        b.Foreground = active ? NusantaraTheme.TeakVoidBrush : NusantaraTheme.LontarTextBrush;
        b.BorderBrush = active ? NusantaraTheme.BrassBrightBrush : NusantaraTheme.TeakRimBrush;
    }

    private void SetSpeed(float speed, int activeIdx)
    {
        _game.SimulationSpeed = speed;
        for (int i = 0; i < _speedButtons.Length; i++)
            ApplyActiveStyle(_speedButtons[i], i == activeIdx);
    }

    private void ToggleMute()
    {
        _game.Audio.IsMuted = !_game.Audio.IsMuted;
        _btnMute.Content = _game.Audio.IsMuted ? "🔇" : "🔊";
    }

    private void ToggleLeftDock()
    {
        _leftDockOpen = !_leftDockOpen;
        _leftDockShell.IsVisible = _leftDockOpen;
    }

    private void ToggleRightDock()
    {
        _rightDockOpen = !_rightDockOpen;
        _rightDockShell.IsVisible = _rightDockOpen;
    }

    private void TriggerKentongan()
    {
        _game.Simulation.RingKentonganRonda();
        _game.TriggerShake(5.5f, 0.35f);
        ShowToast(Loc.T(_lang, "🔔 Tung-tung-tung! Satgas Ronda Malam dikerahkan!", "🔔 Knock-knock! Night Watch patrols deployed!"), false);
        _rightPanelDirty = true;
        RefreshHud();
    }

    private void RunCampaign(string actionId)
    {
        bool ok = _game.Simulation.TryRunCampaignAction(actionId, out var idM, out var enM);
        ShowToast(Loc.T(_lang, idM, enM), !ok);
        _rightPanelDirty = true;
        RefreshHud();
    }

    private void SaveVillageToDisk()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_saveFilePath)!);
            File.WriteAllText(_saveFilePath, VillageSerializer.Serialize(_game.Simulation));
            ShowToast(Loc.T(_lang, "💾 Desa berhasil disimpan!", "💾 Village saved to disk!"), false);
        }
        catch (Exception ex)
        {
            ShowToast($"Save error: {ex.Message}", true);
        }
    }

    private void LoadVillageFromDisk()
    {
        try
        {
            if (!File.Exists(_saveFilePath))
            {
                ShowToast(Loc.T(_lang, "Belum ada file simpanan desa.", "No saved village file found yet."), true);
                return;
            }
            string json = File.ReadAllText(_saveFilePath);
            if (VillageSerializer.TryDeserialize(json, _game.Simulation))
            {
                _titleOverlay.SetHasActiveSession(true);
        _titleOverlay.IsVisible = false;
                _game.CenterCameraOnTile(18, 16);
                _rightPanelDirty = true;
                RefreshHud();
                ShowToast(Loc.T(_lang, "📂 Data desa berhasil dimuat!", "📂 Saved village loaded!"), false);
            }
        }
        catch (Exception ex)
        {
            ShowToast($"Load error: {ex.Message}", true);
        }
    }

    private void ShowToast(string msg, bool isError)
    {
        _toastText.Text = msg;
        _toastBorder.BorderBrush = isError ? NusantaraTheme.GentengRedBrush : NusantaraTheme.BrassGoldBrush;
        _toastBorder.IsVisible = true;
        _toastHideAt = DateTime.UtcNow.AddSeconds(2.8);
    }

    private static Border WrapSubCard(Control content, IBrush? border = null) => new()
    {
        Background = NusantaraTheme.Brush(NusantaraTheme.TeakOuter, 0.9),
        BorderBrush = border ?? NusantaraTheme.TeakRimBrush,
        BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(12),
        Padding = new Thickness(10, 8),
        Child = content
    };

    private static StackPanel BuildMeterBar(string label, float pct, IBrush barColor)
    {
        var s = new StackPanel { Spacing = 2 };
        var top = new DockPanel();
        var val = NusantaraTheme.MonoValue($"{pct:0}%", 10, barColor);
        DockPanel.SetDock(val, Dock.Right);
        top.Children.Add(val);
        top.Children.Add(new TextBlock { Text = label, FontSize = 11, Foreground = NusantaraTheme.LontarSubBrush });
        s.Children.Add(top);
        s.Children.Add(BuildThinBar(pct, barColor));
        return s;
    }

    private static Border BuildThinBar(float pct, IBrush fill)
    {
        double clamped = Math.Clamp(pct / 100.0, 0.0, 1.0);
        return new Border
        {
            Height = 6,
            CornerRadius = new CornerRadius(3),
            Background = NusantaraTheme.TeakElevatedBrush,
            ClipToBounds = true,
            Child = new Border
            {
                HorizontalAlignment = HorizontalAlignment.Left,
                Width = 264 * clamped,
                CornerRadius = new CornerRadius(3),
                Background = fill
            }
        };
    }

    private static DockPanel BuildLedgerRow(string label, long amount, bool positive, bool bold = false)
    {
        var d = new DockPanel();
        var v = NusantaraTheme.MonoValue($"{(amount >= 0 ? "+" : "")}{Loc.FormatRupiah(amount)}", bold ? 12 : 11,
            positive ? NusantaraTheme.PaddyGreenBrush : NusantaraTheme.GentengRedBrush);
        if (bold) v.FontWeight = FontWeight.Bold;
        DockPanel.SetDock(v, Dock.Right);
        d.Children.Add(v);
        d.Children.Add(new TextBlock
        {
            Text = label,
            FontSize = bold ? 12 : 11,
            FontWeight = bold ? FontWeight.Bold : FontWeight.Normal,
            Foreground = bold ? NusantaraTheme.LontarTextBrush : NusantaraTheme.LontarSubBrush
        });
        return d;
    }

    protected override void OnClosed(EventArgs e)
    {
        _uiTimer.Stop();
        _game.Dispose();
        base.OnClosed(e);
    }

    // ==================== AUTOMATED SCREENSHOT HARNESS ====================

    private async Task CaptureShowcaseScreenshotsAsync(string outDir)
    {
        Directory.CreateDirectory(outDir);
        await Task.Delay(700);

        // 1. Title & Scenario Launcher Screen
        SaveWindowPng(Path.Combine(outDir, "01-title-screen.png"));

        // 2. Daylight Desa Sukamaju (build Masjid, Alun-Alun, Pasar Malam & rich farmland patchwork!)
        StartScenario(ScenarioId.Sukamaju);
        _game.Simulation.TryPlaceBuilding(21, 14, BuildingType.AlunAlun, out _, out _);
        _game.Simulation.TryPlaceBuilding(22, 13, BuildingType.Masjid, out _, out _);
        _game.Simulation.TryPlaceBuilding(23, 16, BuildingType.PasarMalam, out _, out _);
        // Enrich RW 02 Sawah Kulon with diverse seamless crops for visual showcase
        _game.Simulation.TryPlaceBuilding(7, 15, BuildingType.Sawah, out _, out _);
        _game.Simulation.TryPlaceBuilding(6, 15, BuildingType.Sawah, out _, out _);
        _game.Simulation.TryPlaceBuilding(7, 18, BuildingType.Singkong, out _, out _);
        _game.Simulation.TryPlaceBuilding(8, 18, BuildingType.Bawang, out _, out _);
        _game.Simulation.TryPlaceBuilding(6, 17, BuildingType.Tebu, out _, out _);
        for (int ty = 14; ty <= 19; ty++)
            for (int tx = 6; tx <= 10; tx++)
                _game.Simulation.GetTileRef(tx, ty).GrowthProgress = 1f;
        _game.CenterCameraOnTile(18.0f, 15.8f);
        _game.ZoomBy(0.06f);
        _activeRightTab = 0;
        RebuildRightTabs();
        _rightPanelDirty = true;
        RefreshHud();
        InvalidateMeasure();
        InvalidateArrange();
        UpdateLayout();
        await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Render);
        await Task.Delay(750);
        SaveWindowPng(Path.Combine(outDir, "02-village-daylight.png"));

        // 2b. Dedicated Farmland, Seamless Sawah & Living Traffic Close-Up (RW 02 Sawah Kulon + River Bridge!)
        _game.CenterCameraOnTile(10.5f, 16.5f);
        _game.ZoomBy(0.16f);
        await Task.Delay(650);
        SaveWindowPng(Path.Combine(outDir, "07-farmland-traffic.png"));
        _game.ZoomBy(-0.16f);

        // 3. Malam Jumat Kliwon at Kuburan RW 04 with Pocong, Kuntilanak & Dynamic 2D Lighting!
        _game.Simulation.SetTimePreset(21.4f, setJumatKliwon: true);
        _game.Simulation.SpawnMysticalEntity(MysticalCreatureType.Pocong, 26.2f, 25.5f);
        _game.Simulation.SpawnMysticalEntity(MysticalCreatureType.Kuntilanak, 27.6f, 25.0f);
        _game.Simulation.SpawnMysticalEntity(MysticalCreatureType.Leak, 24.5f, 23.2f);
        _game.Simulation.RingKentonganRonda();
        _game.CenterCameraOnTile(25.2f, 24.5f);
        _activeRightTab = 4;
        RebuildRightTabs();
        _rightPanelDirty = true;
        RefreshHud();
        await Task.Delay(750);
        SaveWindowPng(Path.Combine(outDir, "03-malam-jumat-kliwon.png"));

        // 4. RT/RW Data Overlay + Dynamic Commodity Market Sparklines
        _game.Simulation.SetTimePreset(10.5f);
        _game.Simulation.Weather = WeatherType.Cerah;
        _game.OverlayMode = MapOverlayMode.RtRw;
        RebuildOverlayBar();
        _game.CenterCameraOnTile(17.5f, 16.5f);
        _activeRightTab = 2;
        RebuildRightTabs();
        _rightPanelDirty = true;
        RefreshHud();
        await Task.Delay(650);
        SaveWindowPng(Path.Combine(outDir, "04-market-rtrw-overlay.png"));

        // 5. English UI + Pilkades Politics + UFO Cattle Abduction Beam!
        _game.OverlayMode = MapOverlayMode.Normal;
        SetLanguage(Language.English);
        _game.Simulation.SetTimePreset(18.9f);
        _game.Simulation.TriggerRarePhenomenon(RarePhenomenonType.UfoAbduction);
        _game.Simulation.RarePhenomenon.UfoX = 9.5f;
        _game.Simulation.RarePhenomenon.UfoY = 18.0f;
        _game.Simulation.RarePhenomenon.TargetX = 9.5f;
        _game.Simulation.RarePhenomenon.TargetY = 18.0f;
        _game.Simulation.RarePhenomenon.BeamProgress = 0.45f;
        _game.CenterCameraOnTile(10.5f, 17.5f);
        _activeRightTab = 3;
        RebuildRightTabs();
        _rightPanelDirty = true;
        RefreshHud();
        await Task.Delay(700);
        SaveWindowPng(Path.Combine(outDir, "05-pilkades-ufo-english.png"));

        // 6. Interactive Kepala Desa Decision Modal (Hoax WA Pocong RW 04 with Rodin Art!)
        SetLanguage(Language.Indonesian);
        _game.Simulation.TriggerInteractiveDecision(DisasterType.HoaxWhatsApp);
        await Task.Delay(500);
        SaveWindowPng(Path.Combine(outDir, "06-decision-modal.png"));

        Close();
    }

    private void SaveWindowPng(string path)
    {
        Measure(ClientSize);
        Arrange(new Rect(ClientSize));
        UpdateLayout();
        double scale = RenderScaling <= 0 ? 1.0 : RenderScaling;
        var pxSize = new PixelSize(
            Math.Max(1, (int)Math.Round(Bounds.Width * scale)),
            Math.Max(1, (int)Math.Round(Bounds.Height * scale)));
        using var bmp = new RenderTargetBitmap(pxSize, new Vector(96 * scale, 96 * scale));
        bmp.Render(this);
        bmp.Save(path);
    }
}
