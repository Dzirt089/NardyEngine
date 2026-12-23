using Nardy.App.Services;
using Nardy.App.Services.Updates;

namespace Nardy.App.ViewModels;

/// <summary>Экран «О программе»: версия, обновления и передача ссылки на последний релиз (спека 33).</summary>
public sealed partial class MainViewModel
{
    private const string ReleaseShareTitle = "Nardy Engine — последний релиз";
    private const string ReleaseLinkSharedText = "Ссылка на последний релиз передана.";
    private const string ReleaseLinkFailedText = "Не удалось передать ссылку.";

    private readonly ILinkSharer _linkSharer;
    private string _releaseLinkStatusText = string.Empty;
    private bool _isSharingReleaseLink;
    private DelegateCommand? _shareReleaseLinkCommand;

    /// <summary>Ссылка на страницу последнего релиза в GitHub.</summary>
    public string LatestReleaseUrl => ReleaseLinks.LatestReleasePage;

    /// <summary>Статус последней передачи ссылки на релиз.</summary>
    public string ReleaseLinkStatusText => _releaseLinkStatusText;

    /// <summary>Есть ли статус передачи ссылки для показа.</summary>
    public bool HasReleaseLinkStatus => _releaseLinkStatusText.Length > 0;

    /// <summary>Команда «Поделиться ссылкой»: передаёт ссылку на последний релиз.</summary>
    public DelegateCommand ShareReleaseLinkCommand => _shareReleaseLinkCommand ??= new DelegateCommand(_ => _ = ShareReleaseLinkAsync(), _ => !_isSharingReleaseLink);

    private async Task ShareReleaseLinkAsync()
    {
        if (_isSharingReleaseLink)
        {
            return;
        }

        _isSharingReleaseLink = true;
        _shareReleaseLinkCommand?.RaiseCanExecuteChanged();
        try
        {
            var result = await _linkSharer.ShareAsync(ReleaseShareTitle, LatestReleaseUrl).ConfigureAwait(true);
            _releaseLinkStatusText = result.IsFailure ? ReleaseLinkFailedText + " " + result.Error : ReleaseLinkSharedText;
        }
        catch (Exception ex)
        {
            UpdateLog.UiFailed(_logger, ex.Message);
            _releaseLinkStatusText = ReleaseLinkFailedText;
        }
        finally
        {
            _isSharingReleaseLink = false;
            _shareReleaseLinkCommand?.RaiseCanExecuteChanged();
            OnPropertyChanged(nameof(ReleaseLinkStatusText));
            OnPropertyChanged(nameof(HasReleaseLinkStatus));
        }
    }
}
