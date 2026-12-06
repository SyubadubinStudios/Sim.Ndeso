using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;
using SimNdeso.Desktop.Theme;

namespace SimNdeso.Desktop;

public sealed class App(string[] args) : Application
{
    public override void Initialize()
    {
        Styles.Add(new FluentTheme());
        RequestedThemeVariant = ThemeVariant.Dark;
        NusantaraTheme.ApplyGlobalStyles(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            desktop.MainWindow = new MainWindow(args);
        base.OnFrameworkInitializationCompleted();
    }
}
