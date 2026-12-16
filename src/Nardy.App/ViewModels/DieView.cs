namespace Nardy.App.ViewModels;

/// <summary>Кубик для отрисовки: значение и признак «уже использован».</summary>
/// <param name="Value">Значение кубика, 1..6.</param>
/// <param name="Used">Кубик уже сыгран в этой очереди.</param>
public sealed record DieView(int Value, bool Used);
