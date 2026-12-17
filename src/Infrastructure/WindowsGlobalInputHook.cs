using System;
using System.Collections.Generic;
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
        public string Stamp { get; set; }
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
        private const int VK_BACK = 0x08;
        private const int VK_SHIFT = 0x10;
        private const int VK_CONTROL = 0x11;
        private const int VK_CAPITAL = 0x14;
        private const int VK_F12 = 0x7B;
        private const int VK_PACKET = 0xE7;
        private const uint LLKHF_INJECTED = 0x10;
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
        private static extern short GetKeyState(int vKey);

        [DllImport("user32.dll")]
        private static extern uint MapVirtualKey(uint uCode, uint uMapType);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int ToUnicode(
            uint wVirtKey,
            uint wScanCode,
            byte[] lpKeyState,
            [Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pwszBuff,
            int cchBuff,
            uint wFlags);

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
        private long lastHardwareKeyTicks;
        private bool lastEventWasHardwareKey;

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
        public event Action LastCapturedKeyRevoked;
        public string LastHookError { get; private set; }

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

                if(allowed==null) allowed=MacroWindow.Resolve((targetWindowTitleFilter??"").Split(';'));
                this.targetWindowTitleFilter = targetWindowTitleFilter;
                if (isRunning)
                    return;

                LastHookError = null;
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
                allowed=null; pressed=null;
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
                allowed=null; pressed=null;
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

        private Dictionary<string,MacroWindow> allowed;
        private MacroWindow pressed;
        public bool CaptureLinks { get; set; }
        System.Threading.Tasks.Task<string> linkProbe;
        bool probeCurrent;
        private string downPoint, downStamp;
        private bool downControl, downMiddle;
        private const int WM_MBUTTONDOWN=0x0207, WM_MBUTTONUP=0x0208;

        public void StartFlexible(Dictionary<string,MacroWindow> windows)
        {
            if(windows==null || windows.Count!=0 || IsRunning) throw new InvalidOperationException("Phiên ghi phải bắt đầu với danh sách trống.");
            allowed=windows;
            pressed=null;
            Start("");
        }

        public void StartSelected(Dictionary<string,MacroWindow> windows)
        {
            if(windows==null || windows.Count==0) throw new ArgumentException("Chưa chọn cửa sổ.");
            allowed=windows;
            pressed=null;
            Start(String.Join(";",windows.Keys));
        }

        private MacroWindow Approved(IntPtr h)
        {
            if(allowed!=null)
                foreach(var target in allowed.Values)
                    if(target.Handle==h && target.Alive()) return target;
            return null;
        }

        public static string PointerAction(string start,string end,bool middle,bool control)
        {
            if(middle) return "MiddleClick:"+start;
            if(start!=end)
            {
                var a=start.Split(',');
                var b=end.Split(',');
                if(a.Length!=5 || b.Length!=5 || Math.Abs(Int32.Parse(a[0])-Int32.Parse(b[0]))>2
                    || Math.Abs(Int32.Parse(a[1])-Int32.Parse(b[1]))>2
                    || a[2]!=b[2] || a[3]!=b[3] || a[4]!=b[4])
                    return "Drag:"+start+":"+end;
            }
            return (control?"CtrlClick:":"Click:")+start;
        }

        private IntPtr MouseHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            int msg=(int)wParam;
            bool down=msg==WM_LBUTTONDOWN || msg==WM_MBUTTONDOWN;
            bool up=msg==0x0202 || msg==WM_MBUTTONUP;
            if(nCode>=0 && (down || up || msg==0x020A))
            {
                try
                {
                    var mouse=(MSLLHOOKSTRUCT)Marshal.PtrToStructure(lParam,typeof(MSLLHOOKSTRUCT));
                    var target=Approved(MacroWindow.RootAt(mouse.pt.x,mouse.pt.y));
                    if(down) pressed=null;
                    if(target!=null && (mouse.flags & 1)==0)
                    {
                        var point=target.Position(mouse.pt.x,mouse.pt.y);
                        if(point!=null && down)
                        {
                            pressed=target;
                            downMiddle=msg==WM_MBUTTONDOWN;
                            downControl=(GetAsyncKeyState(VK_CONTROL)&0x8000)!=0;
                            downPoint=point;
                            downStamp=target.CurrentStamp();
                            probeCurrent=false;
                            if(CaptureLinks && target.IsChrome && !downMiddle && !downControl &&
                                (linkProbe==null || linkProbe.IsCompleted))
                            {
                                string stamp=downStamp;
                                linkProbe=System.Threading.Tasks.Task.Run(()=>ChromeAccess.LinkAt(target,stamp,mouse.pt.x,mouse.pt.y));
                                probeCurrent=true;
                            }
                        }
                        else if(point!=null && up && target==pressed && downMiddle==(msg==WM_MBUTTONUP))
                        {
                            string action=PointerAction(downPoint,point,downMiddle,downControl);
                            string link=probeCurrent && action.StartsWith("Click:",StringComparison.Ordinal) &&
                                linkProbe.Status==System.Threading.Tasks.TaskStatus.RanToCompletion &&
                                target.Focused() && target.CurrentStamp()==downStamp ? linkProbe.Result:null;
                            RaiseInputCaptured(new CapturedInputEvent {
                                WindowTitle=target.Name, Stamp=downStamp, ActionType="Click",
                                TargetHint=link==null?"Mouse":"Link", Value=link??action });
                        }
                        else if(point!=null && msg==0x020A && target.Focused())
                        {
                            int delta=unchecked((short)(mouse.mouseData>>16));
                            RaiseInputCaptured(new CapturedInputEvent { WindowTitle=target.Name,
                                Stamp=target.CurrentStamp(), ActionType="Click", TargetHint="Mouse",
                                Value="Wheel:"+point+":"+delta });
                        }
                    }
                }
                catch(Exception ex) { LastHookError = ex.Message; RaiseEmergencyStop(); }
                finally { if(up) pressed=null; }
            }
            return CallNextHookEx(mouseHookId,nCode,wParam,lParam);
        }

        public static string Shortcut(int vk,bool shift)
        {
            if(vk==9) return shift?"Ctrl+Shift+Tab":"Ctrl+Tab";
            if(shift) return null;
            if(vk>=49 && vk<=57) return "Ctrl+"+(char)vk;
            if(vk==65 || vk==67 || vk==86 || vk==76 || vk==84 || vk==87) return "Ctrl+"+(char)vk;
            return null;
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
                        var target=Approved(hWnd);
                        if (target!=null)
                        {
                            string title=target.Caption();
                            bool isInjected = (kbd.flags & LLKHF_INJECTED) != 0;
                            bool capsLockOn = (GetKeyState(VK_CAPITAL) & 0x0001) != 0;
                            if ((GetAsyncKeyState(0x12)&0x8000)!=0 || (GetAsyncKeyState(0x5B)&0x8000)!=0 || (GetAsyncKeyState(0x5C)&0x8000)!=0) return CallNextHookEx(keyboardHookId,nCode,wParam,lParam);
                            string keyText = ctrlPressed ? Shortcut(vkCode,shiftPressed) : TranslateVirtualKey(vkCode, (int)kbd.scanCode, shiftPressed, capsLockOn);
                            if (keyText == null || (keyText=="Ctrl+W" && !target.IsChrome))
                                return CallNextHookEx(keyboardHookId, nCode, wParam, lParam);

                            long nowTicks = DateTime.UtcNow.Ticks;
                            if (isInjected && vkCode == VK_BACK && lastEventWasHardwareKey &&
                                (nowTicks - lastHardwareKeyTicks) <= TimeSpan.FromMilliseconds(80).Ticks)
                            {
                                lastEventWasHardwareKey = false;
                                Action revokeHandler = LastCapturedKeyRevoked;
                                if (revokeHandler != null)
                                    revokeHandler();
                            }

                            if (!isInjected && vkCode != VK_BACK && vkCode != VK_PACKET)
                            {
                                lastEventWasHardwareKey = true;
                                lastHardwareKeyTicks = nowTicks;
                            }
                            else if (!isInjected)
                            {
                                lastEventWasHardwareKey = false;
                            }

                            bool sensitive = IsSensitiveContext(hWnd, title);
                            RaiseInputCaptured(new CapturedInputEvent
                            {
                                ActionType = "Key",
                                WindowTitle = target.Name,
                                Stamp = MacroWindow.Fingerprint(target.ProcessName,title),
                                TargetHint = "Key",
                                Value = sensitive ? "" : keyText,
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

        public static bool IsSensitiveContext(IntPtr foregroundWindow, string windowTitle)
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
                string kw = SensitiveKeywords[i];
                if (kw.Length <= 3)
                {
                    if (System.Text.RegularExpressions.Regex.IsMatch(text, @"\b" + System.Text.RegularExpressions.Regex.Escape(kw) + @"\b",
                        System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.CultureInvariant))
                        return true;
                }
                else if (text.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }
            return false;
        }

        public static string TranslateVirtualKey(int vkCode, int scanCode, bool shiftPressed, bool capsLockOn)
        {
            if (IsModifierOrLockKey(vkCode))
                return null;

            if (vkCode == VK_PACKET)
            {
                if (scanCode <= 0) return null;
                char ch = (char)scanCode;
                if (Char.IsControl(ch)) return null;
                return ch.ToString();
            }

            switch (vkCode)
            {
                case 0x08: return "Backspace";
                case 0x09: return "Tab";
                case 0x0D: return "Enter";
                case 0x1B: return null;
                case 0x20: return "Space";
                case 0x2E: return "Delete";
            }

            if ((vkCode >= 0x70 && vkCode <= 0x87) || (vkCode >= 0x21 && vkCode <= 0x2D))
                return null;

            byte[] keyState = new byte[256];
            if (shiftPressed)
                keyState[VK_SHIFT] = 0x80;
            if (capsLockOn)
                keyState[VK_CAPITAL] = 0x01;

            uint mappedScan = scanCode > 0 ? (uint)scanCode : MapVirtualKey((uint)vkCode, 0);
            var sb = new StringBuilder(8);
            int written = ToUnicode((uint)vkCode, mappedScan, keyState, sb, sb.Capacity, 0);
            if (written > 0)
            {
                string text = sb.ToString(0, written);
                if (!String.IsNullOrEmpty(text) && !Char.IsControl(text[0]))
                    return text;
            }

            if (vkCode >= 0x30 && vkCode <= 0x39)
                return ((char)vkCode).ToString();
            if (vkCode >= 0x41 && vkCode <= 0x5A)
            {
                bool upper = shiftPressed ^ capsLockOn;
                char letter = (char)vkCode;
                return upper ? letter.ToString() : Char.ToLowerInvariant(letter).ToString();
            }

            return null;
        }

        private static bool IsModifierOrLockKey(int vkCode)
        {
            switch (vkCode)
            {
                case 0x10:
                case 0x11:
                case 0x12:
                case 0x14:
                case 0x5B:
                case 0x5C:
                case 0x90:
                case 0x91:
                case 0xA0:
                case 0xA1:
                case 0xA2:
                case 0xA3:
                case 0xA4:
                case 0xA5:
                    return true;
                default:
                    return false;
            }
        }
    }
}
