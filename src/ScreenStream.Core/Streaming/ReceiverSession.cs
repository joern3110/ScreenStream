using ScreenStream.Common;
using ScreenStream.Core.Networking;
using ScreenStream.Core.Statistics;

namespace ScreenStream.Core.Streaming;

public sealed class ReceiverSession : IAsyncDisposable
{
    private readonly StatisticsAccumulator _statistics = new();
    private readonly ISystemMetricsProvider? _metricsProvider;
    private ControlChannelClient? _controlClient;
    private UdpVideoChannel? _videoChannel;
    private CancellationTokenSource? _runCts;
    private readonly FrameReassembler _reassembler = new();
    private ConnectionState _connectionState = ConnectionState.Disconnected;
    private StreamProfile? _profile;
    private Task? _receiveTask;

    public ReceiverSession(ISystemMetricsProvider? metricsProvider = null)
    {
        _metricsProvider = metricsProvider;
    }

    public event EventHandler<ReceivedVideoFrame>? FrameReceived;
    public event EventHandler<StreamStatistics>? StatisticsChanged;
    public event EventHandler<string>? StatusChanged;

    public async Task ConnectAsync(string senderIp, int controlPort, StreamProfile profile, CancellationToken cancellationToken = default)
    {
        _profile = profile;
        _runCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var videoPort = controlPort + 1;
        _videoChannel = new UdpVideoChannel(videoPort);
        _connectionState = ConnectionState.Connecting;
        PublishStats("Connecting...");

        foreach (var delay in new[] { TimeSpan.Zero }.Concat(ReconnectDelayStrategy.Sequence()))
        {
            try
            {
                if (delay > TimeSpan.Zero)
                {
                    _connectionState = ConnectionState.Reconnecting;
                    PublishStats($"Reconnecting in {delay.TotalSeconds:0}s...");
                    await Task.Delay(delay, _runCts.Token).ConfigureAwait(false);
                }

                _controlClient = new ControlChannelClient();
                await _controlClient.ConnectAsync(senderIp, controlPort, new ConnectRequestMessage(Environment.MachineName, videoPort, profile), _runCts.Token).ConfigureAwait(false);
                var accepted = await _controlClient.ReadAcceptedAsync(_runCts.Token).ConfigureAwait(false);
                _connectionState = ConnectionState.Connected;
                PublishStatus(accepted.Welcome);
                _receiveTask = Task.Run(() => ReceiveLoopAsync(_runCts.Token), _runCts.Token);
                _ = Task.Run(() => HeartbeatLoopAsync(_runCts.Token), _runCts.Token);
                return;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                if (_controlClient is not null)
                {
                    await _controlClient.DisposeAsync().ConfigureAwait(false);
                    _controlClient = null;
                }

                PublishStatus($"Connect failed: {ex.Message}");
            }
        }

        _connectionState = ConnectionState.Failed;
        PublishStats("Connection failed");
    }

    public async Task DisconnectAsync()
    {
        if (_runCts is null)
        {
            return;
        }

        _runCts.Cancel();
        if (_receiveTask is not null)
        {
            await Task.WhenAny(_receiveTask, Task.Delay(500)).ConfigureAwait(false);
        }

        _connectionState = ConnectionState.Disconnected;
        PublishStats("Disconnected");
    }

    private async Task ReceiveLoopAsync(CancellationToken cancellationToken)
    {
        if (_videoChannel is null || _profile is null)
        {
            return;
        }

        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                var datagram = await _videoChannel.ReceiveAsync(cancellationToken).ConfigureAwait(false);
                var completed = _reassembler.TryAddPacket(datagram.Buffer, out var frame, out var detectedLoss);
                _statistics.RecordPacket(detectedLoss);
                if (!completed || frame is null)
                {
                    continue;
                }

                _statistics.RecordFrame(frame.Payload.Length);
                FrameReceived?.Invoke(this, frame);
                var latency = Math.Max(0, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - frame.TimestampMilliseconds);
                StatisticsChanged?.Invoke(this, _statistics.Snapshot(latency, frame.Width, frame.Height, frame.Codec, _connectionState, "Receiving", _metricsProvider));
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (ObjectDisposedException)
            {
                break;
            }
            catch (Exception ex)
            {
                PublishStatus($"Receive error: {ex.Message}");
            }
        }
    }

    private async Task HeartbeatLoopAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested && _controlClient is not null)
        {
            try
            {
                await _controlClient.SendHeartbeatAsync(cancellationToken).ConfigureAwait(false);
                await Task.Delay(1000, cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch
            {
                break;
            }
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
        await DisconnectAsync().ConfigureAwait(false);
        if (_controlClient is not null)
        {
            await _controlClient.DisposeAsync().ConfigureAwait(false);
        }

        if (_videoChannel is not null)
        {
            await _videoChannel.DisposeAsync().ConfigureAwait(false);
        }

        _runCts?.Dispose();
    }
}
