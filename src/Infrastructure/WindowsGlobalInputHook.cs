using System;
using System.Runtime.InteropServices;
using System.Text;

namespace Automation.Infrastructure
{
    /// <summary>
    /// M01: Sự kiện thao tác chuột/bàn phím thu được từ global input hook.
    /// </summary>
    public sealed class CapturedInputEvent
    {
        public string ActionType { get; set; }
        public string WindowTitle { get; set; }
        public string TargetHint { get; set; }
        public string Value { get; set; }
        public bool IsSensitiveField { get; set; }
    }

    /// <summary>
    /// M01 (FR-02, FR-03, FR-04): Windows global low-level mouse/keyboard hook.
    /// Hỗ trợ lọc theo tiêu đề cửa sổ mục tiêu, bảo vệ trường mật khẩu và phím dừng khẩn cấp Ctrl+Shift+F12.
    /// </summary>
    public sealed class WindowsGlobalInputHook : IDisposable
    {
        private const int WH_KEYBOARD_LL = 13;
        private const int WH_MOUSE_LL = 14;
        private const int WM_KEYDOWN = 0x0100;
        private const int WM_SYSKEYDOWN = 0x0104;
        private const int WM_LBUTTONDOWN = 0x0201;
        private const int VK_SHIFT = 0x10;
        private const int VK_CONTROL = 0x11;
        private const int VK_F12 = 0x7B;
        private const uint EM_GETPASSWORDCHAR = 0x00D2;
        private const uint SMTO_ABORTIFHUNG = 0x0002;
        private const uint PasswordCheckTimeoutMs = 50;

        private static readonly string[] SensitiveKeywords = new string[]
        {
            "password", "passwd", "mật khẩu", "mat khau", "matkhau", "mat_khau",
            "đăng nhập", "dang nhap", "passcode", "secret", "pin", "otp"
        };

