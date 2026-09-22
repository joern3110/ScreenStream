using ScreenStream.Common;

namespace ScreenStream.Core.Statistics;

public sealed class StatisticsAccumulator
{
    private readonly Queue<(DateTime Timestamp, int Bytes)> _samples = new();
    private readonly Queue<DateTime> _frames = new();
    private readonly object _gate = new();
    private int _droppedPackets;
    private int _receivedPackets;

    public void RecordFrame(int bytes)
    {
        lock (_gate)
        {
            var now = DateTime.UtcNow;
            _samples.Enqueue((now, bytes));
            _frames.Enqueue(now);
            Trim(now);
        }
    }

    public void RecordPacket(bool dropped)
    {
        lock (_gate)
        {
            _receivedPackets++;
            if (dropped)
            {
                _droppedPackets++;
            }
        }
    }

    public StreamStatistics Snapshot(double latencyMs, int width, int height, VideoCodec codec, ConnectionState state, string status, ISystemMetricsProvider? metrics = null)
    {
        lock (_gate)
        {
            var now = DateTime.UtcNow;
            Trim(now);
            var bytesPerSecond = _samples.Sum(x => x.Bytes);
            var fps = _frames.Count;
            var packetLoss = _receivedPackets == 0 ? 0 : _droppedPackets * 100d / _receivedPackets;
            var usage = metrics?.GetCurrentUsage() ?? (0d, 0d);

            return new StreamStatistics(
                fps,
                bytesPerSecond * 8d / 1_000_000d,
                latencyMs,
                packetLoss,
                usage.CpuPercent,
                usage.GpuPercent,
                width,
                height,
                codec,
                state,
                status);
        }
    }

    private void Trim(DateTime now)
    {
        while (_samples.Count > 0 && (now - _samples.Peek().Timestamp).TotalSeconds > 1)
        {
            _samples.Dequeue();
        }

        while (_frames.Count > 0 && (now - _frames.Peek()).TotalSeconds > 1)
        {
            _frames.Dequeue();
        }
    }
}
