using Nardy.App.Services;
using Nardy.App.Tests.Support;

namespace Nardy.App.Tests;

/// <summary>Продакшен-инженерия (спека 22): версия, измеритель fps, подписи, иконки и материалы магазина.</summary>
public sealed class ProductionTests
{
    private static string RepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "NardyEngine.sln")))
        {
            directory = directory.Parent;
        }

        Assert.NotNull(directory);
        return directory.FullName;
    }

    private static string RepoFile(string relativePath) => File.ReadAllText(Path.Combine(RepoRoot(), relativePath));

    private static bool RepoExists(string relativePath) => File.Exists(Path.Combine(RepoRoot(), relativePath));

    [Fact]
    public void Версия_приложения_берётся_из_сборки()
    {
        Assert.Equal("Версия 0.2.10", AppVersion.Display);
    }

    [Fact]
    public void Модель_отдаёт_версию_для_подробностей()
    {
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble);

        Assert.Equal(AppVersion.Display, fixture.ViewModel.VersionText);
    }

    [Fact]
    public void Подробности_показывают_версию()
    {
        Assert.Contains("{Binding VersionText}", RepoFile("src/Nardy.App/Views/DetailsSheet.axaml"));
    }

    [Fact]
    public void Доска_измеряет_fps_в_отладочной_сборке()
    {
        var code = RepoFile("src/Nardy.App/Controls/BoardView.cs");

        Assert.All(new[] { "#if DEBUG", "FrameMeter" }, token => Assert.Contains(token, code));
    }

    [Fact]
    public void Проект_Android_подписывается_проектным_ключом()
    {
        var project = RepoFile("src/Nardy.App.Android/Nardy.App.Android.csproj");

        Assert.All(new[] { "AndroidKeyStore", "AndroidSigningKeyStore" }, token => Assert.Contains(token, project));
    }

    [Fact]
    public void Релизный_workflow_собирает_подписанный_Android()
    {
        var workflow = RepoFile(".github/workflows/release.yml");

        Assert.All(new[] { "Nardy.App.Android", "AndroidSigningKeyStore", "ANDROID_KEYSTORE_BASE64" }, token => Assert.Contains(token, workflow));
    }

    [Fact]
    public void Документ_подписи_описывает_секреты()
    {
        Assert.Contains("ANDROID_KEYSTORE_BASE64", RepoFile("docs/release-signing.md"));
    }

    [Fact]
    public void Релизный_workflow_собирает_установщик_Windows()
    {
        var workflow = RepoFile(".github/workflows/release.yml");

        Assert.All(
            new[] { "installer/nardy.iss", "ISCC.exe", "dist/*.exe", "NardyEngine-Setup" },
            token => Assert.Contains(token, workflow));
    }

    [Fact]
    public void Установщик_описывает_приложение_и_модели()
    {
        var script = RepoFile("installer/nardy.iss");

        Assert.All(
            new[]
            {
                "[Setup]", "[Files]", "MyAppExeName \"Nardy.App.Desktop.exe\"", "SourceDir", "ModelsDir",
                "OutputBaseFilename=NardyEngine-Setup{#MySuffix}", "SetupIconFile=..\\src\\Nardy.App\\Assets\\nardy.ico",
                "Compression=lzma2/max", "PrivilegesRequired=lowest", "AppId={{", "{#ModelsDir}\\*.onnx", "{app}\\models",
            },
            token => Assert.Contains(token, script));
    }

    [Fact]
    public void Манифест_объявляет_иконку()
    {
        var manifest = RepoFile("src/Nardy.App.Android/AndroidManifest.xml");

        Assert.All(
            new[] { "android:icon=\"@mipmap/ic_launcher\"", "android:roundIcon=\"@mipmap/ic_launcher_round\"" },
            token => Assert.Contains(token, manifest));
    }

    [Fact]
    public void Файлы_иконок_на_месте()
    {
        var icons = new[]
        {
            "src/Nardy.App.Android/Resources/mipmap-mdpi/ic_launcher.png",
            "src/Nardy.App.Android/Resources/mipmap-xxxhdpi/ic_launcher.png",
            "src/Nardy.App.Android/Resources/mipmap-xxxhdpi/ic_launcher_round.png",
            "store/icon-512.png",
            "store/icon-192.png",
            "src/Nardy.App/Assets/nardy.ico",
        };

        Assert.All(icons, icon => Assert.True(RepoExists(icon), icon));
    }

    [Fact]
    public void Материалы_магазина_содержат_описание()
    {
        var listing = RepoFile("store/listing.md");

        Assert.All(new[] { "Краткое описание", "Полное описание", "Нарды" }, token => Assert.Contains(token, listing));
    }

    [Fact]
    public void Короткое_описание_не_длиннее_80_знаков()
    {
        var listing = RepoFile("store/listing.md");
        var line = listing.Split('\n').Select(row => row.Trim()).First(row => row.StartsWith("Краткое описание:", StringComparison.Ordinal));
        var text = line["Краткое описание:".Length..].Trim();

        Assert.True(text.Length is > 0 and <= 80, $"«{text}» — {text.Length} знаков");
    }

    [Fact]
    public void Релизный_workflow_публикует_манифест_обновлений()
    {
        var workflow = RepoFile(".github/workflows/release.yml");

        Assert.All(
            new[]
            {
                "tools/make-update-manifest.py", "dist/update.json.asc",
                "gh release upload latest", "--clobber",
            },
            token => Assert.Contains(token, workflow));
        Assert.DoesNotContain("needs.version.outputs.prerelease", workflow);
    }

    [Fact]
    public void Релизный_workflow_выпускает_следующий_стабильный_релиз_из_main()
    {
        var workflow = RepoFile(".github/workflows/release.yml");

        Assert.All(
            new[]
            {
                "git ls-remote --tags --refs origin", "sort -V", "$((patch + 1))",
                "--generate-notes --latest", "branches: [main]",
            },
            token => Assert.Contains(token, workflow));
        Assert.DoesNotContain("0.2-preview.", workflow);
        Assert.DoesNotContain("tags: ['v*']", workflow);
    }

    [Fact]
    public void Релизный_workflow_сначала_прогоняет_тесты()
    {
        var workflow = RepoFile(".github/workflows/release.yml");

        Assert.All(
            new[]
            {
                "verify:", "bash ./check.sh --restore", "NARDY_STRENGTH: '1'",
                "needs: [version, verify]", "Стабильная версия должна быть формата X.Y.Z",
            },
            token => Assert.Contains(token, workflow));
    }

    [Fact]
    public void Релизный_workflow_не_подписывает_Android_отладочным_ключом()
    {
        var workflow = RepoFile(".github/workflows/release.yml");

        Assert.All(
            new[]
            {
                "ANDROID_KEYSTORE_BASE64", "EXPECTED_CERT_SHA256", "apksigner",
                "aapt2", "versionName APK не равен", "assets/Models/long.onnx", "lib/arm64-v8a/libonnxruntime.so",
            },
            token => Assert.Contains(token, workflow));
        Assert.DoesNotContain("APK подписан отладочным ключом", workflow);
    }

    [Fact]
    public void Релизный_workflow_проверяет_штамп_времени_Windows()
    {
        var workflow = RepoFile(".github/workflows/release.yml");

        Assert.Contains("TimeStamperCertificate", workflow);
        Assert.Contains("UnknownError", workflow);
    }

    [Fact]
    public void Установщик_обновлений_знает_только_публикуемые_платформы()
    {
        var code = RepoFile("src/Nardy.App.Desktop/Updates/DesktopUpdateInstaller.cs");

        Assert.DoesNotContain("win-arm64", code);
        Assert.DoesNotContain("linux-arm64", code);
        Assert.Contains("\"win-x64\"", code);
        Assert.Contains("\"linux-x64\"", code);
    }

    [Fact]
    public void Закрытые_ключи_игнорируются_git()
    {
        var ignore = RepoFile(".gitignore");

        Assert.All(new[] { "*.pfx", "*.p12", "*.jks", "*.keystore" }, token => Assert.Contains(token, ignore));
    }

    [Fact]
    public void Android_имеет_разрешения_для_WiFi_и_установки_обновлений()
    {
        var manifest = RepoFile("src/Nardy.App.Android/AndroidManifest.xml");

        Assert.All(
            new[]
            {
                "android.permission.INTERNET", "android.permission.ACCESS_NETWORK_STATE",
                "android.permission.ACCESS_WIFI_STATE", "android.permission.CHANGE_WIFI_MULTICAST_STATE",
                "android.permission.REQUEST_INSTALL_PACKAGES", "ru.nardyengine.app.fileprovider",
                "@xml/file_paths", "android.hardware.wifi\" android:required=\"false\"",
            },
            token => Assert.Contains(token, manifest));
    }

    [Fact]
    public void Релизный_workflow_подписывает_все_платформы()
    {
        var workflow = RepoFile(".github/workflows/release.yml");

        Assert.All(
            new[]
            {
                "signtool sign /fd SHA256", "WINDOWS_CERT_PFX_BASE64", "WINDOWS_CERT_PASSWORD",
                "codesign --force --deep --sign -", "codesign --verify --deep --strict",
                "GPG_PRIVATE_KEY", "GPG_PASSPHRASE", "sha256sum NardyEngine-", "SHA256SUMS.txt.asc",
                "packaging/nardy-release-key.asc",
            },
            token => Assert.Contains(token, workflow));
        Assert.True(RepoExists("packaging/nardy-release-key.asc"));
        Assert.True(RepoExists("packaging/windows/nardy-codesign.cer"));
    }

    [Fact]
    public void Версия_в_Android_совпадает_с_версией_продукта()
    {
        var project = RepoFile("src/Nardy.App.Android/Nardy.App.Android.csproj");
        var manifest = RepoFile("src/Nardy.App.Android/AndroidManifest.xml");
        var workflow = RepoFile(".github/workflows/release.yml");
        var props = RepoFile("Directory.Build.props");

        Assert.All(
            new[]
            {
                "<VersionPrefix>0.2.10</VersionPrefix>", ">0.2.10</ApplicationDisplayVersion>", ">2</ApplicationVersion>",
            },
            token => Assert.Contains(token, props + project));
        // В манифесте версии не заданы: их подставляет сборка из ApplicationVersion/ApplicationDisplayVersion,
        // а CI переопределяет их параметрами -p: (иначе жёсткие атрибуты манифеста перекрывали бы параметры).
        Assert.DoesNotContain("android:versionName=", manifest);
        Assert.DoesNotContain("android:versionCode=", manifest);
        Assert.All(
            new[] { "-p:ApplicationDisplayVersion=", "-p:ApplicationVersion=" },
            token => Assert.Contains(token, workflow));
    }
}
