using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using YMH219.ChatApp.Models;

namespace YMH219.ChatApp.Services;

/// <summary>
/// Accepts multiple TCP clients and broadcasts room messages to every joined client.
/// </summary>
public sealed class ChatServer : IAsyncDisposable
{
    private readonly object _clientsLock = new();
    private readonly List<ClientSession> _clients = [];
    private TcpListener? _listener;
    private CancellationTokenSource? _serverCancellation;
    private Task? _acceptTask;
    private volatile bool _isRunning;

    public bool IsRunning => _isRunning;

    public event Action<ChatPacket>? MessageReceived;
    public event Action<IReadOnlyList<string>>? ClientsChanged;
    public event Action<string>? StatusChanged;

    public void Start(int port)
    {
        if (IsRunning)
        {
            throw new InvalidOperationException("Sunucu zaten çalışıyor.");
        }

        var listener = new TcpListener(IPAddress.Any, port);
        listener.Start(backlog: 32);

        var cancellation = new CancellationTokenSource();
        _listener = listener;
        _serverCancellation = cancellation;
        _isRunning = true;
        _acceptTask = AcceptLoopAsync(listener, cancellation.Token);

        StatusChanged?.Invoke($"Sunucu {port} numaralı portta dinliyor.");
    }

    public async Task StopAsync()
    {
        var listener = _listener;
        var cancellation = _serverCancellation;
        var acceptTask = _acceptTask;

        if (listener is null)
        {
            return;
        }

        _listener = null;
        _serverCancellation = null;
        _acceptTask = null;
        _isRunning = false;

        cancellation?.Cancel();
        listener.Stop();

        ClientSession[] clients;
        lock (_clientsLock)
        {
            clients = [.. _clients];
            _clients.Clear();
        }

        foreach (var client in clients)
        {
            client.Close();
        }

        ClientsChanged?.Invoke(Array.Empty<string>());
        StatusChanged?.Invoke("Sunucu durduruldu.");

        if (acceptTask is not null)
        {
            try
            {
                await acceptTask.WaitAsync(TimeSpan.FromSeconds(2));
            }
            catch (OperationCanceledException)
            {
                // Expected while stopping the listener.
            }
            catch (ObjectDisposedException)
            {
                // The listener was closed during shutdown.
            }
            catch (SocketException)
            {
                // TcpListener.Stop interrupts AcceptTcpClientAsync.
            }
            catch (TimeoutException)
            {
                // The accept loop will exit as soon as the socket cancellation is observed.
            }
        }

        cancellation?.Dispose();
    }

