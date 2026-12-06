using System;
using System.Runtime.InteropServices;

namespace VolumeWheel.Audio
{
    /// <summary>Reads and changes the master volume of the default playback device.</summary>
    internal static class SystemVolume
    {
        const int eRender = 0;
        const int eConsole = 0;
        const int CLSCTX_ALL = 23;

        static IMMDeviceEnumerator enumerator;

        /// <summary>
        /// The default device is looked up on every call, so a change of output
        /// (headphones plugged in, new default device…) is picked up immediately.
        /// </summary>
        static IAudioEndpointVolume OpenEndpoint()
        {
            if (enumerator == null) enumerator = (IMMDeviceEnumerator)new MMDeviceEnumeratorComObject();
            IMMDevice device = enumerator.GetDefaultAudioEndpoint(eRender, eConsole);
            try
            {
                Guid iid = typeof(IAudioEndpointVolume).GUID;
                return (IAudioEndpointVolume)device.Activate(ref iid, CLSCTX_ALL, IntPtr.Zero);
            }
            finally
            {
                Marshal.ReleaseComObject(device);
            }
        }

        /// <summary>Gets the volume in percent (0-100). Returns false when there is no audio device.</summary>
        public static bool TryGetState(out int percent, out bool muted)
        {
            percent = 0;
            muted = false;
            IAudioEndpointVolume endpoint = null;
            try
            {
                endpoint = OpenEndpoint();
                muted = endpoint.GetMute();
                percent = (int)Math.Round(endpoint.GetMasterVolumeLevelScalar() * 100f);
                return true;
            }
            catch
            {
                return false;
            }
            finally
            {
                if (endpoint != null) Marshal.ReleaseComObject(endpoint);
            }
        }

        /// <summary>Changes the volume by <paramref name="deltaPercent"/> points. Raising the volume also unmutes.</summary>
        public static void Change(int deltaPercent)
        {
            if (deltaPercent == 0) return;
            IAudioEndpointVolume endpoint = null;
            try
            {
                endpoint = OpenEndpoint();
                Guid context = Guid.Empty;
                int current = (int)Math.Round(endpoint.GetMasterVolumeLevelScalar() * 100f);
                int target = Clamp(current + deltaPercent);
                if (deltaPercent > 0 && endpoint.GetMute()) endpoint.SetMute(false, ref context);
                endpoint.SetMasterVolumeLevelScalar(target / 100f, ref context);
            }
            catch
            {
                // No device, device being switched… nothing useful to do.
            }
            finally
            {
                if (endpoint != null) Marshal.ReleaseComObject(endpoint);
            }
        }

        internal static int Clamp(int percent) => Math.Max(0, Math.Min(100, percent));
    }
}