        private delegate IntPtr LowLevelHookProc(int nCode, IntPtr wParam, IntPtr lParam);

#pragma warning disable 0649
        [StructLayout(LayoutKind.Sequential)]
        private struct POINT
        {
            public int x;
            public int y;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MSLLHOOKSTRUCT
        {
            public POINT pt;
            public uint mouseData;
            public uint flags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct KBDLLHOOKSTRUCT
        {
            public uint vkCode;
            public uint scanCode;
            public uint flags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int left;
            public int top;
            public int right;
            public int bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct GUITHREADINFO
        {
            public int cbSize;
            public uint flags;
            public IntPtr hwndActive;
            public IntPtr hwndFocus;
            public IntPtr hwndCapture;
            public IntPtr hwndMenuOwner;
            public IntPtr hwndMoveSize;
            public IntPtr hwndCaret;
            public RECT rcCaret;
        }
#pragma warning restore 0649

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelHookProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll")]
        private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr GetModuleHandle(string lpModuleName);

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

        [DllImport("user32.dll")]
        private static extern int GetWindowTextLength(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll")]
        private static extern bool GetGUIThreadInfo(uint idThread, ref GUITHREADINFO lpgui);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr SendMessageTimeout(
            IntPtr hWnd,
            uint Msg,
            IntPtr wParam,
            IntPtr lParam,
            uint fuFlags,
            uint uTimeout,
            out IntPtr lpdwResult);

        private readonly object gate = new object();
        private readonly LowLevelHookProc mouseProc;
        private readonly LowLevelHookProc keyboardProc;
        private IntPtr mouseHookId = IntPtr.Zero;
        private IntPtr keyboardHookId = IntPtr.Zero;
        private string targetWindowTitleFilter;
        private bool isRunning;
        private bool disposed;

        public WindowsGlobalInputHook()
        {
            mouseProc = MouseHookCallback;
            keyboardProc = KeyboardHookCallback;
        }

        ~WindowsGlobalInputHook()
        {
            Dispose(false);
        }

        public event Action<CapturedInputEvent> InputCaptured;
        public event Action EmergencyStopRequested;

        public bool IsRunning
        {
            get { lock (gate) { return isRunning; } }
        }

        public string TargetWindowTitleFilter
        {
            get { lock (gate) { return targetWindowTitleFilter; } }
            set { lock (gate) { targetWindowTitleFilter = value; } }
        }

        public void Start(string targetWindowTitleFilter)
        {
            lock (gate)
            {
                if (disposed)
                    throw new ObjectDisposedException("WindowsGlobalInputHook");

                this.targetWindowTitleFilter = targetWindowTitleFilter;
                if (isRunning)
                    return;

                IntPtr hMod = GetModuleHandle(null);
                mouseHookId = SetWindowsHookEx(WH_MOUSE_LL, mouseProc, hMod, 0);
                keyboardHookId = SetWindowsHookEx(WH_KEYBOARD_LL, keyboardProc, hMod, 0);

                if (mouseHookId == IntPtr.Zero || keyboardHookId == IntPtr.Zero)
                {
                    UnhookUnsafe();
                    throw new InvalidOperationException("Không thể cài đặt Windows global input hook (SetWindowsHookEx thất bại).");
                }

                isRunning = true;
            }
        }

        public void Stop()
        {
            lock (gate)
            {
                UnhookUnsafe();
                isRunning = false;
            }
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        private void Dispose(bool disposing)
        {
            lock (gate)
            {
                if (disposed) return;
                UnhookUnsafe();
                isRunning = false;
                disposed = true;
            }
        }

        public bool ShouldCaptureWindow(string activeWindowTitle)
        {
            if (String.IsNullOrWhiteSpace(activeWindowTitle))
                return false;

            string filter;
            lock (gate)
            {
                filter = targetWindowTitleFilter;
            }

            if (String.IsNullOrWhiteSpace(filter))
                return false;

            return activeWindowTitle.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public bool IsEmergencyStopKey(int vkCode, bool ctrlPressed, bool shiftPressed)
        {
            return ctrlPressed && shiftPressed && vkCode == VK_F12;
        }

        private void UnhookUnsafe()
        {
            if (mouseHookId != IntPtr.Zero)
            {
                UnhookWindowsHookEx(mouseHookId);
                mouseHookId = IntPtr.Zero;
            }
            if (keyboardHookId != IntPtr.Zero)
            {
                UnhookWindowsHookEx(keyboardHookId);
                keyboardHookId = IntPtr.Zero;
            }
        }

        private IntPtr MouseHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && wParam == (IntPtr)WM_LBUTTONDOWN)
            {
                try
                {
                    MSLLHOOKSTRUCT mouse = (MSLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(MSLLHOOKSTRUCT));
                    IntPtr hWnd = GetForegroundWindow();
                    string title = ReadWindowText(hWnd);
                    if (ShouldCaptureWindow(title))
                    {
                        bool sensitive = IsSensitiveContext(hWnd, title);
                        string pointHint = "Point(" + mouse.pt.x + "," + mouse.pt.y + ")";
                        RaiseInputCaptured(new CapturedInputEvent
                        {
                            ActionType = "Click",
                            WindowTitle = title,
                            TargetHint = pointHint,
                            Value = sensitive ? "" : pointHint,
                            IsSensitiveField = sensitive
                        });
                    }
                }
                catch
                {
                }
            }

            return CallNextHookEx(mouseHookId, nCode, wParam, lParam);
        }

        private IntPtr KeyboardHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && (wParam == (IntPtr)WM_KEYDOWN || wParam == (IntPtr)WM_SYSKEYDOWN))
            {
                try
                {
                    KBDLLHOOKSTRUCT kbd = (KBDLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(KBDLLHOOKSTRUCT));
                    int vkCode = (int)kbd.vkCode;
                    bool ctrlPressed = (GetAsyncKeyState(VK_CONTROL) & 0x8000) != 0;
                    bool shiftPressed = (GetAsyncKeyState(VK_SHIFT) & 0x8000) != 0;

                    if (IsEmergencyStopKey(vkCode, ctrlPressed, shiftPressed))
                    {
                        RaiseEmergencyStop();
                    }
                    else if (wParam == (IntPtr)WM_KEYDOWN)
                    {
                        IntPtr hWnd = GetForegroundWindow();
                        string title = ReadWindowText(hWnd);
                        if (ShouldCaptureWindow(title))
                        {
                            bool sensitive = IsSensitiveContext(hWnd, title);
                            string keyName = FormatVirtualKey(vkCode);
                            RaiseInputCaptured(new CapturedInputEvent
                            {
                                ActionType = "Key",
                                WindowTitle = title,
                                TargetHint = "Key(" + keyName + ")",
                                Value = sensitive ? "" : keyName,
                                IsSensitiveField = sensitive
                            });
                        }
                    }
                }
                catch
                {
                }
            }

            return CallNextHookEx(keyboardHookId, nCode, wParam, lParam);
        }

        private void RaiseInputCaptured(CapturedInputEvent evt)
        {
            Action<CapturedInputEvent> handler = InputCaptured;
            if (handler != null)
                handler(evt);
        }

        private void RaiseEmergencyStop()
        {
            Action handler = EmergencyStopRequested;
            if (handler != null)
                handler();
        }

        private static string ReadWindowText(IntPtr hWnd)
        {
            if (hWnd == IntPtr.Zero) return "";
            int len = GetWindowTextLength(hWnd);
            if (len <= 0) return "";
            var sb = new StringBuilder(len + 1);
            GetWindowText(hWnd, sb, sb.Capacity);
            return sb.ToString();
        }

        private static string ReadClassName(IntPtr hWnd)
        {
            if (hWnd == IntPtr.Zero) return "";
            var sb = new StringBuilder(256);
            int len = GetClassName(hWnd, sb, sb.Capacity);
            return len > 0 ? sb.ToString() : "";
        }

        private static bool IsSensitiveContext(IntPtr foregroundWindow, string windowTitle)
        {
            if (ContainsSensitiveKeyword(windowTitle))
                return true;

            if (foregroundWindow == IntPtr.Zero)
                return false;

            uint pid;
            uint threadId = GetWindowThreadProcessId(foregroundWindow, out pid);
            if (threadId == 0)
                return false;

            var guiInfo = new GUITHREADINFO();
            guiInfo.cbSize = Marshal.SizeOf(typeof(GUITHREADINFO));
            if (!GetGUIThreadInfo(threadId, ref guiInfo))
                return false;

            IntPtr focusHwnd = guiInfo.hwndFocus;
            if (focusHwnd == IntPtr.Zero)
                return false;

            if (IsPasswordEditControl(focusHwnd))
                return true;

            string focusClass = ReadClassName(focusHwnd);
            if (ContainsSensitiveKeyword(focusClass))
                return true;

            string focusText = ReadWindowText(focusHwnd);
            return ContainsSensitiveKeyword(focusText);
        }

        private static bool IsPasswordEditControl(IntPtr controlHwnd)
        {
            IntPtr result;
            IntPtr ok = SendMessageTimeout(
                controlHwnd,
                EM_GETPASSWORDCHAR,
                IntPtr.Zero,
                IntPtr.Zero,
                SMTO_ABORTIFHUNG,
                PasswordCheckTimeoutMs,
                out result);

            return ok != IntPtr.Zero && result != IntPtr.Zero;
        }

        private static bool ContainsSensitiveKeyword(string text)
        {
            if (String.IsNullOrWhiteSpace(text))
                return false;

            for (int i = 0; i < SensitiveKeywords.Length; i++)
            {
                if (text.IndexOf(SensitiveKeywords[i], StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            }
            return false;
        }

        private static string FormatVirtualKey(int vkCode)
        {
            if (vkCode >= 0x30 && vkCode <= 0x39)
                return ((char)vkCode).ToString();
            if (vkCode >= 0x41 && vkCode <= 0x5A)
                return ((char)vkCode).ToString();
            if (vkCode >= 0x70 && vkCode <= 0x7B)
                return "F" + (vkCode - 0x6F);

            switch (vkCode)
            {
                case 0x08: return "Backspace";
                case 0x09: return "Tab";
                case 0x0D: return "Enter";
                case 0x1B: return "Escape";
                case 0x20: return "Space";
                case 0x2E: return "Delete";
                default: return "VK_" + vkCode.ToString("X2");
            }
        }
    }
}
