using System.Buffers.Binary;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Nardy.App.Services.Network;

/// <summary>Кадрирование TCP-сообщений: 4 байта длины big-endian + UTF-8 JSON, не больше 64 КБ.</summary>
public static class NetworkFrameCodec
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    /// <summary>Записывает сообщение в поток.</summary>
    /// <param name="stream">Поток.</param>
    /// <param name="message">Сообщение.</param>
    /// <param name="cancellationToken">Отмена.</param>
    /// <returns>Успех или отказ.</returns>
    public static async Task<Result> WriteAsync(Stream stream, NetworkMessage message, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentNullException.ThrowIfNull(message);
        try
        {
            var payload = JsonSerializer.SerializeToUtf8Bytes(message, Options);
            if (payload.Length > NetworkOptions.MaxFrameBytes)
            {
                return Result.Fail("Сетевое сообщение слишком большое.");
            }

            var header = new byte[4];
            BinaryPrimitives.WriteInt32BigEndian(header, payload.Length);
            await stream.WriteAsync(header, cancellationToken).ConfigureAwait(false);
            await stream.WriteAsync(payload, cancellationToken).ConfigureAwait(false);
            await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
            return Result.Ok();
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return Result.Fail("Отправка сетевого сообщения отменена.");
        }
        catch (IOException ex)
        {
            return Result.Fail("Не удалось отправить сетевое сообщение: " + ex.Message);
        }
        catch (ObjectDisposedException)
        {
            return Result.Fail("Соединение уже закрыто.");
        }
    }

    /// <summary>Читает одно сообщение; <see langword="null"/> при чистом закрытии соединения до начала кадра.</summary>
    /// <param name="stream">Поток.</param>
    /// <param name="cancellationToken">Отмена.</param>
    /// <returns>Сообщение, <see langword="null"/> при конце потока или отказ.</returns>
    public static async Task<Result<NetworkMessage?>> ReadAsync(Stream stream, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(stream);
        try
        {
            var header = new byte[4];
            var headerRead = await ReadExactAsync(stream, header, cancellationToken).ConfigureAwait(false);
            if (headerRead == 0)
            {
                return Result<NetworkMessage?>.Ok(null);
            }

            if (headerRead != header.Length)
            {
                return Result<NetworkMessage?>.Fail("Соединение закрыто посреди заголовка сообщения.");
            }

            var length = BinaryPrimitives.ReadInt32BigEndian(header);
            if (length <= 0 || length > NetworkOptions.MaxFrameBytes)
            {
                return Result<NetworkMessage?>.Fail("Некорректная длина сетевого сообщения.");
            }

            var payload = new byte[length];
            if (await ReadExactAsync(stream, payload, cancellationToken).ConfigureAwait(false) != payload.Length)
            {
                return Result<NetworkMessage?>.Fail("Соединение закрыто посреди сообщения.");
            }

            var message = JsonSerializer.Deserialize<NetworkMessage>(payload, Options);
            return message is null
                ? Result<NetworkMessage?>.Fail("Пустое сетевое сообщение.")
                : Result<NetworkMessage?>.Ok(message);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return Result<NetworkMessage?>.Fail("Чтение сетевого сообщения отменено.");
        }
        catch (JsonException)
        {
            return Result<NetworkMessage?>.Fail("Сетевое сообщение повреждено.");
        }
        catch (IOException ex)
        {
            return Result<NetworkMessage?>.Fail("Соединение потеряно: " + ex.Message);
        }
        catch (ObjectDisposedException)
        {
            return Result<NetworkMessage?>.Fail("Соединение уже закрыто.");
        }
    }

    /// <summary>Кодирует сообщение в байты кадра (для тестов и UDP-совместимых проверок).</summary>
    /// <param name="message">Сообщение.</param>
    /// <returns>Байты кадра или пустой массив при ошибке.</returns>
    public static byte[] Encode(NetworkMessage message)
    {
        ArgumentNullException.ThrowIfNull(message);
        var payload = JsonSerializer.SerializeToUtf8Bytes(message, Options);
        if (payload.Length > NetworkOptions.MaxFrameBytes)
        {
            return Array.Empty<byte>();
        }

        var frame = new byte[4 + payload.Length];
        BinaryPrimitives.WriteInt32BigEndian(frame, payload.Length);
        payload.CopyTo(frame, 4);
        return frame;
    }

    private static async Task<int> ReadExactAsync(Stream stream, byte[] buffer, CancellationToken cancellationToken)
    {
        var total = 0;
        while (total < buffer.Length)
        {
            var read = await stream.ReadAsync(buffer.AsMemory(total), cancellationToken).ConfigureAwait(false);
            if (read == 0)
            {
                break;
            }

            total += read;
        }

        return total;
    }
}
