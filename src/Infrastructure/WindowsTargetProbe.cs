using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Automation.Application.Ports;
using Automation.Domain;

namespace Automation.Infrastructure
{
    /// <summary>
    /// M04: Metadata for a matched top-level window (handle, process ID, title).
    /// </summary>
    public sealed class MatchedWindowInfo
    {
        public IntPtr Handle { get; set; }
        public int ProcessId { get; set; }
        public string Title { get; set; }
    }

    /// <summary>
    /// M04 (FR-06, FR-07, FR-15): Real Windows Win32 target window probe.
    /// </summary>
    public sealed class WindowsTargetProbe : ITargetProbe
    {
        public const int DefaultDpi = 96;
        private const int SM_CMONITORS = 80;

        private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

        [DllImport("user32.dll")]
        private static extern int GetWindowTextLength(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern bool IsWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern uint GetDpiForWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern int GetSystemMetrics(int nIndex);

        public int GetWindowDpi(IntPtr hWnd)
        {
            if (hWnd == IntPtr.Zero) return DefaultDpi;
            try
            {
                uint dpi = GetDpiForWindow(hWnd);
                return dpi > 0 ? (int)dpi : DefaultDpi;
            }
            catch (EntryPointNotFoundException)
            {
                return DefaultDpi;
            }
            catch (DllNotFoundException)
            {
                return DefaultDpi;
            }
        }

        public double GetWindowScaleFactor(IntPtr hWnd)
        {
            return GetWindowDpi(hWnd) / (double)DefaultDpi;
        }

        public int GetMonitorCount()
        {
            int count = GetSystemMetrics(SM_CMONITORS);
            return count > 0 ? count : 1;
        }

        public IReadOnlyList<MatchedWindowInfo> FindMatchingWindows(string titleContains)
        {
            var matches = new List<MatchedWindowInfo>();
            string needle = titleContains ?? "";
            EnumWindows(delegate(IntPtr hWnd, IntPtr lParam)
            {
                if (!IsWindowVisible(hWnd)) return true;
                int len = GetWindowTextLength(hWnd);
                if (len <= 0) return true;
                var sb = new StringBuilder(len + 1);
                GetWindowText(hWnd, sb, sb.Capacity);
                string title = sb.ToString();
                if (String.IsNullOrEmpty(needle) || title.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    uint pid;
                    GetWindowThreadProcessId(hWnd, out pid);
                    matches.Add(new MatchedWindowInfo
                    {
                        Handle = hWnd,
                        ProcessId = (int)pid,
                        Title = title
                    });
                }
                return true;
            }, IntPtr.Zero);
            return matches.AsReadOnly();
        }

        public Task<IReadOnlyList<WindowRef>> FindAsync(TargetSpec spec, CancellationToken ct)
        {
            return Task.Run<IReadOnlyList<WindowRef>>(delegate
            {
                var matches = new List<WindowRef>();
                string needle = spec != null ? (spec.Application ?? "") : "";
                EnumWindows(delegate(IntPtr hWnd, IntPtr lParam)
                {
                    if (ct.IsCancellationRequested) return false;
                    if (!IsWindowVisible(hWnd)) return true;
                    int len = GetWindowTextLength(hWnd);
                    if (len <= 0) return true;
                    var sb = new StringBuilder(len + 1);
                    GetWindowText(hWnd, sb, sb.Capacity);
                    string title = sb.ToString();
                    if (String.IsNullOrEmpty(needle) || title.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        uint pid;
                        GetWindowThreadProcessId(hWnd, out pid);
                        matches.Add(new WindowRef { Handle = hWnd, ProcessId = (int)pid });
                    }
                    return true;
                }, IntPtr.Zero);
                return matches;
            }, ct);
        }

        public Task<bool> IsCurrentAsync(WindowRef target, string recordKey, string stepKey, CancellationToken ct)
        {
            if (target == null || target.Handle == IntPtr.Zero)
                return Task.FromResult(false);

            bool ok = IsWindow(target.Handle) && GetForegroundWindow() == target.Handle;
            return Task.FromResult(ok);
        }
    }

    /// <summary>
    /// M01/M04 (FR-04, FR-05): Safe Win32 input adapter with emergency release of held keys/buttons.
    /// </summary>
    public sealed class WindowsInputAdapter
    {
        private const uint INPUT_KEYBOARD = 1;
        private const uint KEYEVENTF_KEYUP = 0x0002;
        private const uint KEYEVENTF_UNICODE = 0x0004;
        private const uint MOUSEEVENTF_LEFTDOWN = 0x0002;
        private const uint MOUSEEVENTF_LEFTUP = 0x0004;
        private const uint MOUSEEVENTF_RIGHTUP = 0x0010;
        private static readonly byte[] ModifierVirtualKeys = new byte[] { 0x10, 0x11, 0x12, 0x5B, 0x5C }; // Shift, Ctrl, Alt, LWin, RWin

