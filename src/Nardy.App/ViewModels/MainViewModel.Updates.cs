using System.Globalization;
using Nardy.App.Services;
using Nardy.App.Services.Updates;

namespace Nardy.App.ViewModels;

/// <summary>Проверка обновлений при запуске и из настроек, загрузка и запуск установки.</summary>
public sealed partial class MainViewModel
{
    private const string UpdateCheckingText = "Проверка обновлений…";
    private const string UpdateCurrentTextTemplate = "Установлена версия {0}.";
    private const string UpdateFreshTextTemplate = "Установлена самая свежая версия ({0}).";
    private const string UpdateAvailableTextTemplate = "Доступна версия {0}.";
    private const string UpdateDownloadedText = "Обновление скачано. Нажмите «Установить».";
    private const string UpdateInstallerStartedText = "Установщик запущен. Следуйте его инструкциям.";
    private const string UpdateManualInstallText = "Обновление скачано. Откройте папку и замените приложение вручную.";

    private readonly IUpdateService _updates;
    private bool _autoUpdateCheckStarted;
    private bool _isUpdateBusy;
    private bool _isUpdateDownloading;
    private bool _isUpdateBannerVisible;
    private bool _isUpdateInstalled;
    private double _updateProgress;
    private string _updateStatusText = "Проверка обновлений ещё не выполнялась.";
    private string _updateErrorText = string.Empty;
    private UpdateCheck? _updateCheck;
    private UpdateAsset? _updateAsset;
    private string? _downloadedUpdatePath;
    private string? _dismissedUpdateVersion;
    private DelegateCommand? _checkUpdatesCommand;
    private DelegateCommand? _updateActionCommand;
    private DelegateCommand? _dismissUpdateCommand;

    /// <summary>Команда «Проверить обновления» в настройках.</summary>
    public DelegateCommand CheckUpdatesCommand => _checkUpdatesCommand ??= new DelegateCommand(_ => _ = CheckUpdatesAsync(manual: true), _ => CanCheckUpdates);

    /// <summary>Команда скачать/установить доступное обновление.</summary>
    public DelegateCommand UpdateActionCommand => _updateActionCommand ??= new DelegateCommand(_ => RunUpdateAction(), _ => CanUpdateAction);

    /// <summary>Команда «Позже» в баннере обновления.</summary>
    public DelegateCommand DismissUpdateCommand => _dismissUpdateCommand ??= new DelegateCommand(_ => DismissUpdate());

    /// <summary>Можно запускать проверку обновлений (нет другой операции).</summary>
    public bool CanCheckUpdates => !_isUpdateBusy;

    /// <summary>Можно скачать или установить обновление.</summary>
    public bool CanUpdateAction => !_isUpdateBusy && _updateAsset is not null && !_isUpdateInstalled;

    /// <summary>Показывать баннер доступного обновления.</summary>
    public bool IsUpdateBannerVisible => _isUpdateBannerVisible;

    /// <summary>Есть более новая версия для этой платформы и она ещё не установлена.</summary>
    public bool IsUpdateAvailable => _updateCheck is { IsNewer: true } && _updateAsset is not null && !_isUpdateInstalled;

    /// <summary>Идёт проверка, загрузка или запуск установщика.</summary>
    public bool IsUpdateBusy => _isUpdateBusy;

    /// <summary>Идёт загрузка файла обновления.</summary>
    public bool IsUpdateDownloading => _isUpdateDownloading;

    /// <summary>Прогресс загрузки в процентах (0..100).</summary>
    public double UpdateProgress => _updateProgress;

    /// <summary>Заголовок баннера обновления.</summary>
    public string UpdateTitleText =>
        _updateCheck is { IsNewer: true } check
            ? $"Доступно обновление {check.Manifest.Version}."
            : string.Empty;

    /// <summary>Текущий статус проверки/загрузки/установки для настроек и баннера.</summary>
    public string UpdateStatusText => _updateStatusText;

    /// <summary>Текст последней ошибки обновления или пустая строка.</summary>
    public string UpdateErrorText => _updateErrorText;

    /// <summary>Есть ли ошибка обновления для показа.</summary>
    public bool HasUpdateError => _updateErrorText.Length > 0;

    /// <summary>Текст кнопки действия обновления.</summary>
    public string UpdateActionText
    {
        get
        {
            if (_isUpdateInstalled)
            {
                return "Установлено";
            }

            if (_isUpdateDownloading)
            {
                return "Загрузка…";
            }

            return _downloadedUpdatePath is null ? "Скачать" : "Установить";
        }
    }

    /// <summary>Один тихий запрос обновлений при запуске приложения; повторные вызовы ничего не делают.</summary>
    /// <returns>Задача проверки.</returns>
    public Task CheckUpdatesOnStartAsync()
    {
        if (_autoUpdateCheckStarted)
        {
            return Task.CompletedTask;
        }

        _autoUpdateCheckStarted = true;
        return CheckUpdatesAsync(manual: false);
    }

    private void DismissUpdate()
    {
        if (_updateCheck is { } check)
        {
            _dismissedUpdateVersion = check.Manifest.Version.ToString();
        }

        _isUpdateBannerVisible = false;
        RefreshUpdateState();
    }

    private void RunUpdateAction()
    {
        if (!CanUpdateAction)
        {
            return;
        }

        if (_downloadedUpdatePath is null)
        {
            _ = DownloadUpdateAsync();
        }
        else
        {
            _ = InstallUpdateAsync();
        }
    }

