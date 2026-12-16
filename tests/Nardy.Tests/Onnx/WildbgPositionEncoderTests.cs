namespace Nardy.Tests;

/// <summary>Проверка кодировщика по спецификации docs/superpowers/specs/06-wildbg-contract.md (§2, §3, §6, §9).</summary>
public sealed class WildbgPositionEncoderTests
{
    private static float[] Contact(Board board, PlayerColor mover) => WildbgPositionEncoder.EncodeContact(board, mover);

    private static float[] Race(Board board, PlayerColor mover) => WildbgPositionEncoder.EncodeRace(board, mover);

    private static Board Empty() => Board.CreateEmpty();

    [Fact]
    public void Вход_контактной_сети_содержит_202_числа()
    {
        Assert.Equal(202, Contact(Fixtures.Start(), Pos.White).Length);
    }

    [Fact]
    public void Вход_гоночной_сети_содержит_186_чисел()
    {
        Assert.Equal(186, Race(Fixtures.Start(), Pos.White).Length);
    }

    [Fact]
    public void Начальная_позиция_ходящего_лежит_в_блоке_пунктов_ходящего_по_спецификации()
    {
        var input = Contact(Fixtures.Start(), Pos.White);
        Assert.Equal(new[] { 0f, 1f, 0f, 0f }, input[98..102]);
        Assert.Equal(new[] { 0f, 0f, 1f, 2f }, input[54..58]);
        Assert.Equal(new[] { 0f, 0f, 1f, 0f }, input[34..38]);
        Assert.Equal(new[] { 0f, 0f, 1f, 2f }, input[26..30]);
    }

    [Fact]
    public void Начальная_позиция_соперника_лежит_в_блоке_соперника_по_спецификации()
    {
        var input = Contact(Fixtures.Start(), Pos.White);
        Assert.Equal(new[] { 0f, 1f, 0f, 0f }, input[106..110]);
        Assert.Equal(new[] { 0f, 0f, 1f, 2f }, input[150..154]);
        Assert.Equal(new[] { 0f, 0f, 1f, 0f }, input[170..174]);
        Assert.Equal(new[] { 0f, 0f, 1f, 2f }, input[178..182]);
    }

    [Fact]
    public void В_начальной_позиции_сумма_значений_равна_шестнадцати()
    {
        Assert.Equal(16f, Contact(Fixtures.Start(), Pos.White).Sum());
    }

    [Fact]
    public void Начальная_позиция_одинакова_для_белых_и_чёрных()
    {
        Assert.Equal(Contact(Fixtures.Start(), Pos.White), Contact(Fixtures.Start(), Pos.Black));
    }

    [Fact]
    public void Одна_шашка_на_первом_пункте_ходящего_кодируется_1000_со_смещения_6()
    {
        var board = Empty().WithPoint(Pos.P(1), Pos.White, 1);
        Assert.Equal(new[] { 1f, 0f, 0f, 0f }, Contact(board, Pos.White)[6..10]);
    }

    [Fact]
    public void Две_шашки_на_втором_пункте_ходящего_кодируются_0100_со_смещения_10()
    {
        var board = Empty().WithPoint(Pos.P(2), Pos.White, 2);
        Assert.Equal(new[] { 0f, 1f, 0f, 0f }, Contact(board, Pos.White)[10..14]);
    }

    [Fact]
    public void Три_шашки_на_третьем_пункте_ходящего_кодируются_0010_со_смещения_14()
    {
        var board = Empty().WithPoint(Pos.P(3), Pos.White, 3);
        Assert.Equal(new[] { 0f, 0f, 1f, 0f }, Contact(board, Pos.White)[14..18]);
    }

    [Fact]
    public void Четыре_шашки_на_четвёртом_пункте_ходящего_кодируются_0011_со_смещения_18()
    {
        var board = Empty().WithPoint(Pos.P(4), Pos.White, 4);
        Assert.Equal(new[] { 0f, 0f, 1f, 1f }, Contact(board, Pos.White)[18..22]);
    }