        [StructLayout(LayoutKind.Sequential)]
        private struct INPUT
        {
            public uint type;
            public InputUnion U;
        }

        [StructLayout(LayoutKind.Explicit)]
        private struct InputUnion
        {
            [FieldOffset(0)] public MOUSEINPUT mi;
            [FieldOffset(0)] public KEYBDINPUT ki;
            [FieldOffset(0)] public HARDWAREINPUT hi;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MOUSEINPUT
        {
            public int dx;
            public int dy;
            public uint mouseData;
            public uint dwFlags;
            public uint time;
            public UIntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct KEYBDINPUT
        {
            public ushort wVk;
            public ushort wScan;
            public uint dwFlags;
            public uint time;
            public UIntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct HARDWAREINPUT
        {
            public uint uMsg;
            public ushort wParamL;
            public ushort wParamH;
        }

        [DllImport("user32.dll")]
        private static extern bool SetCursorPos(int X, int Y);

        [DllImport("user32.dll")]
        private static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);

        [DllImport("user32.dll")]
        private static extern void mouse_event(uint dwFlags, uint dx, uint dy, uint dwData, UIntPtr dwExtraInfo);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

        [DllImport("user32.dll", EntryPoint = "SetForegroundWindow")]
        private static extern bool NativeSetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern IntPtr OpenInputDesktop(uint dwFlags, bool fInherit, uint dwDesiredAccess);

        [DllImport("user32.dll")]
        private static extern bool CloseDesktop(IntPtr hDesktop);

        public int EmergencyReleaseCount { get; private set; }

        public bool SetForegroundWindow(IntPtr hWnd)
        {
            if (hWnd == IntPtr.Zero) return false;
            return NativeSetForegroundWindow(hWnd);
        }

        public bool ClickAt(int x, int y)
        {
            if (!SetCursorPos(x, y)) return false;
            mouse_event(MOUSEEVENTF_LEFTDOWN, 0, 0, 0, UIntPtr.Zero);
            mouse_event(MOUSEEVENTF_LEFTUP, 0, 0, 0, UIntPtr.Zero);
            return true;
        }

        public void SendSpecialKey(byte vk)
        {
            keybd_event(vk, 0, 0, UIntPtr.Zero);
            keybd_event(vk, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
        }

        public uint SendUnicodeText(string text)
        {
            if (String.IsNullOrEmpty(text)) return 0;

            var inputs = new INPUT[text.Length * 2];
            for (int i = 0; i < text.Length; i++)
            {
                ushort ch = (ushort)text[i];
                inputs[i * 2] = new INPUT
                {
                    type = INPUT_KEYBOARD,
                    U = new InputUnion
                    {
                        ki = new KEYBDINPUT
                        {
                            wVk = 0,
                            wScan = ch,
                            dwFlags = KEYEVENTF_UNICODE,
                            time = 0,
                            dwExtraInfo = UIntPtr.Zero
                        }
                    }
                };
                inputs[i * 2 + 1] = new INPUT
                {
                    type = INPUT_KEYBOARD,
                    U = new InputUnion
                    {
                        ki = new KEYBDINPUT
                        {
                            wVk = 0,
                            wScan = ch,
                            dwFlags = KEYEVENTF_UNICODE | KEYEVENTF_KEYUP,
                            time = 0,
                            dwExtraInfo = UIntPtr.Zero
                        }
                    }
                };
            }

            return SendInput((uint)inputs.Length, inputs, Marshal.SizeOf(typeof(INPUT)));
        }

        public void ReleaseAllHeldInputs()
        {
            for (int i = 0; i < ModifierVirtualKeys.Length; i++)
            {
                keybd_event(ModifierVirtualKeys[i], 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
            }
            mouse_event(MOUSEEVENTF_LEFTUP, 0, 0, 0, UIntPtr.Zero);
            mouse_event(MOUSEEVENTF_RIGHTUP, 0, 0, 0, UIntPtr.Zero);
            EmergencyReleaseCount++;
        }

        public static bool IsDesktopUnlocked()
        {
            IntPtr hDesktop = OpenInputDesktop(0, false, 0x0001);
            if (hDesktop == IntPtr.Zero) return false;
            CloseDesktop(hDesktop);
            return true;
        }
    }
}
