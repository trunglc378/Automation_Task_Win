using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Automation.Infrastructure;

namespace Automation.Bootstrap
{
    public sealed partial class Desktop
    {
        Dictionary<string,MacroWindow> sessionWindows;
        readonly HashSet<IntPtr> declined=new HashSet<IntPtr>();
        DispatcherTimer watch;
        Window permission;
        IntPtr observed;
        MacroWindow pending;
        CursorBadge badge, replayPointer;

        void ScopeChanged()
        {
            int mode=Get<ComboBox>("CaptureScope").SelectedIndex;
            Get<TextBox>("RecordTarget").IsEnabled=mode!=0 && !workflowRecorder.IsRecording;
            var autoBox=Get<CheckBox>("AutoApproveWindows");
            if(autoBox!=null) autoBox.IsEnabled=mode==0 && !workflowRecorder.IsRecording;
            Get<TextBlock>("RecordStatus").Text=mode==0 ?
                "Chuyển sang cửa sổ cần ghi và chọn Cho phép trước khi thao tác. Không quay video." :
                mode==1 ? "Nhập một tên cửa sổ, ví dụ Chrome." : "Nhập các cửa sổ cách nhau bằng dấu chấm phẩy, ví dụ Word; Chrome; Excel.";
        }

        void ShowBadge(bool recording)
        {
            Get<CheckBox>("ShowPointer").IsEnabled=false;
            if(recording || replayStop!=null)
            {
                bool pointer=Get<CheckBox>("ShowPointer").IsChecked==true;
                badge=new CursorBadge(recording,recording && pointer);
                if(!recording && pointer)
                {
                    replayPointer=new CursorBadge(false,true);
                    replayPointer.Show();
                    badge.IsVisibleChanged+=delegate {
                        if(replayPointer==null) return;
                        if(badge.IsVisible) replayPointer.Show(); else replayPointer.Hide();
                    };
                }
                badge.SetApproved(!recording || sessionWindows==null);
                badge.Show();
            }
        }

        void EndBadge()
        {
            if(replayPointer!=null) { replayPointer.Close(); replayPointer=null; }
            if(badge!=null) { badge.Close(); badge=null; }
            Get<CheckBox>("ShowPointer").IsEnabled=true;
        }

        void BeginCapture(string target,int mode)
        {
            Get<ComboBox>("CaptureScope").IsEnabled=false;
            var autoBox=Get<CheckBox>("AutoApproveWindows");
            if(autoBox!=null) autoBox.IsEnabled=false;
            globalHook.CaptureLinks=Get<CheckBox>("CaptureLinks").IsChecked==true;
            Get<CheckBox>("CaptureLinks").IsEnabled=false;
            if(mode==0)
            {
                sessionWindows=new Dictionary<string,MacroWindow>(StringComparer.OrdinalIgnoreCase);
                workflowRecorder.StartFlexible();
                globalHook.StartFlexible(sessionWindows);
                watch=new DispatcherTimer { Interval=TimeSpan.FromMilliseconds(250) };
                watch.Tick+=CheckWindow;
                watch.Start();
            }
            else
            {
                var windows=MacroWindow.Resolve(target.Split(';'));
                workflowRecorder.Start(target);
                globalHook.StartSelected(windows);
            }
            ShowBadge(true);
        }

        void EndCapture()
        {
            Get<CheckBox>("CaptureLinks").IsEnabled=true;
            if(watch!=null) { watch.Stop(); watch=null; }
            if(permission!=null) permission.Close();
            observed=IntPtr.Zero;
            pending=null;
            sessionWindows=null;
            declined.Clear();
            EndBadge();
            Get<ComboBox>("CaptureScope").IsEnabled=true;
            Get<TextBox>("RecordTarget").IsEnabled=Get<ComboBox>("CaptureScope").SelectedIndex!=0;
            var autoBox=Get<CheckBox>("AutoApproveWindows");
            if(autoBox!=null) autoBox.IsEnabled=Get<ComboBox>("CaptureScope").SelectedIndex==0;
        }

        bool ApproveSessionWindow(MacroWindow win)
        {
            if(win==null || !workflowRecorder.IsRecording || sessionWindows==null || !win.Alive()) return false;
            if(sessionWindows.Values.Any(w=>w.Handle==win.Handle && w.Alive())) return true;
            win.Name="@"+win.ProcessName+"#"+(sessionWindows.Count+1);
            workflowRecorder.ApproveWindow(win.Name);
            sessionWindows.Add(win.Name,win);
            lastRecordedAt=0;
            return true;
        }

