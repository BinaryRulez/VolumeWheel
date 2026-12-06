using System;
using System.Runtime.InteropServices;

namespace VolumeWheel.Audio
{
    // Minimal Windows Core Audio (MMDevice API) interop.
    // Methods we never call are kept as placeholders: only their position in the vtable matters.

    [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IAudioEndpointVolume
    {
        void _RegisterControlChangeNotify();
        void _UnregisterControlChangeNotify();
        void _GetChannelCount();
        void _SetMasterVolumeLevel();
        void SetMasterVolumeLevelScalar(float level, ref Guid eventContext);
        void _GetMasterVolumeLevel();
        float GetMasterVolumeLevelScalar();
        void _SetChannelVolumeLevel();
        void _SetChannelVolumeLevelScalar();
        void _GetChannelVolumeLevel();
        void _GetChannelVolumeLevelScalar();
        void SetMute([MarshalAs(UnmanagedType.Bool)] bool mute, ref Guid eventContext);
        [return: MarshalAs(UnmanagedType.Bool)] bool GetMute();
    }

    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IMMDevice
    {
        [return: MarshalAs(UnmanagedType.IUnknown)]
        object Activate(ref Guid iid, int clsCtx, IntPtr activationParams);
    }

    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IMMDeviceEnumerator
    {
        void _EnumAudioEndpoints();
        IMMDevice GetDefaultAudioEndpoint(int dataFlow, int role);
    }

    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    internal class MMDeviceEnumeratorComObject
    {
    }
}
