using Avalonia;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Nardy.App.Desktop;
using Nardy.App.Desktop.Diagnostics;
using Nardy.App.Desktop.Feedback;
using Nardy.App.Desktop.Logging;
using Nardy.App.Desktop.Services;
using Nardy.App.Desktop.Updates;
using Nardy.App.Services;
using Nardy.App.Services.Updates;
using Nardy.App.ViewModels;

namespace Nardy.App.Desktop;

/// <summary>
/// Точка входа Desktop. Проверочные режимы без окна: <c>--smoke</c> и <c>--render &lt;путь.png&gt; [--dark]</c>.
/// Журнал и настройки лежат в каталоге данных платформы (D-011).
/// </summary>
internal static class Program
{
    private const string SmokeFlag = "--smoke";
    private const string RenderFlag = "--render";
    private const string DarkFlag = "--dark";
    private const string DataFolder = "NardyEngine";
    private const string LogsFolder = "logs";
    private const string SettingsFile = "settings.json";
    private const string HistoryFile = "history.json";
    private const string WindowFile = "window.json";
    private const int UsageError = 2;
    private const int StartupError = 1;

    [STAThread]
    public static int Main(string[] args)
    {
        var baseDirectory = AppContext.BaseDirectory;
        using var output = new StreamWriter(Console.OpenStandardOutput(), new System.Text.UTF8Encoding(false)) { AutoFlush = true };

        if (args.Contains(SmokeFlag))
        {
            return SmokeCheck.Run(baseDirectory, output);
        }

        var renderIndex = Array.IndexOf(args, RenderFlag);
        if (renderIndex >= 0)
        {
            if (renderIndex + 1 >= args.Length)
            {
                Console.Error.WriteLine("Использование: --render <путь.png> [--dark]");
                return UsageError;
            }

            return RenderCheck.Run(args[renderIndex + 1], args.Contains(DarkFlag), baseDirectory, output);
        }

        return RunWindow(args, baseDirectory);
    }

    private static int RunWindow(string[] args, string baseDirectory)
    {
        var dataDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), DataFolder);
        var localDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), DataFolder);
        var fileLogger = new FileLoggerProvider(Path.Combine(dataDirectory, LogsFolder), TimeProvider.System, LogLevel.Information);
        // Журнал сбоев (спека 22, §2): основной каталог — данные приложения, запасные — LocalAppData и временный.
        var crashLog = new CrashLog(
            new[] { dataDirectory, localDirectory, Path.Combine(Path.GetTempPath(), DataFolder) },
            TimeProvider.System);
        using var provider = AppComposition.Build(services =>
        {
            services.AddLogging(builder =>
            {
                builder.AddProvider(fileLogger);
                builder.AddProvider(new CrashLogLogger(crashLog));
            });
            services.AddSingleton<ISettingsStore>(sp =>
                new SettingsStore(Path.Combine(dataDirectory, SettingsFile), sp.GetRequiredService<ILogger<SettingsStore>>()));
            services.AddSingleton<IGameHistoryStore>(sp =>
                new GameHistoryStore(Path.Combine(dataDirectory, HistoryFile), sp.GetRequiredService<ILogger<GameHistoryStore>>()));
            services.AddSingleton<IEvaluatorProvider>(sp =>
                EvaluatorSetup.Create(baseDirectory, TextWriter.Null, sp.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(EvaluatorSetup))));
            services.AddSingleton<IGameFeedback, WindowsSoundFeedback>();
            services.AddSingleton<IUpdateInstaller, DesktopUpdateInstaller>();
            services.AddSingleton<ILinkSharer, DesktopLinkSharer>();
            services.AddSingleton<IWindowPlacementStore>(sp =>
                new WindowPlacementStore(Path.Combine(dataDirectory, WindowFile), sp.GetRequiredService<ILogger<WindowPlacementStore>>()));
        });

        var logger = provider.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(Program));
        DesktopLog.Started(logger, baseDirectory);
        try
        {
            return AppComposition.CreateAppBuilder(provider)
                .UsePlatformDetect()
                .StartWithClassicDesktopLifetime(args);
        }
        catch (Exception ex)
        {
            // Окна нет, показать ошибку некому: она уходит в журнал и файл сбоев, код возврата сообщает о сбое запуска.
            DesktopLog.StartupFailed(logger, ex);
            crashLog.Write(nameof(Program), ex);
            return StartupError;
        }
    }
}
