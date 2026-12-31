using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace MemoryManager
{
    public class AppGroupEntry
    {
        public string AppName { get; set; }
        public int ProcessCount { get; set; }
        public List<IntPtr> Windows { get; set; }
        public long PrivateBytes { get; set; }
        public long WorkingSetBytes { get; set; }
        public bool IsForeground { get; set; }
        public bool HasVisibleWindow { get; set; }
        public bool HasAudioSession { get; set; }
        public bool IsPlayingAudio { get; set; }
        public bool IsProtected { get; set; }
        public bool IsWhitelisted { get; set; }
        public bool AutoCloseEligible { get; set; }
        public TimeSpan IdleDuration { get; set; }
        public string Status { get; set; }

        public AppGroupEntry()
        {
            Windows = new List<IntPtr>();
            Status = "Background";
        }
    }

    public class SystemMetrics
    {
        public ulong TotalRamBytes { get; set; }
        public ulong AvailableRamBytes { get; set; }
        public ulong UsedRamBytes { get; set; }
        public uint RamLoadPct { get; set; }
        public ulong TotalVirtualBytes { get; set; }
        public ulong AvailableVirtualBytes { get; set; }
        public ulong UsedVirtualBytes { get; set; }
        public uint VirtualLoadPct { get; set; }
        public double CpuPct { get; set; }
    }

    public class ProcessMonitor
    {
        private readonly AudioMonitor _audio = new AudioMonitor();
        private readonly Dictionary<string, DateTime> _lastActiveTime = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, DateTime> _lastCloseAttempt = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);
        private readonly int _selfPid = Process.GetCurrentProcess().Id;

        private ulong _prevIdle, _prevKernel, _prevUser;
        private bool _hasPrevCpu;

        private static readonly HashSet<string> ProtectedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "system", "idle", "registry", "smss", "csrss", "wininit", "services", "lsass",
            "winlogon", "svchost", "dwm", "fontdrvhost", "explorer", "sihost", "ctfmon",
            "taskhostw", "searchhost", "startmenuexperiencehost", "shellexperiencehost",
            "runtimebroker", "applicationframehost", "msmpeng", "nissrv", "securityhealthservice",
            "securityhealthsystray", "smartscreen", "conhost", "dllhost", "audiodg", "spoolsv",
            "memory compression", "lsaiso", "wudfhost", "memorymanager", "taskmgr",
            "windowsterminal", "powershell", "cmd",
            // GPU / system overlays & hardware services (should never be auto-closed)
            "nvidia overlay", "nvidia share", "nvidia web helper", "nvcontainer", "nvsphelper64",
            "nvoawrappercache", "nvdisplay.container", "gameoverlayui", "translucenttb",
            "awcc", "awcc.service", "awcc.background.server", "occontrol.service", "xtuservice",
            "textinputhost", "systemsettings", "crossdeviceresume"
        };

        public SystemMetrics ReadSystemMetrics()
        {
            var m = new SystemMetrics();
            var mem = new NativeMethods.MEMORYSTATUSEX();
            if (NativeMethods.GlobalMemoryStatusEx(mem))
            {
                m.TotalRamBytes = mem.ullTotalPhys;
                m.AvailableRamBytes = mem.ullAvailPhys;
                m.UsedRamBytes = mem.ullTotalPhys - mem.ullAvailPhys;
                m.RamLoadPct = mem.dwMemoryLoad;

                m.TotalVirtualBytes = mem.ullTotalPageFile;
                m.AvailableVirtualBytes = mem.ullAvailPageFile;
                m.UsedVirtualBytes = mem.ullTotalPageFile > mem.ullAvailPageFile ? (mem.ullTotalPageFile - mem.ullAvailPageFile) : 0;
                m.VirtualLoadPct = mem.ullTotalPageFile > 0
                    ? (uint)Math.Min(100UL, (m.UsedVirtualBytes * 100UL) / mem.ullTotalPageFile)
                    : 0;
            }

            NativeMethods.FILETIME idleFt, kernelFt, userFt;
            if (NativeMethods.GetSystemTimes(out idleFt, out kernelFt, out userFt))
            {
                ulong idle = idleFt.ToUInt64();
                ulong kernel = kernelFt.ToUInt64();
                ulong user = userFt.ToUInt64();
                if (_hasPrevCpu)
                {
                    ulong idleDiff = idle - _prevIdle;
                    ulong totalDiff = (kernel - _prevKernel) + (user - _prevUser);
                    if (totalDiff > 0)
                        m.CpuPct = Math.Max(0.0, Math.Min(100.0, (1.0 - ((double)idleDiff / totalDiff)) * 100.0));
                }
                _prevIdle = idle; _prevKernel = kernel; _prevUser = user; _hasPrevCpu = true;
            }
            return m;
        }

        public List<AppGroupEntry> Refresh(AppSettings settings)
        {
            DateTime now = DateTime.UtcNow;
            uint fgPid = NativeMethods.GetForegroundPid();
            var windowsByPid = NativeMethods.GetVisibleWindowsByPid();
            var audioByPid = _audio.Snapshot();
            string winDir = Environment.GetFolderPath(Environment.SpecialFolder.Windows).ToLowerInvariant();

            var groups = new Dictionary<string, AppGroupEntry>(StringComparer.OrdinalIgnoreCase);
            Process[] procs = Process.GetProcesses();

            for (int i = 0; i < procs.Length; i++)
            {
                Process p = procs[i];
                try
                {
                    int pid = p.Id;
                    if (pid <= 4) continue;
                    string name = p.ProcessName;
                    if (string.IsNullOrEmpty(name)) continue;

                    AppGroupEntry entry;
                    if (!groups.TryGetValue(name, out entry))
                    {
                        entry = new AppGroupEntry { AppName = name };
                        groups[name] = entry;
                    }
                    entry.ProcessCount++;
                    try { entry.PrivateBytes += p.PrivateMemorySize64; } catch { }
                    try { entry.WorkingSetBytes += p.WorkingSet64; } catch { }

                    if (pid == _selfPid || ProtectedNames.Contains(name)) entry.IsProtected = true;
                    if (!entry.IsProtected)
                    {
                        try
                        {
                            string path = p.MainModule.FileName;
                            if (!string.IsNullOrEmpty(path) && path.ToLowerInvariant().StartsWith(winDir))
                                entry.IsProtected = true;
                        }
                        catch { }
                    }

                    if ((uint)pid == fgPid) entry.IsForeground = true;

                    List<IntPtr> hwnds;
                    if (windowsByPid.TryGetValue((uint)pid, out hwnds) && hwnds.Count > 0)
                    {
                        entry.HasVisibleWindow = true;
                        entry.Windows.AddRange(hwnds);
                    }

                    AudioInfo ai;
                    if (audioByPid.TryGetValue((uint)pid, out ai))
                    {
                        if (ai.HasSession) entry.HasAudioSession = true;
                        if (ai.IsPlaying) entry.IsPlayingAudio = true;
                    }
                }
                catch { }
                finally { p.Dispose(); }
            }

            var list = new List<AppGroupEntry>();
            TimeSpan threshold = TimeSpan.FromMinutes(settings.IdleMinutes);
            long minRamBytes = (long)settings.MinRamMb * 1024L * 1024L;

            foreach (AppGroupEntry entry in groups.Values)
            {
                if (!entry.HasVisibleWindow && !entry.HasAudioSession && entry.PrivateBytes < 30L * 1024L * 1024L)
                    continue;

                entry.IsWhitelisted = settings.Whitelist.Contains(entry.AppName);
                DateTime lastActive;
                if (!_lastActiveTime.TryGetValue(entry.AppName, out lastActive))
                {
                    lastActive = now;
                    _lastActiveTime[entry.AppName] = now;
                }
                if (entry.IsForeground || entry.IsPlayingAudio)
                {
                    lastActive = now;
                    _lastActiveTime[entry.AppName] = now;
                }
                entry.IdleDuration = now - lastActive;

                if (entry.IsProtected) entry.Status = "Protected";
                else if (entry.IsWhitelisted) entry.Status = "Whitelisted";
                else if (entry.IsPlayingAudio) entry.Status = "Playing";
                else if (entry.IsForeground) entry.Status = "Active";
                else if (entry.HasVisibleWindow && entry.IdleDuration >= threshold && entry.PrivateBytes >= minRamBytes)
                {
                    entry.Status = "Idle Ready";
                    if (settings.AutoCloseEnabled) entry.AutoCloseEligible = true;
                }
                else entry.Status = entry.HasVisibleWindow ? "Idle" : "Background";

                list.Add(entry);
            }

            var stale = new List<string>();
            foreach (string k in _lastActiveTime.Keys)
                if (!groups.ContainsKey(k)) stale.Add(k);
            foreach (string k in stale) _lastActiveTime.Remove(k);

            list.Sort(delegate(AppGroupEntry a, AppGroupEntry b) { return b.PrivateBytes.CompareTo(a.PrivateBytes); });
            return list;
        }

        public bool CanAttemptAutoClose(string appName)
        {
            DateTime last;
            if (_lastCloseAttempt.TryGetValue(appName, out last))
                return (DateTime.UtcNow - last).TotalMinutes >= 2;
            return true;
        }

        public int RequestGracefulClose(AppGroupEntry entry)
        {
            if (entry.IsProtected) return 0;
            _lastCloseAttempt[entry.AppName] = DateTime.UtcNow;
            int sent = 0;
            foreach (IntPtr hwnd in entry.Windows)
                if (NativeMethods.PostMessage(hwnd, NativeMethods.WM_CLOSE, IntPtr.Zero, IntPtr.Zero)) sent++;
            return sent;
        }

        public int ForceCloseBackgroundApp(AppGroupEntry entry)
        {
            if (entry.IsProtected) return 0;
            _lastCloseAttempt[entry.AppName] = DateTime.UtcNow;
            int killed = 0;
            Process[] procs = Process.GetProcessesByName(entry.AppName);
            for (int i = 0; i < procs.Length; i++)
            {
                try
                {
                    if (procs[i].Id != _selfPid)
                    {
                        procs[i].Kill();
                        killed++;
                    }
                }
                catch { }
                finally { procs[i].Dispose(); }
            }
            return killed;
        }
    }
}
