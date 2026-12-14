using iNEED.Mushni.ApplicationService.CPUs;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.InteropServices;

namespace iNEED.Mushni.Infrastructure;

public class CpuService : ICpuService
{
    public async Task<int> GetCpuLoadAsync()
    {
        var initial = await ReadCpuTimesAsync();
        await Task.Delay(TimeSpan.FromSeconds(1));
        var current = await ReadCpuTimesAsync();

        if (current.Total < initial.Total || current.Idle < initial.Idle)
        {
            throw new InvalidOperationException("CPU counters decreased while measuring CPU load.");
        }

        var totalDelta = current.Total - initial.Total;
        var idleDelta = current.Idle - initial.Idle;
        if (totalDelta == 0 || idleDelta > totalDelta)
        {
            throw new InvalidOperationException("Could not determine CPU load from the system counters.");
        }

        return (int)Math.Round((totalDelta - idleDelta) * 100d / totalDelta, MidpointRounding.AwayFromZero);
    }

    private static async Task<CpuTimes> ReadCpuTimesAsync()
    {
        if (OperatingSystem.IsLinux())
        {
            var contents = await File.ReadAllTextAsync("/proc/stat");
            var cpuLine = contents
                .Split('\n', StringSplitOptions.RemoveEmptyEntries)
                .FirstOrDefault(line => line.StartsWith("cpu ", StringComparison.Ordinal));

            if (cpuLine is null)
            {
                throw new InvalidDataException("The aggregate CPU counters were not found in /proc/stat.");
            }

            var values = cpuLine.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (values.Length < 5)
            {
                throw new InvalidDataException("The aggregate CPU counters in /proc/stat are incomplete.");
            }

            ulong total = 0;
            for (var index = 1; index < Math.Min(values.Length, 9); index++)
            {
                if (!ulong.TryParse(values[index], NumberStyles.None, CultureInfo.InvariantCulture, out var value))
                {
                    throw new InvalidDataException("The aggregate CPU counters in /proc/stat are invalid.");
                }

                total = checked(total + value);
            }

            var idle = ulong.Parse(values[4], NumberStyles.None, CultureInfo.InvariantCulture);
            if (values.Length > 5)
            {
                idle = checked(idle + ulong.Parse(values[5], NumberStyles.None, CultureInfo.InvariantCulture));
            }

            return new CpuTimes(idle, total);
        }

        if (OperatingSystem.IsWindows())
        {
            if (!GetSystemTimes(out var idle, out var kernel, out var user))
            {
                throw new Win32Exception(Marshal.GetLastWin32Error());
            }

            return new CpuTimes(idle.ToUInt64(), checked(kernel.ToUInt64() + user.ToUInt64()));
        }

        throw new PlatformNotSupportedException("CPU load sampling is supported on Linux and Windows.");
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetSystemTimes(out FileTime idleTime, out FileTime kernelTime, out FileTime userTime);

    [StructLayout(LayoutKind.Sequential)]
    private struct FileTime
    {
        public uint Low;
        public uint High;

        public readonly ulong ToUInt64() => ((ulong)High << 32) | Low;
    }

    private readonly record struct CpuTimes(ulong Idle, ulong Total);
}