    [Fact]
    public void Пять_шашек_на_пятом_пункте_ходящего_кодируются_0012_со_смещения_22()
    {
        var board = Empty().WithPoint(Pos.P(5), Pos.White, 5);
        Assert.Equal(new[] { 0f, 0f, 1f, 2f }, Contact(board, Pos.White)[22..26]);
    }

    [Fact]
    public void Лишние_шашки_не_делятся_а_идут_сырым_числом()
    {
        var board = Empty().WithPoint(Pos.P(13), Pos.White, 9);
        Assert.Equal(6f, Contact(board, Pos.White)[6 + (4 * 12) + 3]);
    }

    [Fact]
    public void Выброшенные_шашки_идут_сырыми_числами_в_первые_два_входа()
    {
        var board = Empty().WithHome(Pos.White, 3).WithHome(Pos.Black, 15);
        Assert.Equal(new[] { 3f, 15f }, Contact(board, Pos.White)[0..2]);
    }

    [Fact]
    public void Выброшенные_шашки_соперника_для_ходящего_чёрных_идут_вторым_входом()
    {
        var board = Empty().WithHome(Pos.White, 7).WithHome(Pos.Black, 2);
        Assert.Equal(new[] { 2f, 7f }, Contact(board, Pos.Black)[0..2]);
    }

    [Fact]
    public void Две_шашки_ходящего_на_баре_кодируются_0100_со_смещения_2()
    {
        var board = Empty().WithBar(Pos.White, 2);
        Assert.Equal(new[] { 0f, 1f, 0f, 0f }, Contact(board, Pos.White)[2..6]);
    }

    [Fact]
    public void Шашка_соперника_на_баре_кодируется_1000_со_смещения_102()
    {
        var board = Empty().WithBar(Pos.Black, 1);
        Assert.Equal(new[] { 1f, 0f, 0f, 0f }, Contact(board, Pos.White)[102..106]);
    }

    [Fact]
    public void Бар_соперника_стоит_перед_его_первым_пунктом()
    {
        var board = Empty().WithBar(Pos.Black, 1).WithPoint(Pos.P(1), Pos.Black, 1);
        var input = Contact(board, Pos.White);
        Assert.Equal(new[] { 1f, 0f, 0f, 0f, 1f, 0f, 0f, 0f }, input[102..110]);
    }

    [Fact]
    public void У_чёрных_первый_пункт_ходящего_это_пункт_доски_24()
    {
        var board = Empty().WithPoint(Pos.P(24), Pos.Black, 1);
        Assert.Equal(new[] { 1f, 0f, 0f, 0f }, Contact(board, Pos.Black)[6..10]);
    }

    [Fact]
    public void Шашка_белых_на_пункте_24_для_ходящего_чёрных_лежит_в_первом_пункте_соперника()
    {
        var board = Empty().WithPoint(Pos.P(24), Pos.White, 1);
        Assert.Equal(new[] { 1f, 0f, 0f, 0f }, Contact(board, Pos.Black)[106..110]);
    }

    [Fact]
    public void Двадцать_четвёртый_пункт_соперника_занимает_последние_четыре_входа()
    {
        var board = Empty().WithPoint(Pos.P(24), Pos.Black, 1);
        Assert.Equal(new[] { 1f, 0f, 0f, 0f }, Contact(board, Pos.White)[198..202]);
    }

    [Fact]
    public void Пустая_доска_кодируется_нулями()
    {
        Assert.Equal(0f, Contact(Empty(), Pos.White).Sum());
    }

    [Fact]
    public void Гоночный_вход_начинается_с_выброшенных_шашек()
    {
        var board = Empty().WithHome(Pos.White, 4).WithHome(Pos.Black, 6);
        Assert.Equal(new[] { 4f, 6f }, Race(board, Pos.White)[0..2]);
    }

    [Fact]
    public void Гоночный_первый_пункт_ходящего_идёт_со_смещения_2()
    {
        var board = Empty().WithPoint(Pos.P(1), Pos.White, 1);
        Assert.Equal(new[] { 1f, 0f, 0f, 0f }, Race(board, Pos.White)[2..6]);
    }

