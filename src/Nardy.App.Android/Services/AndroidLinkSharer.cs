using Android.Content;
using Nardy.App.Services;
using Result = Nardy.Core.Result;

namespace Nardy.App.Android.Services;

/// <summary>Передача ссылки на релиз: системное окно «Поделиться» Android (<c>ACTION_SEND</c>).</summary>
public sealed class AndroidLinkSharer : ILinkSharer
{
    private readonly Context _context;
    private readonly Func<Activity?> _activity;

    /// <summary>Создаёт сервис.</summary>
    /// <param name="context">Контекст приложения.</param>
    /// <param name="activity">Текущая активность; пока её нет, окно не открыть.</param>
    public AndroidLinkSharer(Context context, Func<Activity?> activity)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(activity);
        _context = context;
        _activity = activity;
    }

    /// <inheritdoc />
    public Task<Result> ShareAsync(string title, string url, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return Task.FromResult(Result.Fail("Ссылка на релиз пуста."));
        }

        try
        {
            var send = new Intent(Intent.ActionSend);
            send.SetType("text/plain");
            send.PutExtra(Intent.ExtraText, url);
            send.PutExtra(Intent.ExtraSubject, title);
            var chooser = Intent.CreateChooser(send, title);
            var activity = _activity();
            if (activity is not null)
            {
                activity.StartActivity(chooser);
            }
            else
            {
                chooser?.AddFlags(ActivityFlags.NewTask);
                _context.StartActivity(chooser);
            }

            return Task.FromResult(Result.Ok());
        }
        catch (ActivityNotFoundException ex)
        {
            return Task.FromResult(Result.Fail("Не удалось открыть окно «Поделиться»: " + ex.Message));
        }
    }
}
