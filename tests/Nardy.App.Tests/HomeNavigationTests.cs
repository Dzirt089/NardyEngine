using Nardy.App.Tests.Support;
using Nardy.App.ViewModels;

namespace Nardy.App.Tests;

/// <summary>Главный экран и переходы между разделами: выбор режима, настройка партии, меню, обучение (спека 24).</summary>
public sealed class HomeNavigationTests
{
    private static MainViewModel Model() => new ViewModelFixture(ViewModelFixture.SeedWithoutDouble).ViewModel;

    [Fact]
    public void Команда_коротких_нард_выбирает_короткий_вариант_и_открывает_настройку()
    {
        var viewModel = Model();

        viewModel.OpenShortAiCommand.Execute(null);

        Assert.True(viewModel.IsLobbyOpen && !viewModel.IsHomeOpen && !viewModel.IsMenuOpen && !viewModel.IsArenaOpen);
        Assert.True(viewModel.IsAiSetup && !viewModel.IsFriendSetup);
        Assert.Equal(NardyVariant.Short, viewModel.SelectedVariant.Variant);
        Assert.Equal("Короткие нарды с ИИ", viewModel.SetupTitle);
    }

    [Fact]
    public void Команда_длинных_нард_выбирает_длинный_вариант_и_открывает_настройку()
    {
        var viewModel = Model();

        viewModel.OpenLongAiCommand.Execute(null);

        Assert.True(viewModel.IsLobbyOpen && viewModel.IsAiSetup && !viewModel.IsFriendSetup);
        Assert.Equal(NardyVariant.Long, viewModel.SelectedVariant.Variant);
        Assert.Equal("Длинные нарды с ИИ", viewModel.SetupTitle);
    }

    [Fact]
    public void Команда_партии_с_другом_открывает_настройку_без_ИИ()
    {
        var viewModel = Model();

        viewModel.OpenFriendGameCommand.Execute(null);

        Assert.True(viewModel.IsLobbyOpen && viewModel.IsFriendSetup && !viewModel.IsAiSetup);
        Assert.Equal("Партия с другом", viewModel.SetupTitle);
        Assert.Contains("одном устройстве", viewModel.SetupSubtitle, StringComparison.Ordinal);
    }

    [Fact]
    public void Команда_меню_открывает_меню()
    {
        var viewModel = Model();

        viewModel.OpenMenuCommand.Execute(null);

        Assert.True(viewModel.IsMenuOpen && !viewModel.IsHomeOpen && !viewModel.IsLobbyOpen && !viewModel.IsArenaOpen);
    }

    [Fact]
    public void Команда_главной_возвращает_на_главный_экран()
    {
        var viewModel = Model();
        viewModel.OpenMenuCommand.Execute(null);

        viewModel.OpenHomeCommand.Execute(null);

        Assert.True(viewModel.IsHomeOpen && !viewModel.IsMenuOpen && !viewModel.IsLobbyOpen && !viewModel.IsArenaOpen);
    }

    [Fact]
    public void Команда_о_программе_открывает_окно_с_главного_и_назад_возвращает_на_главный()
    {
        var viewModel = Model();
        viewModel.OpenHomeCommand.Execute(null);

        viewModel.OpenAboutCommand.Execute(null);
        var opened = viewModel.IsAboutOpen && !viewModel.IsHomeOpen && !viewModel.IsArenaOpen;
        var back = viewModel.GoBack();

        Assert.True(opened && back && viewModel.IsHomeOpen && !viewModel.IsAboutOpen);
    }

    [Fact]
    public void Статистика_открывается_из_меню_и_назад_возвращает_в_меню()
    {
        var viewModel = Model();
        viewModel.OpenHomeCommand.Execute(null);
        viewModel.OpenMenuCommand.Execute(null);

        viewModel.OpenStatsCommand.Execute(null);
        var opened = viewModel.IsStatsOpen && !viewModel.IsMenuOpen;
        var back = viewModel.GoBack();

        Assert.True(opened && back && viewModel.IsMenuOpen && !viewModel.IsStatsOpen);
    }

    [Fact]
    public void Кнопка_назад_из_арены_возвращает_в_лобби()
    {
        var viewModel = Model();
        viewModel.OpenShortAiCommand.Execute(null);
        viewModel.PlayCommand.Execute(null);

        var handled = viewModel.GoBack();

        Assert.True(handled && viewModel.IsLobbyOpen && !viewModel.IsArenaOpen);
    }

    [Fact]
    public void Возврат_с_арены_в_лобби_сохраняет_партию_для_продолжения()
    {
        var viewModel = Model();
        viewModel.OpenShortAiCommand.Execute(null);
        viewModel.PlayCommand.Execute(null);

        viewModel.GoBack();

        Assert.True(viewModel.CanContinue);
    }

    [Fact]
    public void Кнопка_назад_из_лобби_возвращает_на_главный_экран()
    {
        var viewModel = Model();
        viewModel.OpenHomeCommand.Execute(null);
        viewModel.OpenShortAiCommand.Execute(null);

        var handled = viewModel.GoBack();

        Assert.True(handled && viewModel.IsHomeOpen && !viewModel.IsLobbyOpen);
    }

    [Fact]
    public void Кнопка_назад_на_главном_экране_не_перехватывается()
    {
        var viewModel = Model();
        viewModel.OpenHomeCommand.Execute(null);

        Assert.False(viewModel.GoBack());
    }

    [Fact]
    public void Кнопка_назад_с_арены_без_истории_возвращает_на_главный_экран()
    {
        var viewModel = Model();

        var handled = viewModel.GoBack();

        Assert.True(handled && viewModel.IsHomeOpen && !viewModel.IsArenaOpen);
    }

    [Fact]
    public void Партия_с_другом_запоминает_режим_после_игры()
    {
        var viewModel = Model();
        viewModel.OpenFriendGameCommand.Execute(null);

        viewModel.PlayCommand.Execute(null);

        Assert.True(viewModel.IsArenaOpen && !viewModel.IsLobbyOpen);
        Assert.True(viewModel.IsFriendGame && !viewModel.IsAiMode);
    }

    [Fact]
    public void Игра_с_ИИ_запоминает_режим_после_игры()
    {
        var viewModel = Model();
        viewModel.OpenShortAiCommand.Execute(null);

        viewModel.PlayCommand.Execute(null);

        Assert.True(viewModel.IsArenaOpen);
        Assert.True(!viewModel.IsFriendGame && viewModel.IsAiMode);
    }

    [Fact]
    public void Обучение_с_главного_экрана_открывает_шаги()
    {
        var viewModel = Model();
        viewModel.OpenHomeCommand.Execute(null);

        viewModel.OpenTutorialCommand.Execute(null);

        Assert.True(viewModel.IsTutorialOpen && viewModel.IsHomeOpen);
    }

    [Fact]
    public void Выход_недоступен_без_настольного_приложения()
    {
        Assert.False(Model().CanExit);
    }

    [Fact]
    public void По_умолчанию_модель_не_на_главном_экране()
    {
        var viewModel = Model();

        Assert.True(viewModel.IsArenaOpen && !viewModel.IsHomeOpen && !viewModel.IsLobbyOpen && !viewModel.IsMenuOpen);
    }
}
