namespace ScreenStream.Common;

public enum StreamRole
{
    Sender,
    Receiver,
}

public enum VideoCodec
{
    H264,
    H265,
}

public enum ResolutionPreset
{
    Auto,
    P720,
    P1080,
    P1440,
    P2160,
}

public enum ScalingMode
{
    OriginalSize,
    FitToScreen,
    Stretch,
    Fullscreen,
}

public enum ConnectionState
{
    Disconnected,
    Connecting,
    Connected,
    Reconnecting,
    Failed,
}
