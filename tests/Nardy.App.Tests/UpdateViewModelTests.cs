using Nardy.App.Services;
using Nardy.App.Services.Updates;
using Nardy.App.Tests.Support;
using Nardy.App.ViewModels;

namespace Nardy.App.Tests;

public sealed class UpdateViewModelTests
{
    private const string Hash = "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";

    private static UpdateCheck Check(string version, string current = "0.2-preview.9", string platform = "win-x64")
    {
        var manifest = UpdateManifestParser.Parse(
            "{\"version\":\"" + version + "\",\"tag\":\"v" + version + "\",\"assets\":{\"" + platform
            + "\":{\"name\":\"setup.exe\",\"url\":\"https://example.test/setup.exe\",\"sha256\":\"" + Hash + "\",\"size\":10}}}").Value;
        return new UpdateCheck(manifest, AppSemanticVersion.Parse(current).Value, manifest.Version > AppSemanticVersion.Parse(current).Value);
    }

    private static ViewModelFixture Fixture(StubUpdateService service) =>
        new(ViewModelFixture.SeedWithoutDouble, updateService: service);

    [Fact]
    public async Task Тихая_автопроверка_показывает_баннер_при_новой_версии()
    {
        var service = new StubUpdateService { OnCheck = _ => Task.FromResult(Result<UpdateCheck>.Ok(Check("0.2-preview.10"))) };
        var viewModel = Fixture(service).ViewModel;

        await viewModel.CheckUpdatesOnStartAsync();

        Assert.True(viewModel.IsUpdateBannerVisible);
        Assert.True(viewModel.IsUpdateAvailable);
        Assert.Contains("0.2-preview.10", viewModel.UpdateTitleText);
        Assert.Equal(1, service.CheckCalls);
    }

    [Fact]
    public async Task Повторный_запуск_автопроверки_не_дублирует_запрос()
    {
        var service = new StubUpdateService { OnCheck = _ => Task.FromResult(Result<UpdateCheck>.Ok(Check("0.2-preview.9"))) };
        var viewModel = Fixture(service).ViewModel;

        await viewModel.CheckUpdatesOnStartAsync();
        await viewModel.CheckUpdatesOnStartAsync();

        Assert.Equal(1, service.CheckCalls);
        Assert.False(viewModel.IsUpdateBannerVisible);
    }

    [Fact]
    public async Task Ошибка_автопроверки_не_показывается_пользователю()
    {
        var service = new StubUpdateService { OnCheck = _ => Task.FromResult(Result<UpdateCheck>.Fail("нет сети")) };
        var viewModel = Fixture(service).ViewModel;

        await viewModel.CheckUpdatesOnStartAsync();

        Assert.False(viewModel.IsUpdateBannerVisible);
        Assert.False(viewModel.HasUpdateError);
    }

    [Fact]
    public async Task Ручная_проверка_показывает_ошибку()
    {
        var service = new StubUpdateService { OnCheck = _ => Task.FromResult(Result<UpdateCheck>.Fail("нет сети")) };
        var viewModel = Fixture(service).ViewModel;

        await RunCommand(viewModel, viewModel.CheckUpdatesCommand);

        Assert.Equal("нет сети", viewModel.UpdateErrorText);
        Assert.Contains("Не удалось проверить", viewModel.UpdateStatusText);
    }

    [Fact]
    public async Task Ручная_проверка_сообщает_что_версия_свежая()
    {
        var service = new StubUpdateService { OnCheck = _ => Task.FromResult(Result<UpdateCheck>.Ok(Check("0.2-preview.9"))) };
        var viewModel = Fixture(service).ViewModel;

        await RunCommand(viewModel, viewModel.CheckUpdatesCommand);

        Assert.Contains("самая свежая версия", viewModel.UpdateStatusText);
        Assert.False(viewModel.HasUpdateError);
    }

    [Fact]
    public async Task Позже_скрывает_баннер_до_следующей_ручной_проверки()
    {
        var service = new StubUpdateService { OnCheck = _ => Task.FromResult(Result<UpdateCheck>.Ok(Check("0.2-preview.10"))) };
        var viewModel = Fixture(service).ViewModel;
        await viewModel.CheckUpdatesOnStartAsync();

        viewModel.DismissUpdateCommand.Execute(null);

        Assert.False(viewModel.IsUpdateBannerVisible);
        Assert.True(viewModel.IsUpdateAvailable);
    }

    [Fact]
    public async Task Скачивание_и_установка_проходят_через_сервис()
    {
        var service = new StubUpdateService
        {
            OnCheck = _ => Task.FromResult(Result<UpdateCheck>.Ok(Check("0.2-preview.10"))),
            OnDownload = (_, progress, _) =>
            {
                progress?.Report(new UpdateDownloadProgress(5, 10));
                progress?.Report(new UpdateDownloadProgress(10, 10));
                return Task.FromResult(Result<string>.Ok("C:\\updates\\setup.exe"));
            },
        };
        var viewModel = Fixture(service).ViewModel;
        await viewModel.CheckUpdatesOnStartAsync();

        await RunCommand(viewModel, viewModel.UpdateActionCommand);
        Assert.Equal("Установить", viewModel.UpdateActionText);

        await RunCommand(viewModel, viewModel.UpdateActionCommand);
        Assert.True(viewModel.IsUpdateBusy == false);
        Assert.Equal(1, service.DownloadCalls);
        Assert.Equal(1, service.InstallCalls);
        Assert.Contains("Установщик запущен", viewModel.UpdateStatusText);
        Assert.False(viewModel.IsUpdateBannerVisible);
    }

    [Fact]
    public async Task Ошибка_загрузки_показывается_и_даёт_повторить()
    {
        var service = new StubUpdateService
        {
            OnCheck = _ => Task.FromResult(Result<UpdateCheck>.Ok(Check("0.2-preview.10"))),
            OnDownload = (_, _, _) => Task.FromResult(Result<string>.Fail("диск полон")),
        };
        var viewModel = Fixture(service).ViewModel;
        await viewModel.CheckUpdatesOnStartAsync();

        await RunCommand(viewModel, viewModel.UpdateActionCommand);

        Assert.Equal("диск полон", viewModel.UpdateErrorText);
        Assert.True(viewModel.CanUpdateAction);
        Assert.Equal("Скачать", viewModel.UpdateActionText);
    }

    [Fact]
    public async Task Нет_файла_для_платформы_ручная_проверка_сообщает_об_этом()
    {
        var service = new StubUpdateService
        {
            PlatformKey = "linux-x64",
            OnCheck = _ => Task.FromResult(Result<UpdateCheck>.Ok(Check("0.2-preview.10", platform: "win-x64"))),
        };
        var viewModel = Fixture(service).ViewModel;

        await RunCommand(viewModel, viewModel.CheckUpdatesCommand);

        Assert.False(viewModel.IsUpdateBannerVisible);
        Assert.Contains("не опубликовано", viewModel.UpdateErrorText);
    }

    private static async Task RunCommand(MainViewModel viewModel, DelegateCommand command)
    {
        command.Execute(null);
        for (var attempt = 0; attempt < 200 && viewModel.IsUpdateBusy; attempt++)
        {
            await Task.Delay(5);
        }

        await Task.Delay(20);
    }
}
