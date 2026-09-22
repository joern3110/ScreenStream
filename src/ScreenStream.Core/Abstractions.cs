using ScreenStream.Common;

namespace ScreenStream.Core;

public interface ISettingsRepository
{
    Task<AppSettings> LoadAsync(CancellationToken cancellationToken = default);
    Task SaveAsync(AppSettings settings, CancellationToken cancellationToken = default);
}

public interface IScreenCaptureSource
{
    Task<IReadOnlyList<MonitorInfo>> GetMonitorsAsync(CancellationToken cancellationToken = default);
    Task<CapturedFrame> CaptureAsync(string monitorId, bool captureAllDisplays, ResolutionPreset resolutionPreset, CancellationToken cancellationToken = default);
}

public interface IVideoEncoder
{
    Task<EncodedVideoFrame> EncodeAsync(CapturedFrame frame, VideoCodec codec, uint frameId, CancellationToken cancellationToken = default);
}

public interface ISystemMetricsProvider
{
    (double CpuPercent, double GpuPercent) GetCurrentUsage();
}