    private async Task CheckUpdatesAsync(bool manual)
    {
        if (_isUpdateBusy)
        {
            return;
        }

        _isUpdateBusy = true;
        _updateErrorText = string.Empty;
        if (manual)
        {
            _updateStatusText = UpdateCheckingText;
        }

        RefreshUpdateState();
        try
        {
            var result = await _updates.CheckAsync().ConfigureAwait(true);
            if (result.IsFailure)
            {
                if (manual)
                {
                    _updateStatusText = "Не удалось проверить обновления.";
                    _updateErrorText = result.Error;
                }

                return;
            }

            var check = result.Value;
            _updateCheck = check;
            _updateAsset = check.IsNewer && check.Manifest.Assets.TryGetValue(_updates.PlatformKey, out var asset) ? asset : null;
            _downloadedUpdatePath = null;
            _isUpdateInstalled = false;
            var current = check.Current.ToString();
            var version = check.Manifest.Version.ToString();
            if (!check.IsNewer)
            {
                _updateAsset = null;
                _isUpdateBannerVisible = false;
                _updateStatusText = manual ? string.Format(CultureInfo.CurrentCulture, UpdateFreshTextTemplate, version) : string.Format(CultureInfo.CurrentCulture, UpdateCurrentTextTemplate, current);
                return;
            }

            _updateStatusText = string.Format(CultureInfo.CurrentCulture, UpdateAvailableTextTemplate, version);
            if (_updateAsset is null)
            {
                _isUpdateBannerVisible = false;
                if (manual)
                {
                    _updateErrorText = "Для вашей платформы обновление пока не опубликовано.";
                }

                return;
            }

            _isUpdateBannerVisible = manual || !string.Equals(_dismissedUpdateVersion, version, StringComparison.Ordinal);
        }
        catch (Exception ex)
        {
            UpdateLog.UiFailed(_logger, ex.Message);
            _updateStatusText = "Не удалось проверить обновления.";
            _updateErrorText = ex.Message;
        }
        finally
        {
            _isUpdateBusy = false;
            RefreshUpdateState();
        }
    }

    private async Task DownloadUpdateAsync()
    {
        if (_updateAsset is not { } asset || _isUpdateBusy)
        {
            return;
        }

        _isUpdateBusy = true;
        _isUpdateDownloading = true;
        _updateProgress = 0;
        _updateErrorText = string.Empty;
        _updateStatusText = "Загрузка обновления…";
        RefreshUpdateState();
        try
        {
            var progress = new Progress<UpdateDownloadProgress>(OnUpdateDownloadProgress);
            var result = await _updates.DownloadAsync(asset, progress).ConfigureAwait(true);
            if (result.IsFailure)
            {
                _updateErrorText = result.Error;
                _updateStatusText = "Не удалось скачать обновление.";
                return;
            }

            _downloadedUpdatePath = result.Value;
            _updateProgress = 100;
            _updateStatusText = UpdateDownloadedText;
        }
        catch (Exception ex)
        {
            UpdateLog.UiFailed(_logger, ex.Message);
            _updateErrorText = ex.Message;
            _updateStatusText = "Не удалось скачать обновление.";
        }
        finally
        {
            _isUpdateBusy = false;
            _isUpdateDownloading = false;
            RefreshUpdateState();
        }
    }

    private async Task InstallUpdateAsync()
    {
        if (_downloadedUpdatePath is not { } path || _isUpdateBusy)
        {
            return;
        }

        _isUpdateBusy = true;
        _updateErrorText = string.Empty;
        _updateStatusText = "Запуск установщика…";
        RefreshUpdateState();
        try
        {
            var result = await _updates.InstallAsync(path).ConfigureAwait(true);
            if (result.IsFailure)
            {
                _updateErrorText = result.Error;
                _updateStatusText = "Не удалось запустить установку.";
                return;
            }

            _isUpdateInstalled = true;
            _isUpdateBannerVisible = false;
            _updateStatusText = _updates.PlatformKey.StartsWith("win", StringComparison.Ordinal) || _updates.PlatformKey == "android"
                ? UpdateInstallerStartedText
                : UpdateManualInstallText;
        }
        catch (Exception ex)
        {
            UpdateLog.UiFailed(_logger, ex.Message);
            _updateErrorText = ex.Message;
            _updateStatusText = "Не удалось запустить установку.";
        }
        finally
        {
            _isUpdateBusy = false;
            RefreshUpdateState();
        }
    }

    private void OnUpdateDownloadProgress(UpdateDownloadProgress progress)
    {
        _updateProgress = progress.Percent;
        _updateStatusText = progress.TotalBytes > 0
            ? string.Create(CultureInfo.CurrentCulture, $"Загрузка обновления… {progress.Percent}%")
            : string.Create(CultureInfo.CurrentCulture, $"Загрузка обновления… {progress.BytesReceived / 1048576.0:F1} МБ");
        OnPropertyChanged(nameof(UpdateProgress));
        OnPropertyChanged(nameof(UpdateStatusText));
    }

    private void RefreshUpdateState()
    {
        OnPropertyChanged(nameof(CanCheckUpdates));
        OnPropertyChanged(nameof(CanUpdateAction));
        OnPropertyChanged(nameof(IsUpdateBannerVisible));
        OnPropertyChanged(nameof(IsUpdateAvailable));
        OnPropertyChanged(nameof(IsUpdateBusy));
        OnPropertyChanged(nameof(IsUpdateDownloading));
        OnPropertyChanged(nameof(UpdateProgress));
        OnPropertyChanged(nameof(UpdateTitleText));
        OnPropertyChanged(nameof(UpdateStatusText));
        OnPropertyChanged(nameof(UpdateErrorText));
        OnPropertyChanged(nameof(HasUpdateError));
        OnPropertyChanged(nameof(UpdateActionText));
        _checkUpdatesCommand?.RaiseCanExecuteChanged();
        _updateActionCommand?.RaiseCanExecuteChanged();
        _dismissUpdateCommand?.RaiseCanExecuteChanged();
    }
}
