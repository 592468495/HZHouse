using System;
using System.Runtime.InteropServices;

namespace HZHouse
{
    // 本机主音量控制（Core Audio：IMMDeviceEnumerator → IMMDevice → IAudioEndpointVolume）。
    // 用于控制中心里的音量条：虚拟桌面的声音是经 RDP 音频重定向到本机播放的，调本机主音量即可。
    internal static class SystemVolume
    {
        [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
        private class MMDeviceEnumeratorComObject { }

        [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDeviceEnumerator
        {
            [PreserveSig] int EnumAudioEndpoints(int dataFlow, int stateMask, out IntPtr devices);
            [PreserveSig] int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice device);
            [PreserveSig] int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id, out IMMDevice device);
            [PreserveSig] int RegisterEndpointNotificationCallback(IntPtr client);
            [PreserveSig] int UnregisterEndpointNotificationCallback(IntPtr client);
        }

        [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDevice
        {
            [PreserveSig] int Activate(ref Guid iid, int clsCtx, IntPtr activationParams, out IntPtr iface);
            [PreserveSig] int OpenPropertyStore(int access, out IntPtr properties);
            [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
            [PreserveSig] int GetState(out int state);
        }

        [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioEndpointVolume
        {
            [PreserveSig] int RegisterControlChangeNotify(IntPtr notify);
            [PreserveSig] int UnregisterControlChangeNotify(IntPtr notify);
            [PreserveSig] int GetChannelCount(out uint count);
            [PreserveSig] int SetMasterVolumeLevel(float levelDb, ref Guid ctx);
            [PreserveSig] int SetMasterVolumeLevelScalar(float level, ref Guid ctx);
            [PreserveSig] int GetMasterVolumeLevel(out float levelDb);
            [PreserveSig] int GetMasterVolumeLevelScalar(out float level);
            [PreserveSig] int SetChannelVolumeLevel(uint channel, float levelDb, ref Guid ctx);
            [PreserveSig] int SetChannelVolumeLevelScalar(uint channel, float level, ref Guid ctx);
            [PreserveSig] int GetChannelVolumeLevel(uint channel, out float levelDb);
            [PreserveSig] int GetChannelVolumeLevelScalar(uint channel, out float level);
            [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool mute, ref Guid ctx);
            [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool mute);
            [PreserveSig] int GetVolumeStepInfo(out uint step, out uint stepCount);
            [PreserveSig] int VolumeStepUp(ref Guid ctx);
            [PreserveSig] int VolumeStepDown(ref Guid ctx);
            [PreserveSig] int QueryHardwareSupport(out uint mask);
            [PreserveSig] int GetVolumeRange(out float minDb, out float maxDb, out float stepDb);
        }

        private static IAudioEndpointVolume _vol;
        private static bool _failed;

        private static IAudioEndpointVolume Vol()
        {
            if (_vol != null || _failed) return _vol;
            try
            {
                IMMDeviceEnumerator en = (IMMDeviceEnumerator)new MMDeviceEnumeratorComObject();
                IMMDevice dev;
                int hr = en.GetDefaultAudioEndpoint(0, 0, out dev); // eRender, eConsole
                if (hr != 0 || dev == null) { _failed = true; return null; }
                Guid iid = new Guid("5CDF2C82-841E-4546-9722-0CF74078229A");
                IntPtr p;
                hr = dev.Activate(ref iid, 23, IntPtr.Zero, out p); // CLSCTX_ALL
                if (hr != 0 || p == IntPtr.Zero) { _failed = true; return null; }
                object o = Marshal.GetObjectForIUnknown(p);
                Marshal.Release(p);
                _vol = o as IAudioEndpointVolume;
                if (_vol == null) _failed = true;
            }
            catch
            {
                _failed = true;
                _vol = null;
            }
            return _vol;
        }

        public static bool Available { get { return Vol() != null; } }

        public static float GetVolume()
        {
            IAudioEndpointVolume v = Vol();
            if (v == null) return 0f;
            try
            {
                float f;
                if (v.GetMasterVolumeLevelScalar(out f) == 0) return f < 0f ? 0f : (f > 1f ? 1f : f);
            }
            catch { }
            return 0f;
        }

        // 本机默认播放设备（eConsole / eMultimedia 作为“默认设备”与“默认通信设备”可能不同）
        private static IAudioEndpointVolume EndpointForRole(int role)
        {
            try
            {
                IMMDeviceEnumerator en = (IMMDeviceEnumerator)new MMDeviceEnumeratorComObject();
                IMMDevice dev;
                int hr = en.GetDefaultAudioEndpoint(0, role, out dev);
                if (hr != 0 || dev == null) return null;
                Guid iid = new Guid("5CDF2C82-841E-4546-9722-0CF74078229A");
                IntPtr p;
                hr = dev.Activate(ref iid, 23, IntPtr.Zero, out p);
                if (hr != 0 || p == IntPtr.Zero) return null;
                object o = Marshal.GetObjectForIUnknown(p);
                Marshal.Release(p);
                return o as IAudioEndpointVolume;
            }
            catch { return null; }
        }

        public static void SetVolume(float level)
        {
            if (level < 0f) level = 0f;
            if (level > 1f) level = 1f;
            try
            {
                Guid g = Guid.Empty;
                for (int role = 0; role <= 2; role++)
                {
                    IAudioEndpointVolume v = EndpointForRole(role);
                    if (v == null) continue;
                    v.SetMasterVolumeLevelScalar(level, ref g);
                }
            }
            catch { }
        }

        public static bool IsMuted()
        {
            IAudioEndpointVolume v = Vol();
            if (v == null) return false;
            try
            {
                bool m;
                return v.GetMute(out m) == 0 && m;
            }
            catch { return false; }
        }

        public static void SetMuted(bool mute)
        {
            try
            {
                Guid g = Guid.Empty;
                for (int role = 0; role <= 2; role++)
                {
                    IAudioEndpointVolume v = EndpointForRole(role);
                    if (v == null) continue;
                    v.SetMute(mute, ref g);
                }
            }
            catch { }
        }
    }
}
