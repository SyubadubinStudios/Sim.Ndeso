using Avalonia;

namespace SimNdeso.Desktop;

internal static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        return AppBuilder.Configure(() => new App(args))
            .UsePlatformDetect()
            .LogToTrace()
            .StartWithClassicDesktopLifetime(args);
    }
}
