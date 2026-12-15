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
    /// M04 (FR-06, FR-07, FR-15): Real Windows Win32 target window probe.
    /// </summary>
    public sealed class WindowsTargetProbe : ITargetProbe
    {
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
        private const uint KEYEVENTF_KEYUP = 0x0002;
        private const uint MOUSEEVENTF_LEFTUP = 0x0004;
        private const uint MOUSEEVENTF_RIGHTUP = 0x0010;
        private static readonly byte[] ModifierVirtualKeys = new byte[] { 0x10, 0x11, 0x12, 0x5B, 0x5C }; // Shift, Ctrl, Alt, LWin, RWin

        [DllImport("user32.dll")]
        private static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);

        [DllImport("user32.dll")]
        private static extern void mouse_event(uint dwFlags, uint dx, uint dy, uint dwData, UIntPtr dwExtraInfo);

        [DllImport("user32.dll")]
        private static extern IntPtr OpenInputDesktop(uint dwFlags, bool fInherit, uint dwDesiredAccess);

        [DllImport("user32.dll")]
        private static extern bool CloseDesktop(IntPtr hDesktop);

        public int EmergencyReleaseCount { get; private set; }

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
