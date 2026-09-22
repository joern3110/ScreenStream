using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using ScreenStream.Common;
using ScreenStream.Core;

namespace ScreenStream.Windows;

public sealed class JpegVideoEncoder : IVideoEncoder
{
    public Task<EncodedVideoFrame> EncodeAsync(CapturedFrame frame, VideoCodec codec, uint frameId, CancellationToken cancellationToken = default)
    {
        using var bitmap = new Bitmap(frame.Width, frame.Height, PixelFormat.Format32bppArgb);
        var data = bitmap.LockBits(new Rectangle(0, 0, frame.Width, frame.Height), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        try
        {
            Marshal.Copy(frame.PixelData, 0, data.Scan0, frame.PixelData.Length);
        }
        finally
        {
            bitmap.UnlockBits(data);
        }

        using var stream = new MemoryStream();
        var encoder = ImageCodecInfo.GetImageEncoders().First(x => x.FormatID == ImageFormat.Jpeg.Guid);
        using var parameters = new EncoderParameters(1);
        parameters.Param[0] = new EncoderParameter(Encoder.Quality, 85L);
        bitmap.Save(stream, encoder, parameters);
        return Task.FromResult(new EncodedVideoFrame(frameId, frame.Width, frame.Height, codec, frame.TimestampMilliseconds, stream.ToArray()));
    }
}
