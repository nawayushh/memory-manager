using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace MemoryManager
{
    public class AudioInfo
    {
        public bool HasSession { get; set; }
        public bool IsPlaying { get; set; }
        public float PeakValue { get; set; }
    }

    public class AudioMonitor
    {
        private const float PeakThreshold = 0.0005f;
        private readonly TimeSpan _holdDuration = TimeSpan.FromSeconds(10);
        private readonly Dictionary<uint, DateTime> _lastPeakTime = new Dictionary<uint, DateTime>();

        [ComImport]
        [Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
        private class MMDeviceEnumerator { }

        private enum EDataFlow { eRender = 0 }
        private enum ERole { eMultimedia = 1 }
        private enum AudioSessionState { Inactive = 0, Active = 1, Expired = 2 }

        [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDeviceEnumerator
        {
            int NotImpl1();
            [PreserveSig]
            int GetDefaultAudioEndpoint(EDataFlow dataFlow, ERole role, out IMMDevice ppDevice);
        }

        [Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDevice
        {
            [PreserveSig]
            int Activate(ref Guid iid, int dwClsCtx, IntPtr pActivationParams, [MarshalAs(UnmanagedType.IUnknown)] out object ppInterface);
        }

        [Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioSessionManager2
        {
            int NotImpl1();
            int NotImpl2();
            [PreserveSig]
            int GetSessionEnumerator(out IAudioSessionEnumerator SessionEnum);
        }

        [Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioSessionEnumerator
        {
            [PreserveSig]
            int GetCount(out int SessionCount);
            [PreserveSig]
            int GetSession(int SessionCount, out IAudioSessionControl2 Session);
        }

        [Guid("bfb7ff88-7239-4fc9-8fa2-07c950be9c6d"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioSessionControl2
        {
            [PreserveSig]
            int GetState(out AudioSessionState pRetVal);
            int NotImpl1(); int NotImpl2(); int NotImpl3(); int NotImpl4(); int NotImpl5();
            int NotImpl6(); int NotImpl7(); int NotImpl8(); int NotImpl9(); int NotImpl10(); int NotImpl11();
            [PreserveSig]
            int GetProcessId(out uint pRetVal);
        }

        [Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioMeterInformation
        {
            [PreserveSig]
            int GetPeakValue(out float pfPeak);
        }

        public Dictionary<uint, AudioInfo> Snapshot()
        {
            var result = new Dictionary<uint, AudioInfo>();
            DateTime now = DateTime.UtcNow;

            object enumeratorObj = null;
            IMMDevice device = null;
            object sessionManagerObj = null;
            IAudioSessionEnumerator sessionEnum = null;

            try
            {
                enumeratorObj = new MMDeviceEnumerator();
                if (((IMMDeviceEnumerator)enumeratorObj).GetDefaultAudioEndpoint(EDataFlow.eRender, ERole.eMultimedia, out device) != 0 || device == null)
                    return result;

                Guid iid = typeof(IAudioSessionManager2).GUID;
                if (device.Activate(ref iid, 1, IntPtr.Zero, out sessionManagerObj) != 0 || sessionManagerObj == null)
                    return result;

                if (((IAudioSessionManager2)sessionManagerObj).GetSessionEnumerator(out sessionEnum) != 0 || sessionEnum == null)
                    return result;

                int count;
                if (sessionEnum.GetCount(out count) != 0) return result;

                for (int i = 0; i < count; i++)
                {
                    IAudioSessionControl2 control = null;
                    try
                    {
                        if (sessionEnum.GetSession(i, out control) != 0 || control == null) continue;
                        uint pid;
                        if (control.GetProcessId(out pid) != 0 || pid == 0) continue;

                        AudioSessionState state;
                        control.GetState(out state);

                        float peak = 0f;
                        IAudioMeterInformation meter = control as IAudioMeterInformation;
                        if (meter != null) meter.GetPeakValue(out peak);

                        if (state == AudioSessionState.Active && peak > PeakThreshold)
                            _lastPeakTime[pid] = now;

                        DateTime lastPeak;
                        bool playing = _lastPeakTime.TryGetValue(pid, out lastPeak) && (now - lastPeak) <= _holdDuration;

                        AudioInfo info;
                        if (!result.TryGetValue(pid, out info))
                        {
                            info = new AudioInfo();
                            result[pid] = info;
                        }
                        info.HasSession = true;
                        if (playing) info.IsPlaying = true;
                        if (peak > info.PeakValue) info.PeakValue = peak;
                    }
                    catch { }
                    finally
                    {
                        if (control != null) Marshal.ReleaseComObject(control);
                    }
                }
            }
            catch { }
            finally
            {
                if (sessionEnum != null) Marshal.ReleaseComObject(sessionEnum);
                if (sessionManagerObj != null) Marshal.ReleaseComObject(sessionManagerObj);
                if (device != null) Marshal.ReleaseComObject(device);
                if (enumeratorObj != null) Marshal.ReleaseComObject(enumeratorObj);
            }

            return result;
        }
    }
}
