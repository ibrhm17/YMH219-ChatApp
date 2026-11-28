using System.Net.Sockets;
using YMH219.ChatApp.Models;
using YMH219.ChatApp.Services;

namespace YMH219.ChatApp.UI;

public class MainForm : Form
{
    private readonly ChatServer _server = new();
    private readonly ChatClient _client = new();

    private readonly TextBox _serverPortInput = CreateInput("5050");
    private readonly TextBox _usernameInput = CreateInput("İbrahim");
    private readonly TextBox _hostInput = CreateInput("127.0.0.1");
    private readonly TextBox _clientPortInput = CreateInput("5050");
    private readonly TextBox _messageInput = CreateInput(string.Empty);

    private readonly Label _serverStatusPill = new();
    private readonly Label _clientStatusPill = new();
    private readonly Label _overallStatusPill = new();
    private readonly Label _clientCountLabel = new();
    private readonly Label _messageCountLabel = new();
    private readonly ListBox _clientsList = new();
    private readonly FlowLayoutPanel _messagesPanel = new();
    private readonly Button _startServerButton = new();
    private readonly Button _stopServerButton = new();
    private readonly Button _connectButton = new();
    private readonly Button _disconnectButton = new();
    private readonly Button _sendButton = new();

    private bool _allowClose;
    private string _connectedUsername = "İbrahim";
    private int _messageCount;

    public MainForm()
    {
        Text = "YMH219 | Sohbet Hattı";
        StartPosition = FormStartPosition.CenterScreen;
        Size = new Size(1280, 850);
        MinimumSize = new Size(1120, 760);
        BackColor = ChatPalette.Background;
        ForeColor = ChatPalette.Text;
        Font = new Font("Segoe UI", 9F);
        KeyPreview = true;

        BuildInterface();
        WireEvents();
        UpdateServerUi();
        UpdateClientUi();
        UpdateClientList(Array.Empty<string>());
        AppendNotice("Sohbet alanı hazır. Bir port seçip sunucuyu başlatın veya çalışan bir sunucuya bağlanın.");
    }

