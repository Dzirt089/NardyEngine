using Nardy.App.Services;
using Nardy.App.Services.Updates;
using Nardy.App.Tests.Support;

namespace Nardy.App.Tests;

/// <summary>Окно «О программе»: ссылка на последний релиз и её передача (спека 33).</summary>
public sealed class AboutViewModelTests
{
    [Fact]
    public void Ссылка_ведёт_на_страницу_последнего_релиза_в_github()
    {
        var viewModel = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble).ViewModel;

        Assert.Equal("https://github.com/Dzirt089/NardyEngine/releases/latest", viewModel.LatestReleaseUrl);
        Assert.Equal(ReleaseLinks.LatestReleasePage, viewModel.LatestReleaseUrl);
    }

    [Fact]
    public async Task Поделиться_ссылкой_передаёт_адрес_релиза_и_показывает_подтверждение()
    {
        var sharer = new StubLinkSharer();
        var viewModel = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble, linkSharer: sharer).ViewModel;

        viewModel.ShareReleaseLinkCommand.Execute(null);
        await Task.Delay(30);

        Assert.Equal(1, sharer.ShareCalls);
        Assert.Equal(viewModel.LatestReleaseUrl, sharer.LastUrl);
        Assert.Contains("передана", viewModel.ReleaseLinkStatusText);
        Assert.True(viewModel.HasReleaseLinkStatus);
    }

    [Fact]
    public async Task Ошибка_передачи_ссылки_показывается_пользователю()
    {
        var sharer = new StubLinkSharer { NextResult = Result.Fail("буфер обмена недоступен") };
        var viewModel = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble, linkSharer: sharer).ViewModel;

        viewModel.ShareReleaseLinkCommand.Execute(null);
        await Task.Delay(30);

        Assert.Contains("буфер обмена недоступен", viewModel.ReleaseLinkStatusText);
        Assert.True(viewModel.HasReleaseLinkStatus);
    }
}
