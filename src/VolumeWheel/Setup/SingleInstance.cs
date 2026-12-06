using System;
using System.Diagnostics;
using System.Threading;

namespace VolumeWheel.Setup
{
    /// <summary>Talks to the running instance of the tray app through named kernel objects.</summary>
    internal static class SingleInstance
    {
        public static bool TryAcquire(Mutex mutex, int timeoutMilliseconds)
        {
            try { return mutex.WaitOne(timeoutMilliseconds); }
            catch (AbandonedMutexException) { return true; } // previous owner crashed: the mutex is ours now
        }

        public static EventWaitHandle CreateEvent(string name) =>
            new EventWaitHandle(false, EventResetMode.AutoReset, name);

        /// <summary>Sets a named event created by the running instance. Returns false if it does not exist.</summary>
        public static bool Signal(string name)
        {
            EventWaitHandle handle;
            if (!EventWaitHandle.TryOpenExisting(name, out handle)) return false;
            using (handle) handle.Set();
            return true;
        }

        /// <summary>
        /// Asks the running tray app (if any) to close and waits until it has.
        /// An old PowerShell version, which does not listen to the exit event, is stopped.
        /// Returns false if an instance is still running after <paramref name="timeout"/>.
        /// </summary>
        public static bool StopRunningInstance(TimeSpan timeout)
        {
            using (var mutex = new Mutex(false, AppInfo.MutexName))
            {
                var clock = Stopwatch.StartNew();
                bool legacyStopped = false;
                while (true)
                {
                    if (TryAcquire(mutex, 0))
                    {
                        mutex.ReleaseMutex();
                        return true;
                    }
                    if (clock.Elapsed > timeout) return false;
                    if (!Signal(AppInfo.ExitEventName) && !legacyStopped)
                    {
                        // The mutex is held but nobody listens: an old script version.
                        LegacyScripts.StopAll();
                        legacyStopped = true;
                    }
                    if (TryAcquire(mutex, 250))
                    {
                        mutex.ReleaseMutex();
                        return true;
                    }
                }
            }
        }
    }
}
