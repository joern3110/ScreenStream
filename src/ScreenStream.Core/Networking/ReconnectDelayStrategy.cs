namespace ScreenStream.Core.Networking;

public static class ReconnectDelayStrategy
{
    private static readonly TimeSpan[] Delays =
    [
        TimeSpan.FromSeconds(1),
        TimeSpan.FromSeconds(2),
        TimeSpan.FromSeconds(5),
        TimeSpan.FromSeconds(10),
    ];

    public static IReadOnlyList<TimeSpan> Sequence() => Delays;
}