    [Fact]
    public void Гоночный_двадцать_третий_пункт_ходящего_последний_в_его_блоке()
    {
        var board = Empty().WithPoint(Pos.P(23), Pos.White, 2);
        Assert.Equal(new[] { 0f, 1f, 0f, 0f }, Race(board, Pos.White)[90..94]);
    }

    [Fact]
    public void Гоночный_второй_пункт_соперника_открывает_его_блок_со_смещения_94()
    {
        var board = Empty().WithPoint(Pos.P(2), Pos.Black, 1);
        Assert.Equal(new[] { 1f, 0f, 0f, 0f }, Race(board, Pos.White)[94..98]);
    }

    [Fact]
    public void Гоночный_двадцать_четвёртый_пункт_соперника_занимает_последние_четыре_входа()
    {
        var board = Empty().WithPoint(Pos.P(24), Pos.Black, 3);
        Assert.Equal(new[] { 0f, 0f, 1f, 0f }, Race(board, Pos.White)[182..186]);
    }

    [Fact]
    public void Гоночный_вход_не_кодирует_пункт_24_ходящего_и_пункт_1_соперника()
    {
        var board = Empty().WithPoint(Pos.P(24), Pos.White, 1).WithPoint(Pos.P(1), Pos.Black, 1);
        Assert.Equal(0f, Race(board, Pos.White).Sum());
    }

    [Fact]
    public void Начальная_позиция_это_контакт()
    {
        Assert.False(WildbgPositionEncoder.IsRace(Fixtures.Start(), Pos.White));
    }

    [Fact]
    public void Шашки_разошлись_это_гонка()
    {
        var board = Empty().WithPoint(Pos.P(1), Pos.White, 1).WithPoint(Pos.P(2), Pos.Black, 1);
        Assert.True(WildbgPositionEncoder.IsRace(board, Pos.White));
    }

    [Fact]
    public void Шашка_ходящего_дальше_шашки_соперника_это_контакт()
    {
        var board = Empty().WithPoint(Pos.P(3), Pos.White, 1).WithPoint(Pos.P(2), Pos.Black, 1);
        Assert.False(WildbgPositionEncoder.IsRace(board, Pos.White));
    }

    [Fact]
    public void Ходящий_на_баре_это_контакт()
    {
        var board = Empty().WithBar(Pos.White, 1).WithPoint(Pos.P(2), Pos.Black, 1);
        Assert.False(WildbgPositionEncoder.IsRace(board, Pos.White));
    }

    [Fact]
    public void Соперник_на_баре_это_контакт()
    {
        var board = Empty().WithPoint(Pos.P(1), Pos.White, 1).WithBar(Pos.Black, 1);
        Assert.False(WildbgPositionEncoder.IsRace(board, Pos.White));
    }

    [Fact]
    public void Фаза_считается_с_точки_зрения_ходящего_чёрных()
    {
        var board = Empty().WithPoint(Pos.P(24), Pos.Black, 1).WithPoint(Pos.P(23), Pos.White, 1);
        Assert.True(WildbgPositionEncoder.IsRace(board, Pos.Black));
    }

    [Fact]
    public void Без_шашек_на_доске_это_гонка()
    {
        Assert.True(WildbgPositionEncoder.IsRace(Empty(), Pos.White));
    }

    [Fact]
    public void Кодирование_без_позиции_запрещено()
    {
        Assert.Throws<ArgumentNullException>(() => WildbgPositionEncoder.EncodeContact(null!, Pos.White));
    }

    [Fact]
    public void Кодирование_гонки_без_игрока_запрещено()
    {
        Assert.Throws<ArgumentNullException>(() => WildbgPositionEncoder.EncodeRace(Empty(), null!));
    }

    [Fact]
    public void Определение_фазы_без_игрока_запрещено()
    {
        Assert.Throws<ArgumentNullException>(() => WildbgPositionEncoder.IsRace(Empty(), null!));
    }
}
