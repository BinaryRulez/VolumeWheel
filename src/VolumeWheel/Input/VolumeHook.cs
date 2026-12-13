using System;
using System.Runtime.InteropServices;
using VolumeWheel.Native;
using static VolumeWheel.Native.NativeMethods;

namespace VolumeWheel.Input
{
    /// <summary>
    /// Global low-level mouse hook: while the trigger is held, the mouse wheel changes the volume.
    ///
    /// Mouse-button triggers are tricky because the press must not reach applications if it turns out
    /// to be a volume gesture (otherwise releasing the right button would open a context menu, a middle
    /// click would open a tab…). So the press is held back until we know what it is:
    /// <list type="bullet">
    /// <item>wheel turned → volume gesture: press and release are swallowed;</item>
    /// <item>released without wheel → plain click: the click is replayed;</item>
    /// <item>moved more than <see cref="DragThreshold"/> px → drag: the press is replayed where it happened.</item>
    /// </list>
    /// Keyboard triggers (Alt, Shift) only need the key state when the wheel turns.
    /// </summary>
    internal sealed class VolumeHook : IDisposable
    {
        const int DragThreshold = 10;
        const int WheelDelta = 120;
        const byte VK_MASK = 0xE8; // unassigned key, sent so that releasing Alt does not open the window menu bar

        /// <summary>Marks the input we inject ourselves, so the hook lets it through.</summary>
        static readonly UIntPtr InjectedMarker = new UIntPtr(0x564F4C57u); // "VOLW"

        enum GestureState { Idle, Pending, Volume, Drag }

        readonly Action<int> changeVolume;
        readonly LowLevelMouseProc callback; // kept in a field so the GC never collects it
        IntPtr hookHandle = IntPtr.Zero;

        volatile Trigger trigger = Trigger.RightButton;
        volatile int step = Settings.DefaultStep;
        GestureState state = GestureState.Idle;
        int downX, downY, wheelAccumulator;

        public VolumeHook(Action<int> changeVolume)
        {
            this.changeVolume = changeVolume ?? throw new ArgumentNullException(nameof(changeVolume));
            callback = HookCallback;
        }

        public int Step
        {
            get => step;
            set => step = value;
        }

        public Trigger Trigger
        {
            get => trigger;
            set
            {
                trigger = value;
                state = GestureState.Idle;
                wheelAccumulator = 0;
            }
        }

        public bool Install()
        {
            if (hookHandle != IntPtr.Zero) return true;
            state = GestureState.Idle;
            wheelAccumulator = 0;
            hookHandle = SetWindowsHookEx(WH_MOUSE_LL, callback, GetModuleHandle(null), 0);
            return hookHandle != IntPtr.Zero;
        }

        /// <summary>True while the hook is installed. Removing it (pause) lets every mouse event through untouched.</summary>
        public bool IsInstalled => hookHandle != IntPtr.Zero;

        public void Dispose()
        {
            if (hookHandle != IntPtr.Zero)
            {
                UnhookWindowsHookEx(hookHandle);
                hookHandle = IntPtr.Zero;
            }
        }

        IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                try
                {
                    var data = (MSLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(MSLLHOOKSTRUCT));
                    if (data.dwExtraInfo != InjectedMarker && ShouldSwallow(wParam.ToInt32(), data))
                        return (IntPtr)1;
                }
                catch
                {
                    // Never let an exception escape a hook: Windows would remove it.
                }
            }
            return CallNextHookEx(hookHandle, nCode, wParam, lParam);
        }

        bool ShouldSwallow(int message, MSLLHOOKSTRUCT data)
        {
            Trigger current = trigger;
            return current.IsMouseButton()
                ? HandleButtonTrigger(current, message, data)
                : HandleKeyTrigger(current, message, data);
        }

        bool HandleKeyTrigger(Trigger current, int message, MSLLHOOKSTRUCT data)
        {
            if (message != WM_MOUSEWHEEL) return false;

            int virtualKey = current == Trigger.Alt ? VK_MENU : VK_SHIFT;
            if ((GetAsyncKeyState(virtualKey) & 0x8000) == 0) return false;

            ApplyWheel(data.mouseData);
            if (current == Trigger.Alt)
            {
                keybd_event(VK_MASK, 0, 0, InjectedMarker);
                keybd_event(VK_MASK, 0, KEYEVENTF_KEYUP, InjectedMarker);
            }
            return true;
        }

        bool HandleButtonTrigger(Trigger current, int message, MSLLHOOKSTRUCT data)
        {
            ButtonMessages button = ButtonMessages.For(current);

            if (message == button.Down)
            {
                state = GestureState.Pending;
                downX = data.pt.x;
                downY = data.pt.y;
                wheelAccumulator = 0;
                return true;
            }

            if (message == WM_MOUSEWHEEL)
            {
                if (state != GestureState.Pending && state != GestureState.Volume) return false;
                state = GestureState.Volume;
                ApplyWheel(data.mouseData);
                return true;
            }

            if (message == WM_MOUSEMOVE)
            {
                if (state != GestureState.Pending) return false;
                if (Math.Abs(data.pt.x - downX) <= DragThreshold && Math.Abs(data.pt.y - downY) <= DragThreshold) return false;

                // A real drag: replay the press where it happened, then come back to the current position.
                state = GestureState.Drag;
                VirtualScreen screen = VirtualScreen.Get();
                Send(screen.MoveTo(downX, downY), Mouse(button.DownFlag), screen.MoveTo(data.pt.x, data.pt.y));
                return true;
            }

            if (message == button.Up)
            {
                GestureState previous = state;
                state = GestureState.Idle;
                switch (previous)
                {
                    case GestureState.Pending:
                        Send(Mouse(button.DownFlag), Mouse(button.UpFlag)); // plain click
                        return true;
                    case GestureState.Volume:
                        return true; // volume gesture: no click, no context menu
                    default:
                        return false;
                }
            }

            return false;
        }

        void ApplyWheel(uint mouseData)
        {
            // High-resolution wheels send fractions of a notch: accumulate them.
            wheelAccumulator += (short)((mouseData >> 16) & 0xFFFF);
            int notches = wheelAccumulator / WheelDelta;
            wheelAccumulator -= notches * WheelDelta;
            if (notches != 0) changeVolume(notches * step);
        }

        static INPUT Mouse(uint flags, int dx = 0, int dy = 0)
        {
            var input = new INPUT { type = INPUT_MOUSE };
            input.mi.dx = dx;
            input.mi.dy = dy;
            input.mi.dwFlags = flags;
            input.mi.dwExtraInfo = InjectedMarker;
            return input;
        }

        static void Send(params INPUT[] inputs) =>
            SendInput((uint)inputs.Length, inputs, Marshal.SizeOf(typeof(INPUT)));

        struct ButtonMessages
        {
            public int Down, Up;
            public uint DownFlag, UpFlag;

            public static ButtonMessages For(Trigger trigger)
            {
                switch (trigger)
                {
                    case Trigger.LeftButton:
                        return new ButtonMessages { Down = WM_LBUTTONDOWN, Up = WM_LBUTTONUP, DownFlag = MOUSEEVENTF_LEFTDOWN, UpFlag = MOUSEEVENTF_LEFTUP };
                    case Trigger.MiddleButton:
                        return new ButtonMessages { Down = WM_MBUTTONDOWN, Up = WM_MBUTTONUP, DownFlag = MOUSEEVENTF_MIDDLEDOWN, UpFlag = MOUSEEVENTF_MIDDLEUP };
                    default:
                        return new ButtonMessages { Down = WM_RBUTTONDOWN, Up = WM_RBUTTONUP, DownFlag = MOUSEEVENTF_RIGHTDOWN, UpFlag = MOUSEEVENTF_RIGHTUP };
                }
            }
        }

        /// <summary>Virtual desktop bounds in physical pixels, the same space as the hook coordinates.</summary>
        struct VirtualScreen
        {
            int left, top, width, height;

            public static VirtualScreen Get()
            {
                IntPtr previous = IntPtr.Zero;
                try { previous = SetThreadDpiAwarenessContext(DpiAwarenessPerMonitorV2); }
                catch (EntryPointNotFoundException) { }
                try
                {
                    return new VirtualScreen
                    {
                        left = GetSystemMetrics(SM_XVIRTUALSCREEN),
                        top = GetSystemMetrics(SM_YVIRTUALSCREEN),
                        width = GetSystemMetrics(SM_CXVIRTUALSCREEN),
                        height = GetSystemMetrics(SM_CYVIRTUALSCREEN),
                    };
                }
                finally
                {
                    if (previous != IntPtr.Zero) SetThreadDpiAwarenessContext(previous);
                }
            }

            public INPUT MoveTo(int x, int y)
            {
                int nx = (int)Math.Round((x - left) * 65535.0 / Math.Max(1, width - 1));
                int ny = (int)Math.Round((y - top) * 65535.0 / Math.Max(1, height - 1));
                return Mouse(MOUSEEVENTF_MOVE | MOUSEEVENTF_ABSOLUTE | MOUSEEVENTF_VIRTUALDESK, nx, ny);
            }
        }
    }
}