        void CheckWindow(object sender,EventArgs args)
        {
            if(!workflowRecorder.IsRecording || sessionWindows==null) return;
            var h=MacroWindow.GetForegroundWindow();
            if(permission!=null)
            {
                if(h==pending.Handle || h==new WindowInteropHelper(permission).Handle) return;
                permission.Close();
            }
            bool ok=sessionWindows.Values.Any(w=>w.Handle==h && w.Alive());
            if(badge!=null) badge.SetApproved(ok);
            if(ok || h==IntPtr.Zero || declined.Contains(h)) { observed=IntPtr.Zero; return; }
            var win=MacroWindow.ForegroundCandidate();
            if(win==null || win.Handle!=h) return;
            var autoBox=Get<CheckBox>("AutoApproveWindows");
            bool autoApprove=(autoBox!=null && autoBox.IsChecked==true)
                || sessionWindows.Values.Any(w=>w.Pid==win.Pid && w.Alive());
            if(autoApprove && ApproveSessionWindow(win))
            {
                if(badge!=null) badge.SetApproved(true);
                Get<TextBlock>("RecordStatus").Text="Đang ghi cửa sổ: "+win.ProcessName+" (tự động cho phép · bỏ qua ô mật khẩu/nhạy cảm · Ctrl+Shift+F12 dừng).";
                return;
            }
            observed=h;
            pending=win;
            var box=new StackPanel { Margin=new Thickness(14) };
            box.Children.Add(new TextBlock { Text="Cho phép ghi cửa sổ "+win.ProcessName+"?",FontWeight=FontWeights.Bold, TextWrapping=TextWrapping.Wrap });
            box.Children.Add(new TextBlock { Text="Ghi thao tác chuột và bàn phím từ khi cho phép đến hết phiên. Tránh nhập dữ liệu nhạy cảm.", TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,6,0,10) });
            var row=new StackPanel { Orientation=Orientation.Horizontal };
            var yes=new Button { Content="Cho phép",Padding=new Thickness(12,5,12,5) };
            var no=new Button { Content="Bỏ qua cửa sổ",Padding=yes.Padding,Margin=new Thickness(8,0,0,0) };
            row.Children.Add(yes); row.Children.Add(no); box.Children.Add(row);
            var dialog=new Window { Title="SATW · Đang chờ xác nhận",Width=342,SizeToContent=SizeToContent.Height,
                Topmost=true,ShowActivated=false,ShowInTaskbar=false,ResizeMode=ResizeMode.NoResize,
                Left=SystemParameters.WorkArea.Right-355,Top=SystemParameters.WorkArea.Top+12,Content=box };
            permission=dialog;
            bool accepted=false;
            dialog.Closed+=delegate {
                permission=null; pending=null;
            };
            no.Click+=delegate { declined.Add(win.Handle); dialog.Close(); };
            yes.Click+=delegate {
                accepted=ApproveSessionWindow(win);
                dialog.Close();
                if(accepted) inputAdapter.SetForegroundWindow(win.Handle);
            };
            dialog.Show();
        }
    }

    internal sealed class CursorBadge : Window
    {
        [StructLayout(LayoutKind.Sequential)] struct XY { public int X,Y; }
        [DllImport("user32.dll")] static extern bool GetCursorPos(out XY point);
        [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h,int index);
        [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h,int index,int value);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int width,int height,uint flags);
        readonly DispatcherTimer timer=new DispatcherTimer { Interval=TimeSpan.FromMilliseconds(33) };
        readonly TextBlock label=new TextBlock { Foreground=Brushes.White,FontWeight=FontWeights.SemiBold,FontSize=12 };
        readonly bool coordinates,recording;
        public string Progress="PHÁT";
        bool approved=true;
        IntPtr handle;
        public void SetApproved(bool value) { approved=value; }

        public CursorBadge(bool record,bool showCoordinates)
        {
            recording=record; coordinates=showCoordinates;
            AllowsTransparency=true; WindowStyle=WindowStyle.None; ResizeMode=ResizeMode.NoResize;
            Background=Brushes.Transparent; ShowInTaskbar=false; ShowActivated=false; Topmost=true;
            Focusable=false; IsHitTestVisible=false; Width=440; Height=112;
            var canvas=new Canvas();
            Content=canvas;
            if(coordinates)
            {
                var arrow=new System.Windows.Shapes.Path { Fill=Brushes.Black,Stroke=Brushes.White,StrokeThickness=1.6,
                    Data=Geometry.Parse("M220,56 L221,83 L228,76 L234,88 L239,85 L233,74 L243,74 Z") };
                canvas.Children.Add(arrow);
            }
            var pill=new Border { Background=Brushes.Black,BorderBrush=Brushes.White,BorderThickness=new Thickness(1),
                CornerRadius=new CornerRadius(5),Padding=new Thickness(6,3,6,3),Child=label };
            canvas.Children.Add(pill);
            bool fixedStatus=!recording && !coordinates;
            if(fixedStatus)
            {
                Width=306; Height=34;
                Left=SystemParameters.WorkArea.Right-Width-12;
                Top=SystemParameters.WorkArea.Bottom-Height-12;
                pill.Background=new SolidColorBrush(Color.FromRgb(0,83,83));
                pill.Padding=new Thickness(12,6,12,6);
            }
            SourceInitialized+=delegate {
                handle=new WindowInteropHelper(this).Handle;
                SetWindowLong(handle,-20,GetWindowLong(handle,-20)|0x20|0x08000000|0x80);
            };
            timer.Tick+=delegate {
                if(fixedStatus)
                {
                    label.Text="▶ SATW  "+Progress+"   ·   Ctrl+Shift+F11 dừng";
                    return;
                }
                XY pt;
                if(!GetCursorPos(out pt)) return;
                label.Text=(recording?(approved?"● GHI":"● CHỜ"):"")+(coordinates?"  X "+pt.X+"  Y "+pt.Y:"");
                var source=PresentationSource.FromVisual(this);
                if(source==null || source.CompositionTarget==null) return;
                var scale=source.CompositionTarget.TransformToDevice;
                Canvas.SetLeft(pill,pt.X/scale.M11>SystemParameters.VirtualScreenLeft+SystemParameters.VirtualScreenWidth-215 ? 12:246);
                Canvas.SetTop(pill,pt.Y/scale.M22>SystemParameters.VirtualScreenTop+SystemParameters.VirtualScreenHeight-50 ? 18:68);
                SetWindowPos(handle,new IntPtr(-1),pt.X-(int)(220*scale.M11),pt.Y-(int)(56*scale.M22),0,0,0x11);
            };
            Loaded+=delegate { timer.Start(); };
            Closed+=delegate { timer.Stop(); };
        }
    }
}
