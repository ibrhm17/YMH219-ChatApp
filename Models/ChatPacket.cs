namespace YMH219.ChatApp.Models;

/// <summary>
/// A single line in the lightweight JSON chat protocol.
/// Each packet is serialized as one UTF-8 JSON line over TCP.
/// </summary>
public sealed class ChatPacket
{
    public string Kind { get; init; } = "chat";
    public string Sender { get; init; } = string.Empty;
    public string Text { get; init; } = string.Empty;
    public DateTimeOffset Timestamp { get; init; } = DateTimeOffset.Now;
}
