using System.Net;
using System.Net.Sockets;
using ScreenStream.Common;

namespace ScreenStream.Core.Networking;

public sealed class UdpVideoChannel : IAsyncDisposable
{
    private readonly UdpClient _client;

    public UdpVideoChannel(int localPort)
    {
        _client = new UdpClient(localPort);
    }

    public async Task SendFrameAsync(EncodedVideoFrame frame, IPEndPoint endpoint, CancellationToken cancellationToken)
    {
        foreach (var packet in TransportPacketCodec.FragmentFrame(frame))
        {
            cancellationToken.ThrowIfCancellationRequested();
            await _client.SendAsync(packet, packet.Length, endpoint).ConfigureAwait(false);
        }
    }

    public async Task<UdpReceiveResult> ReceiveAsync(CancellationToken cancellationToken)
    {
        using var registration = cancellationToken.Register(() => _client.Close());
        return await _client.ReceiveAsync().ConfigureAwait(false);
    }

    public ValueTask DisposeAsync()
    {
        _client.Dispose();
        return ValueTask.CompletedTask;
    }
}
