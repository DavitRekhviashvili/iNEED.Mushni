using System.ComponentModel;
using System.Globalization;
using System.Runtime.InteropServices;
using iNEED.Mushni.ApplicationService.Memories;

namespace iNEED.Mushni.Infrastructure;

public class MemoryService : IMemoryService
{
    public async Task<int> GetMemoryLoadAsync()
    {
        ulong totalMemory;
        ulong availableMemory;

        if (OperatingSystem.IsLinux())
        {
            (totalMemory, availableMemory) = await ReadLinuxMemoryAsync();
        }
        else if (OperatingSystem.IsWindows())
        {
            var status = new MemoryStatusEx
            {
                Length = (uint)Marshal.SizeOf<MemoryStatusEx>()
            };

            if (!GlobalMemoryStatusEx(ref status))
            {
                throw new Win32Exception(Marshal.GetLastWin32Error());
            }

            totalMemory = status.TotalPhysical;
            availableMemory = status.AvailablePhysical;
        }
        else
        {
            throw new PlatformNotSupportedException("Memory load sampling is supported on Linux and Windows.");
        }

        if (totalMemory == 0 || availableMemory > totalMemory)
        {
            throw new InvalidDataException("The system returned invalid physical memory counters.");
        }

        var usedMemory = totalMemory - availableMemory;
        return (int)Math.Round(usedMemory * 100d / totalMemory, MidpointRounding.AwayFromZero);
    }

    private static async Task<(ulong Total, ulong Available)> ReadLinuxMemoryAsync()
    {
        var contents = await File.ReadAllTextAsync("/proc/meminfo");
        ulong? totalMemory = null;
        ulong? availableMemory = null;

        foreach (var line in contents.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            var separator = line.IndexOf(':');
            if (separator < 0)
            {
                continue;
            }

            var name = line[..separator];
            if (name is not ("MemTotal" or "MemAvailable"))
            {
                continue;
            }

            var valueParts = line[(separator + 1)..].Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (valueParts.Length < 2 ||
                !ulong.TryParse(valueParts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var value) ||
                !string.Equals(valueParts[1], "kB", StringComparison.Ordinal))
            {
                throw new InvalidDataException($"The {name} value in /proc/meminfo is invalid.");
            }

            var bytes = checked(value * 1024);
            if (name == "MemTotal")
            {
                totalMemory = bytes;
            }
            else
            {
                availableMemory = bytes;
            }
        }

        if (totalMemory is null || availableMemory is null)
        {
            throw new InvalidDataException("MemTotal and MemAvailable were not found in /proc/meminfo.");
        }

        return (totalMemory.Value, availableMemory.Value);
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalMemoryStatusEx(ref MemoryStatusEx buffer);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private struct MemoryStatusEx
    {
        public uint Length;
        public uint MemoryLoad;
        public ulong TotalPhysical;
        public ulong AvailablePhysical;
        public ulong TotalPageFile;
        public ulong AvailablePageFile;
        public ulong TotalVirtual;
        public ulong AvailableVirtual;
        public ulong AvailableExtendedVirtual;
    }
}
