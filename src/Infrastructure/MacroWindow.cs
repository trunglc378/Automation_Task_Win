using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

namespace Automation.Infrastructure
{
    // Resolve user-approved windows once. Never route by partial title during a run.
    public sealed class MacroWindow
    {
        public string Name;
        public IntPtr Handle;
        public int Pid;
        public string ProcessName;

        [StructLayout(LayoutKind.Sequential)]
        struct Point { public int X, Y; }
        [StructLayout(LayoutKind.Sequential)]
        struct Rect { public int Left, Top, Right, Bottom; }
        [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h, out Rect r);
        [DllImport("user32.dll")] static extern bool ScreenToClient(IntPtr h, ref Point p);
        [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr h, ref Point p);
        [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Point p);
        [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h, uint flags);
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        [DllImport("user32.dll", CharSet=CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder s, int size);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] static extern bool ShowWindowAsync(IntPtr h, int command);
        [DllImport("user32.dll")] public static extern uint GetClipboardSequenceNumber();

        public static Dictionary<string,MacroWindow> Resolve(IEnumerable<string> names)
        {
            return Resolve(names,null);
        }

        public static Dictionary<string,MacroWindow> Resolve(IEnumerable<string> names,IDictionary<string,string> expected)
        {
            var result=new Dictionary<string,MacroWindow>(StringComparer.OrdinalIgnoreCase);
            var used=new HashSet<IntPtr>();
            foreach(string raw in names)
            {
                string name=(raw??"").Trim();
                if(name.Length==0) throw new InvalidOperationException("Cần nhập tên từng cửa sổ.");
                if(result.ContainsKey(name)) continue;
                var candidates=FindCandidates(name);
                string stamp;
                if(candidates.Count>1 && expected!=null && expected.TryGetValue(name,out stamp))
                    candidates.RemoveAll(w=>!w.MatchesStamp(stamp));
                if(candidates.Count>1) throw new InvalidOperationException("Nhiều cửa sổ cùng khớp "+name+". Chỉ giữ một cửa sổ khớp rồi thử lại.");
                var match=candidates.Count==1 ? candidates[0] : null;
                if(match==null || !used.Add(match.Handle)) throw new InvalidOperationException("Không tìm thấy cửa sổ riêng cho "+name+". Hãy mở và kiểm tra lại tên.");
                result.Add(name,match);
            }
            return result;
        }

        public static List<MacroWindow> FindCandidates(string rawName)
        {
            string name=(rawName??"").Trim();
            var candidates=new List<MacroWindow>();
            if(name.Length==0) return candidates;
            var probe=new WindowsTargetProbe();
            int own=Process.GetCurrentProcess().Id;
            string process=ProcessAlias(name);
            string knownAlias=KnownProcessName(name);
            string filterProcess=process??knownAlias;
            foreach(var w in probe.FindMatchingWindows(filterProcess==null?name:""))
            {
                if(w.ProcessId==own) continue;
                string app;
                try { using(var proc=Process.GetProcessById(w.ProcessId)) app=proc.ProcessName; }
                catch(ArgumentException) { continue; }
                if(filterProcess!=null && !String.Equals(filterProcess,app,StringComparison.OrdinalIgnoreCase)) continue;
                candidates.Add(new MacroWindow { Name=name, Handle=w.Handle, Pid=w.ProcessId, ProcessName=app });
            }
            return candidates;
        }

        private static string KnownProcessName(string name)
        {
            if(name.Equals("Chrome",StringComparison.OrdinalIgnoreCase)) return "chrome";
            if(name.Equals("Edge",StringComparison.OrdinalIgnoreCase)) return "msedge";
            if(name.Equals("Word",StringComparison.OrdinalIgnoreCase)) return "winword";
            if(name.Equals("Excel",StringComparison.OrdinalIgnoreCase)) return "excel";
            if(name.Equals("PowerPoint",StringComparison.OrdinalIgnoreCase)) return "powerpnt";
            if(name.Equals("Notepad",StringComparison.OrdinalIgnoreCase)) return "notepad";
            return null;
        }
        public static string ProcessAlias(string name)
        {
            int suffix=name.LastIndexOf('#');
            int number;
            return name.StartsWith("@") && suffix>1 && Int32.TryParse(name.Substring(suffix+1),out number) && number>0
                ? name.Substring(1,suffix-1) : null;
        }

