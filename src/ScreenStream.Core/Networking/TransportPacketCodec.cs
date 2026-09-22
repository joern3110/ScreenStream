using System.Buffers.Binary;
using ScreenStream.Common;

namespace ScreenStream.Core.Networking;

public sealed class TransportPacketHeader
{
    public required uint FrameId { get; init; }
    public required ushort PacketSequence { get; init; }
    public required ushort PacketTotal { get; init; }
    public required int Width { get; init; }
    public required int Height { get; init; }
    public required VideoCodec Codec { get; init; }
    public required long TimestampMilliseconds { get; init; }
}

public static class TransportPacketCodec
{
    private const int HeaderSize = 4 + 4 + 2 + 2 + 2 + 2 + 1 + 8;

    public static IReadOnlyList<byte[]> FragmentFrame(EncodedVideoFrame frame, int maxUdpPayload = TransportConstants.MaxUdpPayload)
    {
        var maxPayloadBytes = maxUdpPayload - HeaderSize;
        if (maxPayloadBytes <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxUdpPayload));
        }

        var packetTotal = (ushort)Math.Ceiling(frame.Payload.Length / (double)maxPayloadBytes);
        if (packetTotal == 0)
        {
            packetTotal = 1;
        }

        var result = new List<byte[]>(packetTotal);
        for (ushort index = 0; index < packetTotal; index++)
        {
            var payloadOffset = index * maxPayloadBytes;
            var payloadLength = Math.Min(maxPayloadBytes, frame.Payload.Length - payloadOffset);
            if (payloadLength < 0)
            {
                payloadLength = 0;
            }

            var buffer = new byte[HeaderSize + payloadLength];
            WriteHeader(buffer, new TransportPacketHeader
            {
                FrameId = frame.FrameId,
                PacketSequence = index,
                PacketTotal = packetTotal,
                Width = frame.Width,
                Height = frame.Height,
                Codec = frame.Codec,
                TimestampMilliseconds = frame.TimestampMilliseconds,
            });

            if (payloadLength > 0)
            {
                Buffer.BlockCopy(frame.Payload, payloadOffset, buffer, HeaderSize, payloadLength);
            }

            result.Add(buffer);
        }

        return result;
    }

    public static (TransportPacketHeader Header, ReadOnlyMemory<byte> Payload) ParsePacket(ReadOnlyMemory<byte> packet)
    {
        if (packet.Length < HeaderSize)
        {
            throw new InvalidDataException("Packet is too small.");
        }

        var span = packet.Span;
        var magic = BinaryPrimitives.ReadUInt32LittleEndian(span[..4]);
        if (magic != TransportConstants.PacketMagic)
        {
            throw new InvalidDataException("Invalid packet magic.");
        }

        var header = new TransportPacketHeader
        {
            FrameId = BinaryPrimitives.ReadUInt32LittleEndian(span.Slice(4, 4)),
            PacketSequence = BinaryPrimitives.ReadUInt16LittleEndian(span.Slice(8, 2)),
            PacketTotal = BinaryPrimitives.ReadUInt16LittleEndian(span.Slice(10, 2)),
            Width = BinaryPrimitives.ReadUInt16LittleEndian(span.Slice(12, 2)),
            Height = BinaryPrimitives.ReadUInt16LittleEndian(span.Slice(14, 2)),
            Codec = (VideoCodec)span[16],
            TimestampMilliseconds = BinaryPrimitives.ReadInt64LittleEndian(span.Slice(17, 8)),
        };

        return (header, packet[HeaderSize..]);
    }

    private static void WriteHeader(Span<byte> buffer, TransportPacketHeader header)
    {
        BinaryPrimitives.WriteUInt32LittleEndian(buffer[..4], TransportConstants.PacketMagic);
        BinaryPrimitives.WriteUInt32LittleEndian(buffer.Slice(4, 4), header.FrameId);
        BinaryPrimitives.WriteUInt16LittleEndian(buffer.Slice(8, 2), header.PacketSequence);
        BinaryPrimitives.WriteUInt16LittleEndian(buffer.Slice(10, 2), header.PacketTotal);
        BinaryPrimitives.WriteUInt16LittleEndian(buffer.Slice(12, 2), checked((ushort)header.Width));
        BinaryPrimitives.WriteUInt16LittleEndian(buffer.Slice(14, 2), checked((ushort)header.Height));
        buffer[16] = (byte)header.Codec;
        BinaryPrimitives.WriteInt64LittleEndian(buffer.Slice(17, 8), header.TimestampMilliseconds);
    }
}
