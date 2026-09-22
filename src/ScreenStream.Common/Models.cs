using System.Net;

namespace ScreenStream.Common;

public sealed record MonitorInfo(string Id, string Name, int X, int Y, int Width, int Height, bool IsPrimary)
{
    public override string ToString() => $"{Name} ({Width}x{Height})";
}

public sealed record StreamProfile(
    string MonitorId,
    ResolutionPreset Resolution,
    int FramesPerSecond,
    int BitrateMbps,
    VideoCodec Codec,
    bool CaptureAllDisplays,
    ScalingMode ScalingMode);

public sealed record AppSettings
{
    public int ControlPort { get; init; } = 5000;
    public string LastSenderIp { get; init; } = string.Empty;
    public string LastMonitorId { get; init; } = string.Empty;
    public ResolutionPreset Resolution { get; init; } = ResolutionPreset.Auto;
    public int FramesPerSecond { get; init; } = 60;
    public int BitrateMbps { get; init; } = 50;
    public VideoCodec Codec { get; init; } = VideoCodec.H264;
    public ScalingMode ScalingMode { get; init; } = ScalingMode.FitToScreen;
    public double WindowWidth { get; init; } = 1280;
    public double WindowHeight { get; init; } = 820;
    public bool ShowStatsOverlay { get; init; } = true;
}

public sealed record StreamStatistics(
    double FramesPerSecond,
    double BitrateMbps,
    double LatencyMilliseconds,
    double PacketLossPercent,
    double CpuPercent,
    double GpuPercent,
    int Width,
    int Height,
    VideoCodec Codec,
    ConnectionState ConnectionState,
    string Status);

public sealed record CapturedFrame(byte[] PixelData, int Width, int Height, int Stride, long TimestampMilliseconds);

public sealed record EncodedVideoFrame(uint FrameId, int Width, int Height, VideoCodec Codec, long TimestampMilliseconds, byte[] Payload);

public sealed record ReceivedVideoFrame(uint FrameId, int Width, int Height, VideoCodec Codec, long TimestampMilliseconds, byte[] Payload);

public sealed record ConnectRequestMessage(string ReceiverName, int VideoPort, StreamProfile RequestedProfile);
public sealed record ConnectAcceptedMessage(string SenderName, int VideoPort, StreamProfile ActiveProfile, string Welcome);
public sealed record HeartbeatMessage(long TimestampMilliseconds);
public sealed record ErrorMessage(string Message);

public static class TransportConstants
{
    public const uint PacketMagic = 0xABCD1234;
    public const int DefaultControlPort = 5000;
    public const int MaxUdpPayload = 1400;
}

public static class ResolutionHelper
{
    public static (int Width, int Height) Resolve(ResolutionPreset preset, int nativeWidth, int nativeHeight)
    {
        return preset switch
        {
            ResolutionPreset.P720 => Fit(1280, 720, nativeWidth, nativeHeight),
            ResolutionPreset.P1080 => Fit(1920, 1080, nativeWidth, nativeHeight),
            ResolutionPreset.P1440 => Fit(2560, 1440, nativeWidth, nativeHeight),
            ResolutionPreset.P2160 => Fit(3840, 2160, nativeWidth, nativeHeight),
            _ => (nativeWidth, nativeHeight),
        };
    }

    private static (int Width, int Height) Fit(int targetWidth, int targetHeight, int nativeWidth, int nativeHeight)
    {
        var scale = Math.Min((double)targetWidth / nativeWidth, (double)targetHeight / nativeHeight);
        if (scale >= 1)
        {
            return (nativeWidth, nativeHeight);
        }

        return ((int)Math.Round(nativeWidth * scale), (int)Math.Round(nativeHeight * scale));
    }
}
