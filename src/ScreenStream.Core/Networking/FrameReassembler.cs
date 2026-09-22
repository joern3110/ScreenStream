using ScreenStream.Common;

namespace ScreenStream.Core.Networking;

public sealed class FrameReassembler
{
    private readonly Dictionary<uint, PendingFrame> _frames = new();
    private readonly object _gate = new();
    private ushort? _lastSequence;

    public bool TryAddPacket(ReadOnlyMemory<byte> packet, out ReceivedVideoFrame? frame, out bool detectedLoss)
    {
        detectedLoss = false;
        frame = null;
        var parsed = TransportPacketCodec.ParsePacket(packet);

        lock (_gate)
        {
            if (_lastSequence.HasValue && parsed.Header.PacketSequence > _lastSequence + 1 && parsed.Header.FrameId == _frames.Keys.LastOrDefault())
            {
                detectedLoss = true;
            }

            _lastSequence = parsed.Header.PacketSequence;
            if (!_frames.TryGetValue(parsed.Header.FrameId, out var pending))
            {
                pending = new PendingFrame(parsed.Header);
                _frames.Add(parsed.Header.FrameId, pending);
            }

            pending.Add(parsed.Header.PacketSequence, parsed.Payload.ToArray());
            if (!pending.IsComplete)
            {
                Cleanup();
                return false;
            }

            _frames.Remove(parsed.Header.FrameId);
            frame = new ReceivedVideoFrame(parsed.Header.FrameId, parsed.Header.Width, parsed.Header.Height, parsed.Header.Codec, parsed.Header.TimestampMilliseconds, pending.Combine());
            return true;
        }
    }

    private void Cleanup()
    {
        var stale = _frames.Where(x => (DateTime.UtcNow - x.Value.CreatedUtc).TotalSeconds > 2).Select(x => x.Key).ToArray();
        foreach (var key in stale)
        {
            _frames.Remove(key);
        }
    }

    private sealed class PendingFrame
    {
        private readonly byte[][] _parts;
        private int _received;

        public PendingFrame(TransportPacketHeader header)
        {
            Header = header;
            _parts = new byte[header.PacketTotal][];
            CreatedUtc = DateTime.UtcNow;
        }

        public TransportPacketHeader Header { get; }
        public DateTime CreatedUtc { get; }
        public bool IsComplete => _received == _parts.Length;

        public void Add(int index, byte[] payload)
        {
            if (_parts[index] is not null)
            {
                return;
            }

            _parts[index] = payload;
            _received++;
        }

        public byte[] Combine()
        {
            var length = _parts.Sum(x => x.Length);
            var buffer = new byte[length];
            var offset = 0;
            foreach (var part in _parts)
            {
                Buffer.BlockCopy(part, 0, buffer, offset, part.Length);
                offset += part.Length;
            }

            return buffer;
        }
    }
}
