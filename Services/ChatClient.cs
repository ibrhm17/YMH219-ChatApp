using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using YMH219.ChatApp.Models;

namespace YMH219.ChatApp.Services;

/// <summary>
/// Connects to a chat server, sends join/chat packets, and receives room updates.
/// </summary>
public sealed class ChatClient : IAsyncDisposable
{
    private readonly SemaphoreSlim _sendLock = new(1, 1);
    private TcpClient? _tcpClient;
    private StreamReader? _reader;
    private StreamWriter? _writer;
    private CancellationTokenSource? _readCancellation;
    private volatile bool _isConnected;

    public bool IsConnected => _isConnected;

    public event Action<ChatPacket>? MessageReceived;
    public event Action<string>? StatusChanged;

    public async Task ConnectAsync(string host, int port, string username)
    {
        if (IsConnected)
        {
            throw new InvalidOperationException("İstemci zaten bağlı.");
        }

        var tcpClient = new TcpClient { NoDelay = true };
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(8));

        try
        {
            await tcpClient.ConnectAsync(host, port, timeout.Token);
            var stream = tcpClient.GetStream();
            var encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
            var reader = new StreamReader(stream, encoding, detectEncodingFromByteOrderMarks: false, leaveOpen: true);
            var writer = new StreamWriter(stream, encoding, leaveOpen: true) { AutoFlush = true };
            var readCancellation = new CancellationTokenSource();

            _tcpClient = tcpClient;
            _reader = reader;
            _writer = writer;
            _readCancellation = readCancellation;
            _isConnected = true;

            StatusChanged?.Invoke($"Bağlandı: {host}:{port}");

            await SendPacketAsync(new ChatPacket
            {
                Kind = "join",
                Sender = username,
                Timestamp = DateTimeOffset.Now
            });

            _ = ReadLoopAsync(tcpClient, reader, readCancellation.Token);
        }
        catch
        {
            if (ReferenceEquals(_tcpClient, tcpClient))
            {
                await DisconnectAsync("Bağlantı kurulamadı.");
            }
            else
            {
                tcpClient.Dispose();
            }

            throw;
        }
    }

    public Task SendMessageAsync(string text)
    {
        return SendPacketAsync(new ChatPacket
        {
            Kind = "chat",
            Text = text,
            Timestamp = DateTimeOffset.Now
        });
    }

    public async Task DisconnectAsync(string reason = "Bağlantı kesildi.")
    {
        var wasConnected = _isConnected;
        _isConnected = false;

        var tcpClient = _tcpClient;
        var reader = _reader;
        var writer = _writer;
        _tcpClient = null;
        _reader = null;
        _writer = null;

        var cancellation = _readCancellation;
        _readCancellation = null;
        cancellation?.Cancel();

        try
        {
            tcpClient?.Close();
        }
        catch (SocketException)
        {
            // The peer may already have closed the socket.
        }

        reader?.Dispose();
        writer?.Dispose();

        cancellation?.Dispose();

        if (wasConnected)
        {
            StatusChanged?.Invoke(reason);
        }

        await Task.CompletedTask;
    }

    private async Task SendPacketAsync(ChatPacket packet)
    {
        await _sendLock.WaitAsync();
        try
        {
            var writer = _writer;
            if (!_isConnected || writer is null)
            {
                throw new InvalidOperationException("Sunucuya bağlı değil.");
            }

            var line = JsonSerializer.Serialize(packet);
            await writer.WriteLineAsync(line);
            await writer.FlushAsync();
        }
        finally
        {
            _sendLock.Release();
        }
    }

    private async Task ReadLoopAsync(TcpClient tcpClient, StreamReader reader, CancellationToken cancellationToken)
    {
        string? closeReason = null;

        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                var line = await reader.ReadLineAsync(cancellationToken);
                if (line is null)
                {
                    closeReason = "Sunucu bağlantıyı kapattı.";
                    break;
                }

                try
                {
                    var packet = JsonSerializer.Deserialize<ChatPacket>(line);
                    if (packet is not null && (packet.Kind == "chat" || packet.Kind == "notice"))
                    {
                        MessageReceived?.Invoke(packet);
                    }
                }
                catch (JsonException)
                {
                    StatusChanged?.Invoke("Sunucudan okunamayan bir ileti alındı.");
                }
            }
        }
        catch (OperationCanceledException)
        {
            // A local disconnect cancelled the receive loop.
        }
        catch (IOException)
        {
            closeReason = "Sunucu bağlantısı koptu.";
        }
        catch (SocketException)
        {
            closeReason = "Sunucu bağlantısı koptu.";
        }
        catch (ObjectDisposedException)
        {
            // The socket was closed as part of a disconnect.
        }
        finally
        {
            if (ReferenceEquals(_tcpClient, tcpClient))
            {
                _isConnected = false;
                _tcpClient = null;
                _reader = null;
                _writer = null;

                var cancellation = _readCancellation;
                _readCancellation = null;
                cancellation?.Dispose();

                tcpClient.Dispose();
                StatusChanged?.Invoke(closeReason ?? "Bağlantı kapandı.");
            }
        }
    }

    public async ValueTask DisposeAsync()
    {
        await DisconnectAsync("Uygulama kapatıldı.");
        _sendLock.Dispose();
    }
}
