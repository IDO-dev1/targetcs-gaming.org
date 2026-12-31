using System.Windows.Forms;
using TargetCS_Gaming.org.Helpers;
using TargetCS_Gaming.org.Services;

namespace TargetCS_Gaming.org;

internal static class Program
{
    private const string SingleInstanceName = "TargetCS-Gaming.org-SingleInstance";

    [STAThread]
    static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();

        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => AppLog.Error("Unhandled UI error", e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            AppLog.Error("Fatal error", e.ExceptionObject as Exception);

        var silent = CommandLineParser.HasFlag(args, "--silent");
        var startup = CommandLineParser.HasFlag(args, "--startup");
        var exitAfterUpdate = CommandLineParser.HasFlag(args, "--exit-after-update");

        // Only one copy at a time: a startup launch must not run alongside an open window.
        using var instanceLock = new Mutex(initiallyOwned: false, SingleInstanceName, out bool isFirstInstance);
        if (!isFirstInstance)
        {
            if (!silent && !startup)
            {
                MessageBox.Show(
                    "TargetCS-Gaming.org is already running.",
                    "TargetCS-Gaming.org",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }

            return;
        }

        AppLog.Info($"Starting version {AppInfo.VersionString}.");
        Application.Run(new MainForm(silent, startup, exitAfterUpdate));
    }
}
