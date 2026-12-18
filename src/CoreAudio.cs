using System;
using System.Runtime.InteropServices;

namespace LunaShell
{
    internal enum AudioDataFlow { Render = 0, Capture = 1 }

    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    internal class MMDeviceEnumerator { }

    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IMMDeviceEnumerator
    {
        [PreserveSig] int EnumAudioEndpoints(int dataFlow, uint stateMask, out IntPtr devices);
        [PreserveSig] int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice endpoint);
        [PreserveSig] int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id, out IMMDevice device);
        [PreserveSig] int RegisterEndpointNotificationCallback(IntPtr client);
        [PreserveSig] int UnregisterEndpointNotificationCallback(IntPtr client);
    }

    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IMMDevice
    {
        [PreserveSig] int Activate(ref Guid iid, uint clsCtx, IntPtr activationParams, [MarshalAs(UnmanagedType.IUnknown)] out object iface);
        [PreserveSig] int OpenPropertyStore(uint access, out IPropertyStore properties);
        [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
        [PreserveSig] int GetState(out uint state);
    }

    [ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IPropertyStore
    {
        [PreserveSig] int GetCount(out uint count);
        [PreserveSig] int GetAt(uint index, out PROPERTYKEY key);
        [PreserveSig] int GetValue(ref PROPERTYKEY key, out PROPVARIANT value);
        [PreserveSig] int SetValue(ref PROPERTYKEY key, ref PROPVARIANT value);
        [PreserveSig] int Commit();
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct PROPERTYKEY { public Guid fmtid; public uint pid; }

    [StructLayout(LayoutKind.Explicit, Size = 24)]
    internal struct PROPVARIANT
    {
        [FieldOffset(0)] public ushort vt;
        [FieldOffset(8)] public IntPtr ptr;
    }

    [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IAudioEndpointVolume
    {
        [PreserveSig] int RegisterControlChangeNotify(IntPtr notify);
        [PreserveSig] int UnregisterControlChangeNotify(IntPtr notify);
        [PreserveSig] int GetChannelCount(out uint count);
        [PreserveSig] int SetMasterVolumeLevel(float level, Guid eventContext);
        [PreserveSig] int SetMasterVolumeLevelScalar(float level, Guid eventContext);
        [PreserveSig] int GetMasterVolumeLevel(out float level);
        [PreserveSig] int GetMasterVolumeLevelScalar(out float level);
        [PreserveSig] int SetChannelVolumeLevel(uint channel, float level, Guid eventContext);
        [PreserveSig] int SetChannelVolumeLevelScalar(uint channel, float level, Guid eventContext);
        [PreserveSig] int GetChannelVolumeLevel(uint channel, out float level);
        [PreserveSig] int GetChannelVolumeLevelScalar(uint channel, out float level);
        [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool mute, Guid eventContext);
        [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool mute);
        [PreserveSig] int GetVolumeStepInfo(out uint step, out uint stepCount);
        [PreserveSig] int VolumeStepUp(Guid eventContext);
        [PreserveSig] int VolumeStepDown(Guid eventContext);
        [PreserveSig] int QueryHardwareSupport(out uint hardwareSupportMask);
        [PreserveSig] int GetVolumeRange(out float min, out float max, out float increment);
    }

    /// <summary>
    /// Read/adjust only the Windows default playback endpoint volume/mute through the
    /// documented Core Audio API. No drivers, services, policies or other apps are touched.
    /// </summary>
    internal sealed class AudioDeviceSession : IDisposable
    {
        [DllImport("ole32.dll")]
        private static extern int PropVariantClear(ref PROPVARIANT value);

        private IMMDeviceEnumerator enumerator;
        private IMMDevice device;
        private IAudioEndpointVolume volume;
        public readonly AudioDataFlow Flow;
        public string Name { get; private set; }
        public bool Exists { get { return device != null; } }
        public bool HasVolume { get { return volume != null; } }

        public AudioDeviceSession(AudioDataFlow flow)
        {
            Flow = flow;
            Name = string.Empty;
            try
            {
                enumerator = (IMMDeviceEnumerator)(new MMDeviceEnumerator());
                IMMDevice found;
                int hr = enumerator.GetDefaultAudioEndpoint((int)flow, 0, out found);
                if (hr == 0 && found != null)
                {
                    device = found;
                    string friendly = GetFriendlyName(device);
                    Name = string.IsNullOrEmpty(friendly) ? (flow == AudioDataFlow.Render ? "默认播放设备" : "默认录音设备") : friendly;
                    if (flow == AudioDataFlow.Render)
                    {
                        Guid iid = typeof(IAudioEndpointVolume).GUID;
                        object obj;
                        hr = device.Activate(ref iid, 23, IntPtr.Zero, out obj);
                        if (hr == 0 && obj != null) volume = (IAudioEndpointVolume)obj;
                    }
                }
            }
            catch { }
            if (string.IsNullOrEmpty(Name))
                Name = flow == AudioDataFlow.Render ? "未检测到可用的播放设备" : "未检测到可用的录音设备";
        }

        private static string GetFriendlyName(IMMDevice dev)
        {
            IPropertyStore store = null;
            PROPVARIANT value = new PROPVARIANT();
            try
            {
                if (dev.OpenPropertyStore(0, out store) != 0 || store == null) return null;
                PROPERTYKEY key = new PROPERTYKEY();
                key.fmtid = new Guid("a45c254e-df1c-4efd-8020-67d146a850e0");
                key.pid = 14;
                if (store.GetValue(ref key, out value) != 0) return null;
                if (value.vt == 31 && value.ptr != IntPtr.Zero) return Marshal.PtrToStringUni(value.ptr);
                return null;
            }
            catch { return null; }
            finally
            {
                try { PropVariantClear(ref value); } catch { }
                if (store != null) { try { Marshal.ReleaseComObject(store); } catch { } }
            }
        }

        public bool TryGetVolume(out float level)
        {
            level = 0f;
            if (volume == null) return false;
            try { return volume.GetMasterVolumeLevelScalar(out level) == 0; }
            catch { return false; }
        }

        public bool TrySetVolume(float level)
        {
            if (volume == null) return false;
            try
            {
                if (level < 0f) level = 0f; else if (level > 1f) level = 1f;
                return volume.SetMasterVolumeLevelScalar(level, Guid.Empty) == 0;
            }
            catch { return false; }
        }

        public bool TryGetMute(out bool mute)
        {
            mute = false;
            if (volume == null) return false;
            try { return volume.GetMute(out mute) == 0; }
            catch { return false; }
        }

        public bool TrySetMute(bool mute)
        {
            if (volume == null) return false;
            try { return volume.SetMute(mute, Guid.Empty) == 0; }
            catch { return false; }
        }

        public void Dispose()
        {
            try { if (volume != null) Marshal.FinalReleaseComObject(volume); } catch { }
            try { if (device != null) Marshal.FinalReleaseComObject(device); } catch { }
            try { if (enumerator != null) Marshal.FinalReleaseComObject(enumerator); } catch { }
            volume = null; device = null; enumerator = null;
        }
    }
}
