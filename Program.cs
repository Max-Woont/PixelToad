namespace PixelToad;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        // Enable PerMonitorV2 DPI awareness for razor-sharp pixels at any Windows scale factor
        NativeMethods.SetProcessDpiAwarenessContext(NativeMethods.DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2);

        // Optional preview export mode for visual sprite verification
        if (args.Length >= 2 && args[0] == "--preview")
        {
            SpriteArt.ExportPreviewSheet(args[1], scale: 4);
            return;
        }

        // Prevent accidental duplicate instances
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
