using System.Diagnostics;

namespace BasicCrm.Host.Desktop;

public static class Browser
{
    public static void Open(string url) => Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
}
