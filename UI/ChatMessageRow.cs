using YMH219.ChatApp.Models;

namespace YMH219.ChatApp.UI;

/// <summary>
/// A full-width chat row that aligns a compact message card to either side.
/// </summary>
internal sealed class ChatMessageRow : UserControl
{
    private readonly Panel _bubble;
    private readonly bool _isOwnMessage;
    private readonly bool _isSystemMessage;

    public ChatMessageRow(ChatPacket packet, bool isOwnMessage, bool isSystemMessage)
    {
        _isOwnMessage = isOwnMessage;
        _isSystemMessage = isSystemMessage;
        Margin = new Padding(0, 0, 0, 9);
        Height = 42;
        BackColor = ChatPalette.Background;

        if (isSystemMessage)
        {
            var systemWidth = Math.Min(580, Math.Max(240,
                TextRenderer.MeasureText(packet.Text, new Font("Segoe UI", 8.5F)).Width + 36));
            _bubble = new Panel
            {
                Size = new Size(systemWidth, 34),
                BackColor = Color.FromArgb(21, 38, 56)
            };

            var label = new Label
            {
                Dock = DockStyle.Fill,
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleCenter,
                Text = packet.Text,
                Font = new Font("Segoe UI", 8.5F),
                ForeColor = ChatPalette.Muted,
                Padding = new Padding(10, 0, 10, 0)
            };
            _bubble.Controls.Add(label);
            Height = 40;
        }
        else
        {
            var bodyFont = new Font("Segoe UI", 9.2F);
            var maxBodyWidth = 420;
            var bodySize = TextRenderer.MeasureText(
                packet.Text,
                bodyFont,
                new Size(maxBodyWidth, int.MaxValue),
                TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl);
            var bubbleWidth = Math.Min(490, Math.Max(210, Math.Min(maxBodyWidth, bodySize.Width) + 28));
            var bodyHeight = Math.Max(20, bodySize.Height);
            var bubbleHeight = 46 + bodyHeight + 12;

            _bubble = new Panel
            {
                Size = new Size(bubbleWidth, bubbleHeight),
                BackColor = isOwnMessage ? Color.FromArgb(25, 54, 76) : Color.FromArgb(23, 36, 56)
            };

            var sender = new Label
            {
                Location = new Point(14, 9),
                Size = new Size(bubbleWidth - 100, 19),
                Text = packet.Sender,
                Font = new Font("Segoe UI Semibold", 8.2F, FontStyle.Bold),
                ForeColor = isOwnMessage ? ChatPalette.Accent : Color.FromArgb(155, 185, 211),
                AutoEllipsis = true
            };

            var timestamp = new Label
            {
                Location = new Point(bubbleWidth - 82, 9),
                Size = new Size(68, 19),
                Text = packet.Timestamp.ToLocalTime().ToString("HH:mm"),
                Font = new Font("Segoe UI", 7.8F),
                ForeColor = ChatPalette.Muted,
                TextAlign = ContentAlignment.MiddleRight
            };

            var body = new Label
            {
                Location = new Point(14, 31),
                Size = new Size(bubbleWidth - 28, bodyHeight + 2),
                Text = packet.Text,
                Font = bodyFont,
                ForeColor = ChatPalette.Text,
                AutoSize = false
            };

            _bubble.Controls.Add(sender);
            _bubble.Controls.Add(timestamp);
            _bubble.Controls.Add(body);
            Height = bubbleHeight + 6;
        }

        Controls.Add(_bubble);
        Resize += (_, _) => PositionBubble();
        PositionBubble();
    }

    private void PositionBubble()
    {
        var x = _isSystemMessage
            ? Math.Max(0, (ClientSize.Width - _bubble.Width) / 2)
            : _isOwnMessage
                ? Math.Max(0, ClientSize.Width - _bubble.Width - 2)
                : 2;

        _bubble.Location = new Point(x, 1);
    }
}