    private async Task AcceptLoopAsync(TcpListener listener, CancellationToken cancellationToken)
    {
        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                var tcpClient = await listener.AcceptTcpClientAsync(cancellationToken);
                tcpClient.NoDelay = true;

                var session = new ClientSession(tcpClient);
                lock (_clientsLock)
                {
                    _clients.Add(session);
                }

                _ = HandleClientAsync(session, cancellationToken);
            }
        }
        catch (OperationCanceledException)
        {
            // Normal shutdown path.
        }
        catch (ObjectDisposedException)
        {
            // The listener was stopped while AcceptTcpClientAsync was waiting.
        }
        catch (SocketException) when (cancellationToken.IsCancellationRequested || !IsRunning)
        {
            // TcpListener.Stop interrupts the pending accept.
        }
        catch (SocketException ex)
        {
            StatusChanged?.Invoke($"Sunucu bağlantı hatası: {ex.Message}");
        }
    }

    private async Task HandleClientAsync(ClientSession session, CancellationToken cancellationToken)
    {
        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                var line = await session.Reader.ReadLineAsync(cancellationToken);
                if (line is null)
                {
                    break;
                }

                ChatPacket? packet;
                try
                {
                    packet = JsonSerializer.Deserialize<ChatPacket>(line);
                }
                catch (JsonException)
                {
                    await SendPacketAsync(session, CreateNotice("Geçersiz ileti biçimi."));
                    continue;
                }

                if (packet is null)
                {
                    continue;
                }

                if (packet.Kind == "join")
                {
                    if (string.IsNullOrWhiteSpace(session.Username))
                    {
                        session.Username = NormalizeUsername(packet.Sender);
                        PublishClientList();
                        await SendPacketAsync(session, CreateNotice($"Hoş geldin, {session.Username}."));
                        await BroadcastAsync(CreateNotice($"{session.Username} sohbete katıldı."));
                    }

                    continue;
                }

                if (packet.Kind != "chat" || string.IsNullOrWhiteSpace(session.Username))
                {
                    continue;
                }

                var messageText = packet.Text.Trim();
                if (messageText.Length == 0)
                {
                    continue;
                }

                if (messageText.Length > 700)
                {
                    messageText = messageText[..700];
                }

                var roomMessage = new ChatPacket
                {
                    Kind = "chat",
                    Sender = session.Username,
                    Text = messageText,
                    Timestamp = DateTimeOffset.Now
                };

                MessageReceived?.Invoke(roomMessage);
                await BroadcastAsync(roomMessage);
            }
        }
        catch (OperationCanceledException)
        {
            // Normal server shutdown path.
        }
        catch (IOException)
        {
            // The client closed the connection.
        }
        catch (SocketException)
        {
            // The client closed the connection.
        }
        catch (ObjectDisposedException)
        {
            // The session was closed during shutdown.
        }
        finally
        {
            var removed = false;
            lock (_clientsLock)
            {
                removed = _clients.Remove(session);
            }

            session.Close();

            if (removed && IsRunning)
            {
                PublishClientList();
                if (!string.IsNullOrWhiteSpace(session.Username))
                {
                    await BroadcastAsync(CreateNotice($"{session.Username} sohbetten ayrıldı."));
                }
            }
        }
    }

    private async Task BroadcastAsync(ChatPacket packet)
    {
        ClientSession[] recipients;
        lock (_clientsLock)
        {
            recipients = [.. _clients.Where(client => !string.IsNullOrWhiteSpace(client.Username))];
        }

        var tasks = recipients.Select(async recipient =>
        {
            try
            {
                await SendPacketAsync(recipient, packet);
            }
            catch (IOException)
            {
                recipient.Close();
            }
            catch (SocketException)
            {
                recipient.Close();
            }
            catch (ObjectDisposedException)
            {
                recipient.Close();
            }
        });

        await Task.WhenAll(tasks);
    }

    private static async Task SendPacketAsync(ClientSession session, ChatPacket packet)
    {
        await session.SendLock.WaitAsync();
        try
        {
            var line = JsonSerializer.Serialize(packet);
            await session.Writer.WriteLineAsync(line);
            await session.Writer.FlushAsync();
        }
        finally
        {
            session.SendLock.Release();
        }
    }

    private void PublishClientList()
    {
        string[] names;
        lock (_clientsLock)
        {
            names = [.. _clients
                .Select(client => client.Username)
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .OrderBy(name => name, StringComparer.CurrentCultureIgnoreCase)];
        }

        ClientsChanged?.Invoke(names);
    }

    private static string NormalizeUsername(string username)
    {
        var normalized = string.Join(' ', username.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries));
        if (normalized.Length == 0)
        {
            return "Misafir";
        }

        return normalized.Length > 20 ? normalized[..20] : normalized;
    }

    private static ChatPacket CreateNotice(string text) => new()
    {
        Kind = "notice",
        Sender = "SİSTEM",
        Text = text,
        Timestamp = DateTimeOffset.Now
    };

    public async ValueTask DisposeAsync()
    {
        await StopAsync();
    }

    private sealed class ClientSession(TcpClient tcpClient)
    {
        public TcpClient TcpClient { get; } = tcpClient;
        public StreamReader Reader { get; } = new(
            tcpClient.GetStream(),
            new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
            detectEncodingFromByteOrderMarks: false,
            leaveOpen: true);
        public StreamWriter Writer { get; } = new(
            tcpClient.GetStream(),
            new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
            leaveOpen: true)
        {
            AutoFlush = true
        };
        public SemaphoreSlim SendLock { get; } = new(1, 1);
        public string Username { get; set; } = string.Empty;

        public void Close()
        {
            try
            {
                TcpClient.Close();
            }
            catch (SocketException)
            {
                // Socket already closed.
            }
        }
    }
}
