// Only what Acumatica's memory guard asks for: how much memory there is. Inside a container the container's limit counts.
using System; using System.IO; using System.Linq;
[assembly: System.Reflection.AssemblyVersion("10.0.0.0")]
namespace Microsoft.VisualBasic.Devices { public class ComputerInfo {
    static ulong Info(string k) { return ulong.Parse(File.ReadLines("/proc/meminfo").First(l => l.StartsWith(k)).Split(new[]{' '}, StringSplitOptions.RemoveEmptyEntries)[1]) * 1024; }
    static ulong Group(string f, ulong other) { ulong v; try { return ulong.TryParse(File.ReadAllText("/sys/fs/cgroup/" + f).Trim(), out v) ? v : other; } catch (IOException) { return other; } }
    public ulong TotalPhysicalMemory { get { return Math.Min(Info("MemTotal:"), Group("memory.max", ulong.MaxValue)); } }
    public ulong AvailablePhysicalMemory { get { ulong t = TotalPhysicalMemory, u = Group("memory.current", 0); return Math.Min(Info("MemAvailable:"), t > u ? t - u : 0); } }
} }
