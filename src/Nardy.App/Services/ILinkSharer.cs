using Nardy.Core;

namespace Nardy.App.Services;

/// <summary>Передача ссылки на последний релиз: Desktop копирует её в буфер обмена, Android открывает окно «Поделиться».</summary>
public interface ILinkSharer
{
    /// <summary>Подпись, которую видит пользователь; на Android — заголовок окна «Поделиться».</summary>
    /// <param name="title">Текст приглашения.</param>
    /// <param name="url">Полный адрес ссылки.</param>
    /// <param name="cancellationToken">Отмена.</param>
    /// <returns>Успех или отказ с русским текстом.</returns>
    Task<Result> ShareAsync(string title, string url, CancellationToken cancellationToken = default);
}

/// <summary>Заглушка передачи ссылки: платформа не умеет делиться — тесты, smoke и render.</summary>
public sealed class NullLinkSharer : ILinkSharer
{
    /// <inheritdoc />
    public Task<Result> ShareAsync(string title, string url, CancellationToken cancellationToken = default) =>
        Task.FromResult(Result.Fail("Передача ссылки на этой платформе недоступна."));
}

/// <summary>Постоянные адреса GitHub, которые показываются пользователю.</summary>
public static class ReleaseLinks
{
    /// <summary>Страница последнего стабильного релиза (GitHub сам перенаправляет на него).</summary>
    public const string LatestReleasePage = "https://github.com/Dzirt089/NardyEngine/releases/latest";
}
