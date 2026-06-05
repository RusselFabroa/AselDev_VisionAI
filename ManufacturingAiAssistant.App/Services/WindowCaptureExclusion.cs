using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using Serilog;

namespace ManufacturingAiAssistant.App.Services;

internal static class WindowCaptureExclusion
{
    private const uint WdaNone = 0x00000000;
    private const uint WdaMonitor = 0x00000001;
    private const uint WdaExcludeFromCapture = 0x00000011;

    public static void Enable(Window window, ILogger? logger = null)
    {
        var handle = new WindowInteropHelper(window).Handle;
        if (handle == IntPtr.Zero)
        {
            return;
        }

        if (SetWindowDisplayAffinity(handle, WdaExcludeFromCapture))
        {
            return;
        }

        if (!SetWindowDisplayAffinity(handle, WdaMonitor))
        {
            logger?.Warning("Unable to exclude window from screen capture. Win32 error: {ErrorCode}", Marshal.GetLastWin32Error());
        }
    }

    public static void Disable(Window window)
    {
        var handle = new WindowInteropHelper(window).Handle;
        if (handle != IntPtr.Zero)
        {
            SetWindowDisplayAffinity(handle, WdaNone);
        }
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetWindowDisplayAffinity(IntPtr hWnd, uint dwAffinity);
}
