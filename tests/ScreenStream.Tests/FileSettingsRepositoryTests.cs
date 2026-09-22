using ScreenStream.Common;
using ScreenStream.Core.Settings;

namespace ScreenStream.Tests;

public sealed class FileSettingsRepositoryTests
{
    [Fact]
    public async Task SaveAndLoad_RoundTripsSettings()
    {
        var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var path = Path.Combine(directory, "settings.json");
        var repository = new FileSettingsRepository(path);
        var expected = new AppSettings
        {
            ControlPort = 5050,
            LastSenderIp = "192.168.0.12",
            LastMonitorId = "Display1",
            FramesPerSecond = 30,
            BitrateMbps = 75,
            Codec = VideoCodec.H265,
            ScalingMode = ScalingMode.Stretch,
        };

        await repository.SaveAsync(expected);
        var actual = await repository.LoadAsync();

        Assert.Equal(expected, actual);
    }
}
