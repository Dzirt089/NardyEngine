using System.Buffers.Binary;

namespace Nardy.App.Tests;

/// <summary>Иконка продукта на всех платформах (спека 26, пункт 2).</summary>
public sealed class IconAssetTests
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

    private static byte[] RepoBytes(string relativePath) => File.ReadAllBytes(Path.Combine(RepoRoot(), relativePath));

    private static (int Width, int Height) PngSize(byte[] data, int offset = 0)
    {
        Assert.True(data.Length - offset >= 24, "PNG слишком короткий");
        Assert.Equal(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }, data[offset..(offset + 8)]);
        var width = BinaryPrimitives.ReadInt32BigEndian(data.AsSpan(offset + 16, 4));
        var height = BinaryPrimitives.ReadInt32BigEndian(data.AsSpan(offset + 20, 4));
        return (width, height);
    }

    [Fact]
    public void ICO_содержит_полный_набор_размеров()
    {
        var data = RepoBytes("src/Nardy.App/Assets/nardy.ico");
        Assert.Equal(0, BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0, 2)));
        Assert.Equal(1, BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(2, 2)));
        var count = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(4, 2));
        var sizes = new List<int>();
        for (var index = 0; index < count; index++)
        {
            var entry = 6 + index * 16;
            var width = data[entry] == 0 ? 256 : data[entry];
            var height = data[entry + 1] == 0 ? 256 : data[entry + 1];
            Assert.Equal(width, height);
            var bytes = BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(entry + 8, 4));
            var offset = BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(entry + 12, 4));
            var size = PngSize(data, offset);
            Assert.Equal((width, height), size);
            Assert.True(offset + bytes <= data.Length);
            sizes.Add(width);
        }

        Assert.Equal(new[] { 16, 32, 48, 64, 128, 256 }, sizes.Order().ToArray());
    }

    [Fact]
    public void ICNS_содержит_крупные_размеры_и_совпадает_по_длине()
    {
        var data = RepoBytes("src/Nardy.App/Assets/nardy.icns");
        Assert.Equal("icns", System.Text.Encoding.ASCII.GetString(data, 0, 4));
        Assert.Equal(data.Length, BinaryPrimitives.ReadInt32BigEndian(data.AsSpan(4, 4)));
        var types = new HashSet<string>();
        var offset = 8;
        while (offset + 8 <= data.Length)
        {
            var type = System.Text.Encoding.ASCII.GetString(data, offset, 4);
            var length = BinaryPrimitives.ReadInt32BigEndian(data.AsSpan(offset + 4, 4));
            Assert.True(length >= 8);
            types.Add(type);
            offset += length;
        }

        Assert.Equal(data.Length, offset);
        Assert.All(new[] { "ic09", "ic10" }, token => Assert.Contains(token, types));
    }

    [Fact]
    public void PNG_иконки_квадратные_и_нужного_размера()
    {
        Assert.Equal((512, 512), PngSize(RepoBytes("src/Nardy.App/Assets/nardy-512.png")));
        Assert.Equal((256, 256), PngSize(RepoBytes("src/Nardy.App/Assets/nardy-256.png")));
        Assert.Equal((512, 512), PngSize(RepoBytes("store/icon-512.png")));
        Assert.Equal((192, 192), PngSize(RepoBytes("store/icon-192.png")));
    }

    [Fact]
    public void Android_имеет_адаптивную_иконку_и_передний_план()
    {
        const string adaptive = "src/Nardy.App.Android/Resources/mipmap-anydpi-v26/ic_launcher.xml";
        const string round = "src/Nardy.App.Android/Resources/mipmap-anydpi-v26/ic_launcher_round.xml";
        Assert.Contains("@color/ic_launcher_background", RepoFile(adaptive));
        Assert.Contains("@mipmap/ic_launcher_foreground", RepoFile(adaptive));
        Assert.Contains("@mipmap/ic_launcher_foreground", RepoFile(round));
        Assert.Contains("ic_launcher_background", RepoFile("src/Nardy.App.Android/Resources/values/colors.xml"));

        var densities = new Dictionary<string, int>
        {
            ["mdpi"] = 48,
            ["hdpi"] = 72,
            ["xhdpi"] = 96,
            ["xxhdpi"] = 144,
            ["xxxhdpi"] = 192,
        };
        foreach (var (density, size) in densities)
        {
            Assert.Equal((size, size), PngSize(RepoBytes($"src/Nardy.App.Android/Resources/mipmap-{density}/ic_launcher.png")));
            Assert.Equal((size, size), PngSize(RepoBytes($"src/Nardy.App.Android/Resources/mipmap-{density}/ic_launcher_round.png")));
            var foreground = PngSize(RepoBytes($"src/Nardy.App.Android/Resources/mipmap-{density}/ic_launcher_foreground.png"));
            Assert.Equal((size * 108 / 48, size * 108 / 48), foreground);
        }
    }

    [Fact]
    public void Иконка_подключена_в_окне_приложений_и_установщике()
    {
        Assert.Contains("Icon=\"avares://Nardy.App/Assets/nardy.ico\"", RepoFile("src/Nardy.App/Views/MainWindow.axaml"));
        Assert.Contains("<ApplicationIcon>..\\Nardy.App\\Assets\\nardy.ico</ApplicationIcon>", RepoFile("src/Nardy.App.Desktop/Nardy.App.Desktop.csproj"));
        Assert.Contains("SetupIconFile=..\\src\\Nardy.App\\Assets\\nardy.ico", RepoFile("installer/nardy.iss"));
        Assert.Contains("Name: \"{group}\\{#MyAppName}\"; Filename: \"{app}\\{#MyAppExeName}\"", RepoFile("installer/nardy.iss"));
        Assert.Contains("Name: \"{autodesktop}\\{#MyAppName}\"; Filename: \"{app}\\{#MyAppExeName}\"; Tasks: desktopicon", RepoFile("installer/nardy.iss"));
    }

    [Fact]
    public void Linux_получает_иконку_и_пункт_меню()
    {
        var desktop = RepoFile("packaging/linux/nardy.desktop");
        Assert.Contains("Icon=nardy", desktop);
        Assert.Contains("Exec=Nardy.App.Desktop", desktop);
        Assert.Contains("<Content Include=\"..\\Nardy.App\\Assets\\nardy-512.png\" Link=\"share\\icons\\hicolor\\512x512\\apps\\nardy.png\"", RepoFile("src/Nardy.App.Desktop/Nardy.App.Desktop.csproj"));
        Assert.Contains("<Content Include=\"..\\..\\packaging\\linux\\nardy.desktop\" Link=\"nardy.desktop\"", RepoFile("src/Nardy.App.Desktop/Nardy.App.Desktop.csproj"));
    }

    [Fact]
    public void Сборка_macOS_собирает_app_с_иконкой()
    {
        var workflow = RepoFile(".github/workflows/release.yml");
        Assert.All(
            new[] { "Nardy Engine.app", "nardy.icns", "CFBundleIconFile", "Info.plist" },
            token => Assert.Contains(token, workflow));
    }
}
