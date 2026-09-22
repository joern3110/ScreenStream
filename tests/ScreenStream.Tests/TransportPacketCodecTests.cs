using ScreenStream.Common;
using ScreenStream.Core.Networking;

namespace ScreenStream.Tests;

public sealed class TransportPacketCodecTests
{
    [Fact]
    public void FragmentAndParse_RoundTripsHeaderAndPayload()
    {
        var payload = Enumerable.Range(0, 5000).Select(i => (byte)(i % 255)).ToArray();
        var frame = new EncodedVideoFrame(7, 1920, 1080, VideoCodec.H264, 123456789, payload);

        var packets = TransportPacketCodec.FragmentFrame(frame, 512);

        Assert.True(packets.Count > 1);
        var reassembler = new FrameReassembler();
        ReceivedVideoFrame? received = null;
        foreach (var packet in packets)
        {
            if (reassembler.TryAddPacket(packet, out var completed, out _))
            {
                received = completed;
            }
        }

        Assert.NotNull(received);
        Assert.Equal(frame.FrameId, received!.FrameId);
        Assert.Equal(frame.Width, received.Width);
        Assert.Equal(frame.Height, received.Height);
        Assert.Equal(frame.TimestampMilliseconds, received.TimestampMilliseconds);
        Assert.Equal(frame.Payload, received.Payload);
    }
}