        public static MacroWindow ForegroundCandidate()
        {
            IntPtr h=GetForegroundWindow();
            uint pid;
            if(h==IntPtr.Zero || GetWindowThreadProcessId(h,out pid)==0 || pid==Process.GetCurrentProcess().Id) return null;
            try
            {
                using(var proc=Process.GetProcessById((int)pid))
                {
                    var win=new MacroWindow { Handle=h,Pid=(int)pid,ProcessName=proc.ProcessName };
                    if(String.IsNullOrWhiteSpace(win.Caption()) || win.ProcessName.Contains(";")) return null;
                    return win;
                }
            }
            catch(ArgumentException) { return null; }
            catch(System.ComponentModel.Win32Exception) { return null; }
        }

        public static bool IsDesktopIdentity(string process,string windowClass,string stamp)
        {
            return String.Equals(process,"explorer",StringComparison.OrdinalIgnoreCase) &&
                windowClass=="Progman" && stamp==Fingerprint("explorer","Program Manager");
        }

        public bool IsDesktop(string stamp)
        {
            if(!Alive() || !String.Equals(ProcessName,"explorer",StringComparison.OrdinalIgnoreCase)) return false;
            var cls=new StringBuilder(64);
            GetClassName(Handle,cls,cls.Capacity);
            return IsDesktopIdentity(ProcessName,cls.ToString(),stamp) && CurrentStamp()==stamp;
        }

        public static void MinimizeDesktopWindows()
        {
            var type=Type.GetTypeFromProgID("Shell.Application",true);
            object shell=Activator.CreateInstance(type);
            try { type.InvokeMember("MinimizeAll",System.Reflection.BindingFlags.InvokeMethod,null,shell,null); }
            finally { Marshal.ReleaseComObject(shell); }
        }

        public bool IsChrome { get { return String.Equals(ProcessName,"chrome",StringComparison.OrdinalIgnoreCase); } }

        public static bool SameBrowserTarget(int originalPid,int candidatePid,string expected,string actual)
        {
            return originalPid>0 && originalPid==candidatePid && !String.IsNullOrEmpty(expected) && expected==actual;
        }

        public bool BrowserHasFocus()
        {
            if(!IsChrome || !Alive()) return false;
            uint pid;
            GetWindowThreadProcessId(GetForegroundWindow(),out pid);
            return pid==Pid;
        }

        public MacroWindow ActiveSibling(string expected)
        {
            if(!IsChrome || !Alive()) return null;
            IntPtr h=GetForegroundWindow();
            if(h==IntPtr.Zero || h==Handle) return null;
            uint pid;
            GetWindowThreadProcessId(h,out pid);
            if(pid!=Pid) return null;
            var candidate=new MacroWindow { Handle=h,Pid=Pid,ProcessName=ProcessName,Name=Name };
            return SameBrowserTarget(Pid,(int)pid,expected,candidate.CurrentStamp()) && candidate.Focused() ? candidate : null;
        }

        public bool Alive()
        {
            uint pid;
            return GetWindowThreadProcessId(Handle,out pid)!=0 && pid==(uint)Pid;
        }
        public bool Focused() { return Alive() && GetForegroundWindow()==Handle; }
        public void Restore() { if(Alive() && IsIconic(Handle)) ShowWindowAsync(Handle,9); }
        public static string Fingerprint(string process,string title)
        {
            // Window identity stores only a hash. A changed tab must be verified before input.
            string key=process.ToUpperInvariant()+"\n"+(title??"").Trim();
            using(var hash=SHA256.Create()) return Convert.ToBase64String(hash.ComputeHash(Encoding.UTF8.GetBytes(key)));
        }
        public static string NormalizeTitle(string title)
        {
            string s=(title??"").Trim();
            while(s.StartsWith("*",StringComparison.Ordinal) || s.StartsWith("\u25CF",StringComparison.Ordinal))
                s=s.Substring(1).TrimStart();
            s=System.Text.RegularExpressions.Regex.Replace(s,@"^\(\d+\+?\)\s*","");
            string[] suffixes=new[] { " - Saved", " - Đã lưu", " - Compatibility Mode", " [Compatibility Mode]" };
            foreach(string suf in suffixes)
            {
                if(s.EndsWith(suf,StringComparison.OrdinalIgnoreCase))
                    s=s.Substring(0,s.Length-suf.Length).TrimEnd();
            }
            return System.Text.RegularExpressions.Regex.Replace(s,@"\s+"," ").Trim();
        }
        public string CurrentStamp() { return Fingerprint(ProcessName,Caption()); }
        public bool MatchesStamp(string stamp)
        {
            if(String.IsNullOrEmpty(stamp)) return false;
            string cap=Caption();
            if(Fingerprint(ProcessName,cap)==stamp) return true;
            string norm=NormalizeTitle(cap);
            return norm!=cap.Trim() && Fingerprint(ProcessName,norm)==stamp;
        }
        public string Caption()
        {
            var text=new StringBuilder(4096);
            GetWindowText(Handle,text,text.Capacity);
            return text.ToString();
        }
        public static IntPtr RootAt(int x,int y) { return GetAncestor(WindowFromPoint(new Point{X=x,Y=y}),2); }
        public string Position(int x,int y)
        {
            var p=new Point{X=x,Y=y};
            Rect r;
            if(GetAncestor(WindowFromPoint(p),2)!=Handle || !ScreenToClient(Handle,ref p) || !GetClientRect(Handle,out r)
                || p.X<0 || p.Y<0 || p.X>=r.Right || p.Y>=r.Bottom) return null;
            return String.Format(CultureInfo.InvariantCulture,"{0},{1},{2},{3},{4}",p.X,p.Y,r.Right,r.Bottom,new WindowsTargetProbe().GetWindowDpi(Handle));
        }
        [DllImport("user32.dll",CharSet=CharSet.Unicode)]
        static extern int GetClassName(IntPtr handle,StringBuilder text,int capacity);
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h,out Rect rect);

