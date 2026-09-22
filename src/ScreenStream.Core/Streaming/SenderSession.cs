using System.Net;
using ScreenStream.Common;
using ScreenStream.Core.Networking;
using ScreenStream.Core.Statistics;

namespace ScreenStream.Core.Streaming;

public sealed class SenderSession : IAsyncDisposable
{
    private readonly IScreenCaptureSource _captureSource;
    private readonly IVideoEncoder _encoder;
    private readonly ISystemMetricsProvider? _metricsProvider;
    private readonly StatisticsAccumulator _statistics = new();
    private readonly ControlChannelServer _controlServer;
    private readonly UdpVideoChannel _videoChannel;
    private CancellationTokenSource? _runCts;
    private Task? _streamTask;
    private Task? _controlTask;
    private StreamProfile? _profile;
    private IPEndPoint? _receiverEndpoint;
    private ConnectionState _connectionState = ConnectionState.Disconnected;

    public SenderSession(IScreenCaptureSource captureSource, IVideoEncoder encoder, int controlPort, ISystemMetricsProvider? metricsProvider = null)
    {
        _captureSource = captureSource;
        _encoder = encoder;
        _metricsProvider = metricsProvider;
        _controlServer = new ControlChannelServer(controlPort);
        _videoChannel = new UdpVideoChannel(controlPort + 1);
    }

    public event EventHandler<StreamStatistics>? StatisticsChanged;
    public event EventHandler<string>? StatusChanged;

    public async Task StartAsync(StreamProfile profile, CancellationToken cancellationToken = default)
    {
        _profile = profile;
        _runCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        _controlServer.Start();
        _connectionState = ConnectionState.Connecting;
        PublishStats("Waiting for receiver...");
        _controlTask = Task.Run(() => AcceptLoopAsync(_runCts.Token), _runCts.Token);
        await Task.CompletedTask;
    }

    public async Task StopAsync()
    {
        if (_runCts is null)
        {
            return;
        }

        _runCts.Cancel();
        if (_streamTask is not null)
        {
            await Task.WhenAny(_streamTask, Task.Delay(500)).ConfigureAwait(false);
        }

        _connectionState = ConnectionState.Disconnected;
        PublishStats("Stopped");
    }

    private async Task AcceptLoopAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                var (request, remoteAddress) = await _controlServer.AcceptAsync(cancellationToken).ConfigureAwait(false);
                _receiverEndpoint = new IPEndPoint(IPAddress.Parse(remoteAddress), request.VideoPort);
                _connectionState = ConnectionState.Connected;
                PublishStatus($"Receiver connected: {request.ReceiverName}");
                await _controlServer.SendAcceptedAsync(new ConnectAcceptedMessage(Environment.MachineName, request.VideoPort, _profile!, "ScreenStream connected"), cancellationToken).ConfigureAwait(false);
                _streamTask = Task.Run(() => StreamLoopAsync(cancellationToken), cancellationToken);
                await _controlServer.WaitForDisconnectAsync(cancellationToken).ConfigureAwait(false);
                _receiverEndpoint = null;
                _connectionState = ConnectionState.Connecting;
                PublishStats("Receiver disconnected. Waiting for reconnect...");
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _connectionState = ConnectionState.Failed;
                PublishStatus($"Control error: {ex.Message}");
                await Task.Delay(1000, cancellationToken).ConfigureAwait(false);
            }
        }
    }

    private async Task StreamLoopAsync(CancellationToken cancellationToken)
    {
        var frameId = 0u;
        while (!cancellationToken.IsCancellationRequested)
        {
            if (_receiverEndpoint is null || _profile is null)
            {
                await Task.Delay(100, cancellationToken).ConfigureAwait(false);
                continue;
            }

            var start = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var captured = await _captureSource.CaptureAsync(_profile.MonitorId, _profile.CaptureAllDisplays, _profile.Resolution, cancellationToken).ConfigureAwait(false);
            var encoded = await _encoder.EncodeAsync(captured, _profile.Codec, frameId++, cancellationToken).ConfigureAwait(false);
            await _videoChannel.SendFrameAsync(encoded, _receiverEndpoint, cancellationToken).ConfigureAwait(false);
            _statistics.RecordFrame(encoded.Payload.Length);
            PublishStats("Streaming");
            var delay = Math.Max(1, (1000 / Math.Max(1, _profile.FramesPerSecond)) - (int)(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - start));
            await Task.Delay(delay, cancellationToken).ConfigureAwait(false);
        }
    }

    private void PublishStatus(string status)
    {
        StatusChanged?.Invoke(this, status);
        PublishStats(status);
    }

    private void PublishStats(string status)
    {
        var profile = _profile ?? new StreamProfile(string.Empty, ResolutionPreset.Auto, 60, 50, VideoCodec.H264, false, ScalingMode.FitToScreen);
        StatisticsChanged?.Invoke(this, _statistics.Snapshot(0, 0, 0, profile.Codec, _connectionState, status, _metricsProvider));
    }

    public async ValueTask DisposeAsync()
    {
        await StopAsync().ConfigureAwait(false);
        await _controlServer.DisposeAsync().ConfigureAwait(false);
        await _videoChannel.DisposeAsync().ConfigureAwait(false);
        _runCts?.Dispose();
    }
}
