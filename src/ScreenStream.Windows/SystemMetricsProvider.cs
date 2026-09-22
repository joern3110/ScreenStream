using System.Diagnostics;
using ScreenStream.Core;

namespace ScreenStream.Windows;

public sealed class SystemMetricsProvider : ISystemMetricsProvider
{
    public (double CpuPercent, double GpuPercent) GetCurrentUsage()
    {
        try
        {
            var process = Process.GetCurrentProcess();
            var cpu = Math.Min(100, process.TotalProcessorTime.TotalMilliseconds / Math.Max(1, Environment.ProcessorCount * 1000d));
            return (cpu, 0);
        }
        catch
        {
            return (0, 0);
        }
    }
}
