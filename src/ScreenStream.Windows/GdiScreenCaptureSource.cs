using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using ScreenStream.Common;
using ScreenStream.Core;
using Screen = System.Windows.Forms.Screen;

namespace ScreenStream.Windows;

public sealed class GdiScreenCaptureSource : IScreenCaptureSource
{
    public Task<IReadOnlyList<MonitorInfo>> GetMonitorsAsync(CancellationToken cancellationToken = default)
    {
        IReadOnlyList<MonitorInfo> monitors = Screen.AllScreens
            .Select(screen => new MonitorInfo(
                screen.DeviceName,
                screen.DeviceName,
                screen.Bounds.X,
                screen.Bounds.Y,
                screen.Bounds.Width,
                screen.Bounds.Height,
                screen.Primary))
            .ToArray();

        return Task.FromResult(monitors);
    }

    public Task<CapturedFrame> CaptureAsync(string monitorId, bool captureAllDisplays, ResolutionPreset resolutionPreset, CancellationToken cancellationToken = default)
    {
        var screen = Screen.AllScreens.FirstOrDefault(x => x.DeviceName == monitorId) ?? Screen.PrimaryScreen ?? Screen.AllScreens[0];
        var bounds = captureAllDisplays
            ? Screen.AllScreens.Select(x => x.Bounds).Aggregate(Rectangle.Union)
            : screen.Bounds;

        using var bitmap = new Bitmap(bounds.Width, bounds.Height, PixelFormat.Format32bppArgb);
        using (var graphics = Graphics.FromImage(bitmap))
        {
            graphics.CopyFromScreen(bounds.Location, Point.Empty, bounds.Size, CopyPixelOperation.SourceCopy);
        }

        var (targetWidth, targetHeight) = ResolutionHelper.Resolve(resolutionPreset, bitmap.Width, bitmap.Height);
        using var resized = Resize(bitmap, targetWidth, targetHeight);
        var data = resized.LockBits(new Rectangle(0, 0, resized.Width, resized.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        try
        {
            var buffer = new byte[Math.Abs(data.Stride) * data.Height];
            Marshal.Copy(data.Scan0, buffer, 0, buffer.Length);
            return Task.FromResult(new CapturedFrame(buffer, resized.Width, resized.Height, data.Stride, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()));
        }
        finally
        {
            resized.UnlockBits(data);
        }
    }

    private static Bitmap Resize(Bitmap source, int width, int height)
    {
        if (source.Width == width && source.Height == height)
        {
            return (Bitmap)source.Clone();
        }

        var target = new Bitmap(width, height, PixelFormat.Format32bppArgb);
        using var graphics = Graphics.FromImage(target);
        graphics.CompositingQuality = CompositingQuality.HighSpeed;
        graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
        graphics.SmoothingMode = SmoothingMode.None;
        graphics.DrawImage(source, 0, 0, width, height);
        return target;
    }
}
