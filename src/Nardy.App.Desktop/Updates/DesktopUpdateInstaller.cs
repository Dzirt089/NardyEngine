using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Nardy.App.Services.Updates;

namespace Nardy.App.Desktop.Updates;

/// <summary>Установка обновлений Desktop: Windows — тихий установщик Inno Setup, Linux/macOS — открыть папку с архивом.</summary>
public sealed class DesktopUpdateInstaller : IUpdateInstaller
{
    /// <inheritdoc />
    public string PlatformKey
    {
        get
        {
            var arm = RuntimeInformation.ProcessArchitecture == Architecture.Arm64;
            if (OperatingSystem.IsWindows())
            {
                return arm ? "win-arm64" : "win-x64";
            }

            if (OperatingSystem.IsMacOS())
            {
                return arm ? "osx-arm64" : "osx-x64";
            }

            if (OperatingSystem.IsLinux())
            {
                return arm ? "linux-arm64" : "linux-x64";
            }

            return "unknown";
        }
    }

    /// <inheritdoc />
    public Task<Result> InstallAsync(string filePath, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
        {
            return Task.FromResult(Result.Fail("Файл обновления не найден."));
        }

        try
        {
            if (OperatingSystem.IsWindows())
            {
                if (!filePath.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                {
                    return Task.FromResult(Result.Fail("Для Windows ожидается установщик .exe."));
                }

                Start(filePath, "/VERYSILENT", "/SUPPRESSMSGBOXES", "/NORESTART");
                return Task.FromResult(Result.Ok());
            }

            if (OperatingSystem.IsMacOS())
            {
                Start("open", "-R", filePath);
                return Task.FromResult(Result.Ok());
            }

            if (OperatingSystem.IsLinux())
            {
                Start("xdg-open", Path.GetDirectoryName(filePath) ?? ".");
                return Task.FromResult(Result.Ok());
            }

            return Task.FromResult(Result.Fail("Установка обновлений на этой платформе не поддерживается."));
        }
        catch (Win32Exception ex)
        {
            return Task.FromResult(Result.Fail("Не удалось запустить установщик: " + ex.Message));
        }
    }

    private static void Start(string fileName, params string[] arguments)
    {
        var info = new ProcessStartInfo { FileName = fileName, UseShellExecute = false };
        foreach (var argument in arguments)
        {
            info.ArgumentList.Add(argument);
        }

        Process.Start(info);
    }
}
