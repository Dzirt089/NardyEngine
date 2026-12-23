using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Nardy.App.Services;

namespace Nardy.App.Desktop.Services;

/// <summary>Передача ссылки на Desktop: копирует её в буфер обмена главного окна.</summary>
public sealed class DesktopLinkSharer : ILinkSharer
{
    /// <inheritdoc />
    public async Task<Result> ShareAsync(string title, string url, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return Result.Fail("Ссылка на релиз пуста.");
        }

        var window = (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow;
        var clipboard = TopLevel.GetTopLevel(window)?.Clipboard;
        if (clipboard is null)
        {
            return Result.Fail("Буфер обмена недоступен.");
        }

        try
        {
            await clipboard.SetTextAsync(url).ConfigureAwait(true);
            return Result.Ok();
        }
        catch (ExternalException ex)
        {
            return Result.Fail("Не удалось скопировать ссылку: " + ex.Message);
        }
    }
}