        public static bool Covers(int left,int top,int right,int bottom,int x,int y)
        {
            return x>=left && x<right && y>=top && y<bottom;
        }

        public static bool Covers(IntPtr h,int x,int y)
        {
            Rect rect;
            return h!=IntPtr.Zero && !IsIconic(h) && GetWindowRect(h,out rect)
                && Covers(rect.Left,rect.Top,rect.Right,rect.Bottom,x,y);
        }

        public static void ValidatePoint(string spec,int width,int height,int dpi,out int x,out int y)
        {
            var fields=spec.Split(',');
            int w,h,d;
            if(fields.Length!=5 || !Int32.TryParse(fields[0],out x) || !Int32.TryParse(fields[1],out y)
                || !Int32.TryParse(fields[2],out w) || !Int32.TryParse(fields[3],out h)
                || !Int32.TryParse(fields[4],out d) || !Covers(0,0,w,h,x,y))
                throw new InvalidOperationException("Dữ liệu tọa độ không hợp lệ. Hãy sửa bước.");
            if(w!=width || h!=height || d!=dpi)
                throw new InvalidOperationException(String.Format(
                    "Lúc ghi {0}×{1}, DPI {2}. Hiện tại {3}×{4}, DPI {5}. Kiểm tra kích thước cửa sổ, bố trí màn hình và tỷ lệ hiển thị.",w,h,d,width,height,dpi));
        }

        public void MapPoint(string spec,out int x,out int y)
        {
            Rect rect;
            if(!Alive() || !GetClientRect(Handle,out rect))
                throw new InvalidOperationException("Không đọc được vùng cửa sổ đích.");
            Point p=new Point();
            ValidatePoint(spec,rect.Right,rect.Bottom,new WindowsTargetProbe().GetWindowDpi(Handle),out p.X,out p.Y);
            if(!ClientToScreen(Handle,ref p))
                throw new InvalidOperationException("Không đổi được tọa độ sang màn hình.");
            x=p.X; y=p.Y;
        }

        public void ScreenPoint(string spec,out int x,out int y)
        {
            MapPoint(spec,out x,out y);
            var top=RootAt(x,y);
            if(top==Handle) return;
            var name=new StringBuilder(128);
            GetClassName(top,name,name.Capacity);
            string blocker=name.ToString().StartsWith("Chrome_WidgetWin")?"cửa sổ Chromium (Chrome hoặc Edge)":
                name.ToString()=="CabinetWClass"?"File Explorer":"cửa sổ khác";
            if(name.ToString().StartsWith("HwndWrapper"))
            {
                var caption=new StringBuilder(128);
                GetWindowText(top,caption,caption.Capacity);
                if(caption.ToString().StartsWith("Trợ lý tự động hóa máy tính"))
                    blocker="một cửa sổ SATW khác";
            }
            if(top==IntPtr.Zero) throw new InvalidOperationException(
                String.Format("Không có cửa sổ tại X={0}, Y={1}. Kiểm tra bố trí màn hình.",x,y));
            string destination=CurrentStamp()==Fingerprint("explorer","Program Manager")?"màn hình nền":Name;
            throw new InvalidOperationException(String.Format(
                "Điểm X={0}, Y={1} trên {2} bị {3} che. Thu nhỏ hoặc di chuyển cửa sổ che điểm này rồi bấm Tiếp tục.",x,y,destination,blocker));
        }
    }
}
