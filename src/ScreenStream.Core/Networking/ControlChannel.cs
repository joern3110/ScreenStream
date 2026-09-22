using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using ScreenStream.Common;

namespace ScreenStream.Core.Networking;

public sealed class ControlChannelServer : IAsyncDisposable
{
    private readonly TcpListener _listener;
    private TcpClient? _client;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public ControlChannelServer(int port)
    {
        _listener = new TcpListener(IPAddress.Any, port);
    }

    public void Start() => _listener.Start();

    public async Task<(ConnectRequestMessage Request, string RemoteAddress)> AcceptAsync(CancellationToken cancellationToken)
    {
        _client = await _listener.AcceptTcpClientAsync(cancellationToken).ConfigureAwait(false);
        using var reader = new StreamReader(_client.GetStream(), Encoding.UTF8, leaveOpen: true);
        var line = await reader.ReadLineAsync(cancellationToken).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(line))
        {
            throw new InvalidDataException("Missing connect request.");
        }

        var request = JsonSerializer.Deserialize<ConnectRequestMessage>(line, JsonOptions)
            ?? throw new InvalidDataException("Invalid connect request.");
        var remoteAddress = ((_client.Client.RemoteEndPoint as IPEndPoint)?.Address ?? IPAddress.Loopback).ToString();
        return (request, remoteAddress);
    }

    public async Task SendAcceptedAsync(ConnectAcceptedMessage message, CancellationToken cancellationToken)
    {
        if (_client is null)
        {
            throw new InvalidOperationException("No active client.");
        }

        var payload = JsonSerializer.Serialize(message, JsonOptions) + "\n";
        var bytes = Encoding.UTF8.GetBytes(payload);
        await _client.GetStream().WriteAsync(bytes, cancellationToken).ConfigureAwait(false);
    }

    public async Task WaitForDisconnectAsync(CancellationToken cancellationToken)
    {
        if (_client is null)
        {
            return;
        }

        using var reader = new StreamReader(_client.GetStream(), Encoding.UTF8, leaveOpen: true);
        while (!cancellationToken.IsCancellationRequested)
        {
            var line = await reader.ReadLineAsync(cancellationToken).ConfigureAwait(false);
            if (line is null)
            {
                break;
            }
        }
    }

    public ValueTask DisposeAsync()
    {
        _client?.Dispose();
        _listener.Stop();
        return ValueTask.CompletedTask;
    }
}

public sealed class ControlChannelClient : IAsyncDisposable
{
    private readonly TcpClient _client = new();
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task ConnectAsync(string host, int port, ConnectRequestMessage request, CancellationToken cancellationToken)
    {
        await _client.ConnectAsync(host, port, cancellationToken).ConfigureAwait(false);
        var payload = JsonSerializer.Serialize(request, JsonOptions) + "\n";
        var bytes = Encoding.UTF8.GetBytes(payload);
        await _client.GetStream().WriteAsync(bytes, cancellationToken).ConfigureAwait(false);
    }

    public async Task<ConnectAcceptedMessage> ReadAcceptedAsync(CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(_client.GetStream(), Encoding.UTF8, leaveOpen: true);
        var line = await reader.ReadLineAsync(cancellationToken).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(line))
        {
            throw new InvalidDataException("Missing accept response.");
        }

        return JsonSerializer.Deserialize<ConnectAcceptedMessage>(line, JsonOptions)
            ?? throw new InvalidDataException("Invalid accept response.");
    }

    public bool IsConnected => _client.Connected;

    public async Task SendHeartbeatAsync(CancellationToken cancellationToken)
    {
        if (!_client.Connected)
        {
            return;
        }

        var payload = JsonSerializer.Serialize(new HeartbeatMessage(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()), JsonOptions) + "\n";
        var bytes = Encoding.UTF8.GetBytes(payload);
        await _client.GetStream().WriteAsync(bytes, cancellationToken).ConfigureAwait(false);
    }

    public ValueTask DisposeAsync()
    {
        _client.Dispose();
        return ValueTask.CompletedTask;
    }
}
