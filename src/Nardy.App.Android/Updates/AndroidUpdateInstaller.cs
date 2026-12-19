using Android.Content;
using Nardy.App.Services.Updates;
using Result = Nardy.Core.Result;

namespace Nardy.App.Android.Updates;

/// <summary>Установка обновления Android: копирует APK в files/updates и открывает системный установщик через FileProvider.</summary>
public sealed class AndroidUpdateInstaller : IUpdateInstaller
{
    private readonly Context _context;

    /// <summary>Создаёт установщик.</summary>
    /// <param name="context">Контекст приложения.</param>
    public AndroidUpdateInstaller(Context context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _context = context;
    }

    /// <inheritdoc />
    public string PlatformKey => "android";

    /// <inheritdoc />
    public Task<Result> InstallAsync(string filePath, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
        {
            return Task.FromResult(Result.Fail("Файл обновления не найден."));
        }

        try
        {
            var updatesDirectory = Path.Combine(_context.FilesDir!.AbsolutePath, "updates");
            Directory.CreateDirectory(updatesDirectory);
            var target = Path.Combine(updatesDirectory, "NardyEngine-update.apk");
            File.Copy(filePath, target, overwrite: true);
            var uri = AndroidX.Core.Content.FileProvider.GetUriForFile(
                _context,
                _context.PackageName + ".fileprovider",
                new Java.IO.File(target));
            var intent = new Intent(Intent.ActionView);
            intent.SetDataAndType(uri, "application/vnd.android.package-archive");
            intent.AddFlags(ActivityFlags.GrantReadUriPermission | ActivityFlags.NewTask);
            _context.StartActivity(intent);
            return Task.FromResult(Result.Ok());
        }
        catch (Exception ex) when (ex is Java.IO.IOException or ActivityNotFoundException or InvalidOperationException or UnauthorizedAccessException)
        {
            return Task.FromResult(Result.Fail("Не удалось открыть установщик Android: " + ex.Message));
        }
    }
}
