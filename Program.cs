namespace PixelToad;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        NativeMethods.SetProcessDpiAwarenessContext(NativeMethods.DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2);

        if (args.Length >= 2 && args[0] == "--export-docs")
        {
            SpriteArt.ExportDocsScreenshots(args[1]);
            return;
        }

        if (args.Length >= 2 && args[0] == "--export-orbit")
        {
            SpriteArt.ExportOrbitPreview(args[1]);
            return;
        }

        using var mutex = new Mutex(initiallyOwned: true, name: "PixelToadDesktopPetMutex", out bool createdNew);
        if (!createdNew)
        {
            return;
        }

        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new ToadOverlayForm());
    }
}
