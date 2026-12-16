
using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text.Json;

namespace ServiceA.Services;

public class TransactionWebSocketManager
{
    private class ClientConnection
    {
        public WebSocket Socket { get; }
        public string? ResourceId { get; set; }
        public SemaphoreSlim SendLock { get; } = new(1, 1);

        public ClientConnection(WebSocket socket)
        {
            Socket = socket;
        }
    }

    private readonly ConcurrentDictionary<Guid, ClientConnection> _clients = new();

    public Guid AddClient(WebSocket socket)
    {
        var id = Guid.NewGuid();
        _clients[id] = new ClientConnection(socket);
        return id;
    }

    public void Subscribe(Guid clientId, string? resourceId)
    {
        if (_clients.TryGetValue(clientId, out var client))
        {
            client.ResourceId = resourceId;
        }
    }

    public async Task SendToClientAsync(Guid clientId, byte[] message)
    {
        if (!_clients.TryGetValue(clientId, out var client))
            return;

        await client.SendLock.WaitAsync();

        try
        {
            if (client.Socket.State == WebSocketState.Open)
            {
                await client.Socket.SendAsync(
                    message,
                    WebSocketMessageType.Text,
                    true,
                    CancellationToken.None);
            }
        }
        finally
        {
            client.SendLock.Release();
        }
    }

    public async Task RemoveClientAsync(Guid clientId)
    {
        if (_clients.TryRemove(clientId, out var client))
        {
            await client.SendLock.WaitAsync();

            try
            {
                if (client.Socket.State == WebSocketState.Open)
                {
                    await client.Socket.CloseAsync(
                        WebSocketCloseStatus.NormalClosure,
                        "Connection closed",
                        CancellationToken.None);
                }
            }
            finally
            {
                client.SendLock.Release();
            }
        }
    }

    public async Task NotifyAsync(
        string transactionId,
        string resourceId,
        string eventType,
        int remainingCapacity)
    {
        var notification = new
        {
            type = "notification",
            transactionId,
            resourceId,
            eventType,
            remainingCapacity
        };

        var message = JsonSerializer.SerializeToUtf8Bytes(notification);

        foreach (var entry in _clients)
        {
            var client = entry.Value;

            if (client.ResourceId != null &&
                client.ResourceId != resourceId)
                continue;

            try
            {
                await SendToClientAsync(entry.Key, message);
            }
            catch (WebSocketException)
            {
                // Disconnected clients are removed by their receive loop.
            }
        }
    }
}
