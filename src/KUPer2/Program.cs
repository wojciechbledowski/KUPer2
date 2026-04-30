using KUPer2.Forms;
using KUPer2.Services;
using QuestPDF.Infrastructure;
using Serilog;

namespace KUPer2;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        // Configure Serilog — daily rolling file in %APPDATA%\KUPer2\logs
        var logDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "KUPer2", "logs");
        Directory.CreateDirectory(logDir);

        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Debug()
            .WriteTo.File(
                path: Path.Combine(logDir, "kuper-.log"),
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 30,
                outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} [{Level:u3}] {Message:lj}{NewLine}{Exception}")
            .CreateLogger();

        Log.Information("KUPer2 starting");

        // QuestPDF — community license (free for internal / open-source use)
        QuestPDF.Settings.License = LicenseType.Community;

        try
        {
            ApplicationConfiguration.Initialize();
            var config = ConfigService.Load();
            Log.Information("Config loaded from {Path}", ConfigService.ConfigFilePath);
            Application.Run(new MainForm(config));
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "Unhandled exception at startup");
            MessageBox.Show($"Error: {ex.Message}", "KUPer2 — error",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            Log.Information("KUPer2 shutting down");
            Log.CloseAndFlush();
        }
    }
}