    private void BuildInterface()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Padding = new Padding(24, 22, 24, 24),
            BackColor = ChatPalette.Background
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 82));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        Controls.Add(root);

        root.Controls.Add(BuildHeader(), 0, 0);

        var workspace = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            BackColor = ChatPalette.Background,
            Margin = Padding.Empty
        };
        workspace.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 310));
        workspace.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 18));
        workspace.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.Controls.Add(workspace, 0, 1);

        workspace.Controls.Add(BuildSidebar(), 0, 0);
        workspace.Controls.Add(new Panel { Dock = DockStyle.Fill, BackColor = ChatPalette.Background }, 1, 0);
        workspace.Controls.Add(BuildChatPanel(), 2, 0);
    }

    private Control BuildHeader()
    {
        var header = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = ChatPalette.Background,
            Margin = new Padding(0, 0, 0, 14)
        };

        var logo = new Panel
        {
            Location = new Point(0, 8),
            Size = new Size(50, 50),
            BackColor = ChatPalette.AccentDeep
        };
        var logoText = new Label
        {
            Dock = DockStyle.Fill,
            Text = "S",
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Segoe UI Semibold", 19F, FontStyle.Bold),
            ForeColor = Color.White
        };
        logo.Controls.Add(logoText);
        header.Controls.Add(logo);

        var title = new Label
        {
            Location = new Point(64, 8),
            AutoSize = true,
            Text = "SOHBET HATTI",
            Font = new Font("Segoe UI Semibold", 15F, FontStyle.Bold),
            ForeColor = ChatPalette.Text
        };
        var subtitle = new Label
        {
            Location = new Point(66, 38),
            AutoSize = true,
            Text = "TCP/IP  ·  WINDOWS FORMS  ·  .NET 10",
            Font = new Font("Segoe UI", 8.2F),
            ForeColor = ChatPalette.Muted
        };
        header.Controls.Add(title);
        header.Controls.Add(subtitle);

        _overallStatusPill.Size = new Size(214, 36);
        _overallStatusPill.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _overallStatusPill.Location = new Point(header.ClientSize.Width - 214, 16);
        _overallStatusPill.TextAlign = ContentAlignment.MiddleCenter;
        _overallStatusPill.Font = new Font("Segoe UI Semibold", 8F, FontStyle.Bold);
        _overallStatusPill.Text = "●  HAZIR";
        _overallStatusPill.BackColor = ChatPalette.SurfaceRaised;
        _overallStatusPill.ForeColor = ChatPalette.Muted;
        header.Controls.Add(_overallStatusPill);
        header.Resize += (_, _) => _overallStatusPill.Left = header.ClientSize.Width - _overallStatusPill.Width;

        return header;
    }

    private Control BuildSidebar()
    {
        var sidebar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = false,
            BackColor = ChatPalette.Background,
            Margin = Padding.Empty,
            Padding = new Padding(0, 0, 4, 0)
        };

        sidebar.Controls.Add(BuildServerCard());
        sidebar.Controls.Add(BuildClientCard());
        sidebar.Controls.Add(BuildGuideCard());
        return sidebar;
    }

    private Control BuildServerCard()
    {
        var card = CreateCard(252);
        AddSectionHeading(card, "SUNUCU", "Odayı yerel ağda yayınlayın.");
        ConfigurePill(_serverStatusPill, "KAPALI", active: false);
        _serverStatusPill.Location = new Point(205, 17);
        card.Controls.Add(_serverStatusPill);

        AddField(card, "PORT", _serverPortInput, 58);

        _startServerButton.Text = "Sunucuyu Başlat";
        _startServerButton.Location = new Point(16, 108);
        _startServerButton.Size = new Size(123, 37);
        StyleButton(_startServerButton, primary: true);
        card.Controls.Add(_startServerButton);

        _stopServerButton.Text = "Durdur";
        _stopServerButton.Location = new Point(145, 108);
        _stopServerButton.Size = new Size(123, 37);
        StyleButton(_stopServerButton, primary: false);
        card.Controls.Add(_stopServerButton);

        var clientsTitle = MakeLabel("BAĞLI KULLANICILAR", 16, 158, 170, 18, 7.7F, ChatPalette.Muted, bold: true);
        _clientCountLabel.SetBounds(195, 158, 73, 18);
        _clientCountLabel.TextAlign = ContentAlignment.MiddleRight;
        _clientCountLabel.Font = new Font("Segoe UI Semibold", 7.7F, FontStyle.Bold);
        _clientCountLabel.ForeColor = ChatPalette.Accent;
        card.Controls.Add(clientsTitle);
        card.Controls.Add(_clientCountLabel);

        _clientsList.SetBounds(16, 181, 252, 66);
        _clientsList.BackColor = ChatPalette.Input;
        _clientsList.ForeColor = ChatPalette.Text;
        _clientsList.BorderStyle = BorderStyle.None;
        _clientsList.Font = new Font("Segoe UI", 8.3F);
        _clientsList.ItemHeight = 21;
        _clientsList.DrawMode = DrawMode.OwnerDrawFixed;
        _clientsList.DrawItem += DrawClientItem;
        card.Controls.Add(_clientsList);

        return card;
    }

    private Control BuildClientCard()
    {
        var card = CreateCard(278);
        AddSectionHeading(card, "İSTEMCİ", "Bir sunucuya kullanıcı adıyla bağlanın.");
        ConfigurePill(_clientStatusPill, "BAĞLI DEĞİL", active: false);
        _clientStatusPill.Location = new Point(176, 17);
        _clientStatusPill.Size = new Size(92, 23);
        _clientStatusPill.Font = new Font("Segoe UI Semibold", 7F, FontStyle.Bold);
        card.Controls.Add(_clientStatusPill);

        AddField(card, "KULLANICI ADI", _usernameInput, 57);
        AddField(card, "SUNUCU ADRESİ", _hostInput, 111);
        AddField(card, "PORT", _clientPortInput, 165);

        _connectButton.Text = "Bağlan";
        _connectButton.Location = new Point(16, 219);
        _connectButton.Size = new Size(123, 37);
        StyleButton(_connectButton, primary: true);
        card.Controls.Add(_connectButton);

        _disconnectButton.Text = "Bağlantıyı Kes";
        _disconnectButton.Location = new Point(145, 219);
        _disconnectButton.Size = new Size(123, 37);
        StyleButton(_disconnectButton, primary: false);
        card.Controls.Add(_disconnectButton);

        var hint = MakeLabel("Aynı bilgisayarda: 127.0.0.1", 16, 258, 254, 16, 7.7F, ChatPalette.Muted);
        card.Controls.Add(hint);

        return card;
    }

    private Control BuildGuideCard()
    {
        var card = CreateCard(100);
        AddSectionHeading(card, "HIZLI BAŞLANGIÇ", "1. Sunucuyu başlatın.\n2. İstemciyle bağlanıp mesaj gönderin.");
        var tip = MakeLabel("LAN için istemcide sunucunun yerel IP adresini kullanın.",
            16, 72, 252, 24, 7.3F, ChatPalette.Muted);
        card.Controls.Add(tip);
        return card;
    }

    private Control BuildChatPanel()
    {
        var shell = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = ChatPalette.Surface,
            Padding = new Padding(1),
            BorderStyle = BorderStyle.FixedSingle
        };

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = ChatPalette.Surface,
            Margin = Padding.Empty
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 78));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 88));
        shell.Controls.Add(layout);

        var chatHeader = new Panel { Dock = DockStyle.Fill, BackColor = ChatPalette.Surface, Padding = new Padding(22, 18, 22, 12) };
        chatHeader.Controls.Add(MakeLabel("GENEL SOHBET", 22, 14, 270, 22, 12F, ChatPalette.Text, bold: true));
        chatHeader.Controls.Add(MakeLabel("İletiler zaman damgasıyla görüntülenir.", 23, 39, 360, 18, 8F, ChatPalette.Muted));

        _messageCountLabel.SetBounds(0, 25, 120, 21);
        _messageCountLabel.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _messageCountLabel.TextAlign = ContentAlignment.MiddleRight;
        _messageCountLabel.Font = new Font("Segoe UI Semibold", 7.8F, FontStyle.Bold);
        _messageCountLabel.ForeColor = ChatPalette.Accent;
        _messageCountLabel.Text = "0 İLETİ";
        chatHeader.Controls.Add(_messageCountLabel);
        chatHeader.Resize += (_, _) => _messageCountLabel.Left = chatHeader.ClientSize.Width - 142;
        layout.Controls.Add(chatHeader, 0, 0);

        _messagesPanel.Dock = DockStyle.Fill;
        _messagesPanel.FlowDirection = FlowDirection.TopDown;
        _messagesPanel.WrapContents = false;
        _messagesPanel.AutoScroll = true;
        _messagesPanel.Padding = new Padding(18, 18, 18, 12);
        _messagesPanel.BackColor = ChatPalette.Background;
        _messagesPanel.SizeChanged += (_, _) => ResizeMessageRows();
        layout.Controls.Add(_messagesPanel, 0, 1);

        var composer = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = ChatPalette.Surface,
            Padding = new Padding(18, 18, 18, 16)
        };

        _messageInput.PlaceholderText = "Mesajınızı buraya yazın...";
        _messageInput.MaxLength = 700;
        _messageInput.Location = new Point(18, 18);
        _messageInput.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        _messageInput.Size = new Size(640, 42);
        _messageInput.Font = new Font("Segoe UI", 9.5F);

        _sendButton.Text = "Gönder  ›";
        _sendButton.Size = new Size(130, 42);
        _sendButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        StyleButton(_sendButton, primary: true);

        composer.Controls.Add(_messageInput);
        composer.Controls.Add(_sendButton);
        composer.Resize += (_, _) =>
        {
            _sendButton.Location = new Point(composer.ClientSize.Width - _sendButton.Width - 18, 18);
            _messageInput.Width = Math.Max(100, composer.ClientSize.Width - _sendButton.Width - 52);
        };
        layout.Controls.Add(composer, 0, 2);

        return shell;
    }

    private static Panel CreateCard(int height) => new()
    {
        Size = new Size(286, height),
        BackColor = ChatPalette.Surface,
        Margin = new Padding(0, 0, 0, 12),
        Padding = new Padding(0),
        BorderStyle = BorderStyle.FixedSingle
    };

    private static void AddSectionHeading(Control card, string title, string subtitle)
    {
        card.Controls.Add(MakeLabel(title, 16, 14, 180, 18, 9.1F, ChatPalette.Text, bold: true));
        card.Controls.Add(MakeLabel(subtitle, 16, 36, 250, subtitle.Contains('\n') ? 34 : 16, 7.7F, ChatPalette.Muted));
    }

    private static void AddField(Control parent, string caption, TextBox input, int top)
    {
        parent.Controls.Add(MakeLabel(caption, 16, top, 245, 15, 7.3F, ChatPalette.Muted, bold: true));
        input.SetBounds(16, top + 18, 252, 31);
        input.Font = new Font("Segoe UI", 9F);
        parent.Controls.Add(input);
    }

    private static Label MakeLabel(string text, int x, int y, int width, int height, float size, Color color, bool bold = false) => new()
    {
        Location = new Point(x, y),
        Size = new Size(width, height),
        Text = text,
        Font = bold ? new Font("Segoe UI Semibold", size, FontStyle.Bold) : new Font("Segoe UI", size),
        ForeColor = color,
        BackColor = Color.Transparent,
        AutoEllipsis = true
    };

    private static TextBox CreateInput(string initialText) => new()
    {
        Text = initialText,
        BorderStyle = BorderStyle.FixedSingle,
        BackColor = ChatPalette.Input,
        ForeColor = ChatPalette.Text,
        Font = new Font("Segoe UI", 9F),
        Margin = Padding.Empty
    };

    private static void StyleButton(Button button, bool primary)
    {
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = primary ? 0 : 1;
        button.FlatAppearance.BorderColor = ChatPalette.Border;
        button.FlatAppearance.MouseOverBackColor = primary ? Color.FromArgb(61, 153, 173) : ChatPalette.SurfaceRaised;
        button.FlatAppearance.MouseDownBackColor = primary ? ChatPalette.AccentDeep : ChatPalette.Input;
        button.BackColor = primary ? ChatPalette.AccentDeep : ChatPalette.SurfaceRaised;
        button.ForeColor = primary ? Color.White : ChatPalette.Text;
        button.Font = new Font("Segoe UI Semibold", 8.3F, FontStyle.Bold);
        button.Cursor = Cursors.Hand;
        button.UseVisualStyleBackColor = false;
    }

    private static void ConfigurePill(Label pill, string text, bool active)
    {
        pill.Size = new Size(63, 23);
        pill.Text = text;
        pill.TextAlign = ContentAlignment.MiddleCenter;
        pill.BackColor = active ? Color.FromArgb(24, 73, 65) : ChatPalette.SurfaceRaised;
        pill.ForeColor = active ? Color.FromArgb(127, 229, 190) : ChatPalette.Muted;
        pill.Font = new Font("Segoe UI Semibold", 7.2F, FontStyle.Bold);
    }

    private void WireEvents()
    {
        _startServerButton.Click += (_, _) => StartServer();
        _stopServerButton.Click += async (_, _) => await StopServerAsync();
        _connectButton.Click += async (_, _) => await ConnectClientAsync();
        _disconnectButton.Click += async (_, _) => await _client.DisconnectAsync();
        _sendButton.Click += async (_, _) => await SendMessageAsync();
        _messageInput.KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Enter && !e.Shift)
            {
                e.SuppressKeyPress = true;
                await SendMessageAsync();
            }
        };

        _server.StatusChanged += message => SafeUi(() =>
        {
            UpdateServerUi();
            UpdateOverallStatus();
        });
        _server.ClientsChanged += clients => SafeUi(() => UpdateClientList(clients));
        _server.MessageReceived += packet => SafeUi(() =>
        {
            if (!_client.IsConnected)
            {
                AppendMessage(packet, isOwnMessage: false);
            }
        });

        _client.StatusChanged += message => SafeUi(() =>
        {
            UpdateClientUi();
            UpdateOverallStatus();
        });
        _client.MessageReceived += packet => SafeUi(() =>
        {
            AppendMessage(packet, isOwnMessage: packet.Kind == "chat" &&
                string.Equals(packet.Sender, _connectedUsername, StringComparison.CurrentCultureIgnoreCase));
        });

        FormClosing += OnFormClosing;
    }

    private void StartServer()
    {
        if (!TryReadPort(_serverPortInput.Text, out var port))
        {
            ShowValidationMessage("Sunucu portu 1 ile 65535 arasında olmalıdır.");
            return;
        }

        try
        {
            _server.Start(port);
            AppendNotice($"Sunucu {port} portunda başlatıldı.");
            UpdateServerUi();
            UpdateOverallStatus();
        }
        catch (SocketException ex)
        {
            ShowErrorMessage($"Sunucu başlatılamadı. Port kullanımda olabilir.\n\n{ex.Message}");
        }
        catch (Exception ex)
        {
            ShowErrorMessage($"Sunucu başlatılamadı.\n\n{ex.Message}");
        }
    }

    private async Task StopServerAsync()
    {
        await _server.StopAsync();
        AppendNotice("Sunucu durduruldu. Açık istemci bağlantıları kapatıldı.");
        UpdateServerUi();
        UpdateOverallStatus();
    }

    private async Task ConnectClientAsync()
    {
        var username = _usernameInput.Text.Trim();
        var host = _hostInput.Text.Trim();

        if (username.Length is < 2 or > 20)
        {
            ShowValidationMessage("Kullanıcı adı 2 ile 20 karakter arasında olmalıdır.");
            _usernameInput.Focus();
            return;
        }

        if (string.IsNullOrWhiteSpace(host))
        {
            ShowValidationMessage("Sunucu adresini girin.");
            _hostInput.Focus();
            return;
        }

        if (!TryReadPort(_clientPortInput.Text, out var port))
        {
            ShowValidationMessage("İstemci portu 1 ile 65535 arasında olmalıdır.");
            _clientPortInput.Focus();
            return;
        }

        _connectedUsername = username;
        _connectButton.Enabled = false;
        try
        {
            await _client.ConnectAsync(host, port, username);
            UpdateClientUi();
        }
        catch (SocketException ex)
        {
            ShowErrorMessage($"Sunucuya bağlanılamadı. Adresi ve portu kontrol edin.\n\n{ex.Message}");
            UpdateClientUi();
        }
        catch (OperationCanceledException)
        {
            ShowErrorMessage("Bağlantı zaman aşımına uğradı. Sunucunun açık olduğunu kontrol edin.");
            UpdateClientUi();
        }
        catch (Exception ex)
        {
            ShowErrorMessage($"Bağlantı kurulamadı.\n\n{ex.Message}");
            UpdateClientUi();
        }
        finally
        {
            _connectButton.Enabled = !_client.IsConnected;
        }
    }

    private async Task SendMessageAsync()
    {
        var message = _messageInput.Text.Trim();
        if (message.Length == 0)
        {
            return;
        }

        if (!_client.IsConnected)
        {
            ShowValidationMessage("Önce bir sunucuya bağlanın.");
            return;
        }

        try
        {
            await _client.SendMessageAsync(message);
            _messageInput.Clear();
            _messageInput.Focus();
        }
        catch (Exception ex) when (ex is IOException or SocketException or InvalidOperationException)
        {
            AppendNotice("Mesaj gönderilemedi. Bağlantıyı kontrol edip yeniden deneyin.");
            await _client.DisconnectAsync("Bağlantı gönderim sırasında koptu.");
        }
    }

    private void UpdateServerUi()
    {
        var running = _server.IsRunning;
        _startServerButton.Enabled = !running;
        _stopServerButton.Enabled = running;
        _serverPortInput.Enabled = !running;
        ConfigurePill(_serverStatusPill, running ? "AKTİF" : "KAPALI", running);
        _serverStatusPill.Location = new Point(running ? 210 : 205, 17);
    }

    private void UpdateClientUi()
    {
        var connected = _client.IsConnected;
        _connectButton.Enabled = !connected;
        _disconnectButton.Enabled = connected;
        _usernameInput.Enabled = !connected;
        _hostInput.Enabled = !connected;
        _clientPortInput.Enabled = !connected;
        _messageInput.Enabled = connected;
        _sendButton.Enabled = connected;
        ConfigurePill(_clientStatusPill, connected ? "BAĞLI" : "BAĞLI DEĞİL", connected);
        _clientStatusPill.Size = new Size(connected ? 64 : 92, 23);
        _clientStatusPill.Location = new Point(connected ? 204 : 176, 17);
        UpdateOverallStatus();
    }

    private void UpdateOverallStatus()
    {
        var serverRunning = _server.IsRunning;
        var clientConnected = _client.IsConnected;
        var text = serverRunning && clientConnected
            ? "●  SUNUCU VE İSTEMCİ AKTİF"
            : serverRunning
                ? "●  SUNUCU AKTİF"
                : clientConnected
                    ? "●  SUNUCUYA BAĞLI"
                    : "●  HAZIR";

        _overallStatusPill.Text = text;
        _overallStatusPill.BackColor = serverRunning || clientConnected
            ? Color.FromArgb(22, 60, 57)
            : ChatPalette.SurfaceRaised;
        _overallStatusPill.ForeColor = serverRunning || clientConnected
            ? Color.FromArgb(127, 229, 190)
            : ChatPalette.Muted;
    }

    private void UpdateClientList(IReadOnlyList<string> clients)
    {
        _clientsList.BeginUpdate();
        _clientsList.Items.Clear();
        foreach (var client in clients)
        {
            _clientsList.Items.Add(client);
        }

        if (clients.Count == 0)
        {
            _clientsList.Items.Add("Henüz bağlı kullanıcı yok");
        }

        _clientsList.EndUpdate();
        _clientCountLabel.Text = $"{clients.Count} KİŞİ";
    }

    private void AppendNotice(string text)
    {
        AppendMessage(new ChatPacket
        {
            Kind = "notice",
            Sender = "SİSTEM",
            Text = text,
            Timestamp = DateTimeOffset.Now
        }, isOwnMessage: false);
    }

    private void AppendMessage(ChatPacket packet, bool isOwnMessage)
    {
        var isSystem = packet.Kind == "notice";
        var row = new ChatMessageRow(packet, isOwnMessage, isSystem)
        {
            Width = Math.Max(120, _messagesPanel.ClientSize.Width - 54)
        };

        _messagesPanel.Controls.Add(row);
        _messageCount++;
        _messageCountLabel.Text = $"{_messageCount} İLETİ";
        _messagesPanel.ScrollControlIntoView(row);
        ResizeMessageRows();
    }

    private void ResizeMessageRows()
    {
        if (_messagesPanel.IsDisposed)
        {
            return;
        }

        var rowWidth = Math.Max(120, _messagesPanel.ClientSize.Width - _messagesPanel.Padding.Horizontal - 20);
        foreach (Control control in _messagesPanel.Controls)
        {
            if (control is ChatMessageRow row)
            {
                row.Width = rowWidth;
            }
        }
    }

    private static bool TryReadPort(string text, out int port)
    {
        return int.TryParse(text, out port) && port is >= 1 and <= 65535;
    }

    private void SafeUi(Action update)
    {
        if (_allowClose || IsDisposed || Disposing || !IsHandleCreated)
        {
            return;
        }

        try
        {
            if (InvokeRequired)
            {
                BeginInvoke(update);
            }
            else
            {
                update();
            }
        }
        catch (InvalidOperationException)
        {
            // The form may have started closing after the event was raised.
        }
    }

    private void DrawClientItem(object? sender, DrawItemEventArgs e)
    {
        e.DrawBackground();
        if (e.Index >= 0)
        {
            var item = _clientsList.Items[e.Index]?.ToString() ?? string.Empty;
            var isPlaceholder = item.StartsWith("Henüz", StringComparison.CurrentCulture);
            var color = isPlaceholder ? ChatPalette.Muted : ChatPalette.Text;
            TextRenderer.DrawText(e.Graphics, isPlaceholder ? item : $"●  {item}", e.Font,
                e.Bounds, color, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }

        e.DrawFocusRectangle();
    }

    private void ShowValidationMessage(string message)
    {
        MessageBox.Show(this, message, "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void ShowErrorMessage(string message)
    {
        MessageBox.Show(this, message, "Bağlantı Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    private async void OnFormClosing(object? sender, FormClosingEventArgs e)
    {
        if (_allowClose)
        {
            return;
        }

        e.Cancel = true;
        _allowClose = true;
        await _client.DisconnectAsync("Uygulama kapatıldı.");
        await _server.StopAsync();
        BeginInvoke(new Action(Close));
    }
}
