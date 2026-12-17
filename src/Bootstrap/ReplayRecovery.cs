using System;
using System.Diagnostics;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Automation;
using Automation.Infrastructure;

namespace Automation.Bootstrap
{
    public sealed partial class Desktop
    {
        public static int RecoverySetting(string text,int min,int max)
        {
            int n;
            if(!Int32.TryParse(text,out n) || n<min || n>max)
                throw new ArgumentException("Số lần thử từ 0 đến 9, thời gian chờ từ 1 đến 60 giây.");
            return n;
        }

        public static int AttemptAt(int attempt,int attempts,int timeout)
        {
            return (attempt-1)*timeout/Math.Max(1,attempts);
        }

        public static bool MayRestore(bool own,bool noActiveWindow,bool previousFocused,bool sameBrowser,bool titleMatches)
        {
            return own || noActiveWindow || previousFocused || (sameBrowser && titleMatches);
        }

        public static bool ChromeAttemptDue(int tries,int attempts,int timeout,long elapsed)
        {
            return tries<attempts && elapsed>=(tries<=1 ? Math.Min(AttemptAt(tries+1,attempts,timeout),tries*900) : AttemptAt(tries+1,attempts,timeout));
        }

        enum Decision { Stop, Resume, Retry, Skip, UseTab, Desktop, PickWindow }
        string confirmedTabStamp;
        MacroWindow pickedWindow;

        Task<Decision> PauseReplay(string progress,string reason,bool sent,CancellationToken token,MacroWindow alternate,bool desktop,bool copyFailed)
        {
            return PauseReplayWithChoices(progress,reason,sent,token,alternate,desktop,copyFailed,null);
        }

        async Task<Decision> PauseReplayWithChoices(string progress,string reason,bool sent,CancellationToken token,MacroWindow alternate,bool desktop,bool copyFailed,IReadOnlyList<MacroWindow> choices)
        {
            token.ThrowIfCancellationRequested();
            var result=new TaskCompletionSource<Decision>();
            var panel=Get<ScrollViewer>("RecoveryPanel");
            var body=new StackPanel { Margin=new Thickness(10) };
            panel.Content=body;
            panel.Visibility=Visibility.Visible;
            panel.ScrollToTop();
            view.Activate();
            var confirmation=new TextBlock { TextWrapping=TextWrapping.Wrap };
            body.Children.Add(new TextBlock { Text=progress,FontWeight=FontWeights.SemiBold,FontSize=17 });
            body.Children.Add(new TextBlock { Text=reason,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,10,0,10) });
            body.Children.Add(new TextBlock { TextWrapping=TextWrapping.Wrap,Text=copyFailed ? "Thử lại sẽ gửi Ctrl+C. Bỏ qua bước này sẽ chặn Ctrl+V cho đến lần sao chép thành công tiếp theo." : sent ?
                "Thao tác có thể đã thực hiện một phần. Kiểm tra kết quả trước khi thử lại để tránh lặp thao tác." :
                "Mở đúng cửa sổ và tab, rồi bấm Tiếp tục để kiểm tra lại. Thử lại sẽ chờ lại theo thời gian của bước." });
            if(desktop) body.Children.Add(new TextBlock { TextWrapping=TextWrapping.Wrap,
                Text="Hiện Desktop sẽ thu nhỏ các cửa sổ đang mở rồi thử tiếp bước này. Các cửa sổ khác sẽ ở trạng thái thu nhỏ cho đến khi bạn mở lại." });
            if(choices!=null && choices.Count>1)
            {
                body.Children.Add(new TextBlock { Text="Chọn một cửa sổ đang mở để tiếp tục:",FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,8,0,4) });
                var picker=new WrapPanel { Margin=new Thickness(0,0,0,6) };
                foreach(MacroWindow cw in choices)
                {
                    MacroWindow candidate=cw;
                    string cap=candidate.Caption();
                    if(cap.Length>48) cap=cap.Substring(0,45)+"…";
                    var cb=new Button { Content=candidate.ProcessName+" · "+cap,Padding=new Thickness(10,5,10,5),Margin=new Thickness(0,0,6,6) };
                    cb.Click+=delegate {
                        pickedWindow=candidate;
                        result.TrySetResult(Decision.PickWindow);
                    };
                    picker.Children.Add(cb);
                }
                body.Children.Add(picker);
            }
            var buttons=new WrapPanel { Margin=new Thickness(0,16,0,0) };
            body.Children.Add(confirmation);
            body.Children.Add(buttons);
            Action<string,Decision> add=(label,choice)=>{
                var b=new Button { Content=label,Padding=new Thickness(12,7,12,7),Margin=new Thickness(0,0,8,0) };
                b.Click+=delegate {
                    if(choice==Decision.UseTab)
                    {
                        string title=alternate.Caption();
                        if(!alternate.Alive() || String.IsNullOrWhiteSpace(title)) return;
                        confirmedTabStamp=MacroWindow.Fingerprint(alternate.ProcessName,title);
                    }
                    result.TrySetResult(choice);
                };
                buttons.Children.Add(b);
            };
            if(desktop) add("Hiện Desktop",Decision.Desktop);
            if(!sent) add("Tiếp tục",Decision.Resume);
            if(alternate!=null) add(alternate.IsChrome ? "Dùng tab hiện tại" : "Dùng cửa sổ hiện tại",Decision.UseTab);
            add("Thử lại",Decision.Retry);
            add("Bỏ qua bước",Decision.Skip);
            add("Dừng",Decision.Stop);
            try
            {
                using(token.Register(()=>view.Dispatcher.BeginInvoke(new Action(()=>result.TrySetCanceled()))))
                    return await result.Task;
            }
            finally { panel.Visibility=Visibility.Collapsed; panel.Content=null; }
        }

        sealed class ReadyTarget
        {
            public MacroWindow Window;
            public InvokePattern Link;
        }

        async Task<ReadyTarget> RecoverTarget(List<MacroWindow> known,MacroWindow target,MacroWindow previous,string stamp,string link,
            int attempts,int seconds,string progress,bool manual,CancellationToken token)
        {
            if(link!=null && !target.IsChrome) throw new InvalidOperationException("Bước mở liên kết cần cửa sổ Chrome.");
            var status=Get<TextBlock>("RecordStatus");
            var own=new WindowInteropHelper(view).Handle;
            int timeout=seconds*1000,tries=0;
            var timer=Stopwatch.StartNew();
            string reason="Chưa khớp tiêu đề tab hoặc tài liệu.";
            bool initial=target!=previous || manual;
            bool activated=false;
            bool debug=Get<ComboBox>("RecoveryMode").SelectedIndex==2;
            long nextProbe=0;
            long stableSince=-1;
            if(manual && !target.Alive())
            {
                // Only a user-initiated resume may bind a reopened window.
                var requested=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase) { {target.Name,stamp} };
                var reopened=MacroWindow.Resolve(requested.Keys,requested)[target.Name];
                if(!String.Equals(reopened.ProcessName,target.ProcessName,StringComparison.OrdinalIgnoreCase)
                    || !reopened.MatchesStamp(stamp))
                    throw new InvalidOperationException("Cửa sổ mở lại chưa khớp ứng dụng và tiêu đề đã ghi.");
                target=reopened;
            }
            bool changedPage=!target.MatchesStamp(stamp);
            if(target.IsChrome && changedPage && (attempts>0 || manual))
            {
                var matches=known.Where(w=>w.IsChrome && w.Pid==target.Pid && w.Alive() && w.MatchesStamp(stamp)).ToArray();
                if(matches.Length==1) { target=matches[0]; initial=true; }
            }
            using(var deadline=CancellationTokenSource.CreateLinkedTokenSource(token))
            {
                deadline.CancelAfter(timeout);
                var probeToken=deadline.Token;
                while(timer.ElapsedMilliseconds<timeout)
                {
                    token.ThrowIfCancellationRequested();
                    CheckPause();
                    if(!target.Alive()) throw new InvalidOperationException("Cửa sổ đã đóng. Mở lại đúng tài liệu hoặc trang rồi chọn Tiếp tục.");
                    var sibling=attempts>0 || manual ? target.ActiveSibling(stamp) : null;
                    if(sibling!=null) { target=sibling; stableSince=-1; changedPage=true; }
                    bool focused=target.Focused();
                    bool matches=target.MatchesStamp(stamp);
                    if(focused && matches)
                    {
                        if(stableSince<0) stableSince=timer.ElapsedMilliseconds;
                        if(timer.ElapsedMilliseconds-stableSince >= (changedPage ? 300 : initial || tries>0 ? 150 : 0))
                        {
                            if(link==null) return new ReadyTarget { Window=target };
                            reason="Chưa tìm thấy đúng một liên kết khả dụng. Kiểm tra URL hoặc tên và cuộn liên kết vào vùng nhìn thấy.";
                            var scan=Task.Run(()=>ChromeAccess.FindLink(target,link,probeToken));
                            if(await Task.WhenAny(scan,Task.Delay(timeout-(int)Math.Min(timeout,timer.ElapsedMilliseconds),token))!=scan) break;
                            if(scan.Status==TaskStatus.RanToCompletion && scan.Result!=null)
                                return new ReadyTarget { Window=target,Link=scan.Result };
                            if(scan.IsFaulted) throw new InvalidOperationException("Không đọc được liên kết trên trang.",scan.Exception);
                            await Task.Delay(200,token);
                        }
                    }
                    else
                    {
                        stableSince=-1;
                        if(!matches) changedPage=true;
                        reason=focused ? "Tiêu đề trang hoặc tài liệu chưa khớp bước đã ghi." :
                            "Cửa sổ đích chưa nhận tiêu điểm. Hãy kiểm tra cửa sổ khác hoặc hộp thoại đang mở.";
                        bool firstActivation=initial && !activated && !focused;
                        if(firstActivation || (tries<attempts && (!focused || (target.IsChrome && timer.ElapsedMilliseconds>=350))
                            && (target.IsChrome ? ChromeAttemptDue(tries,attempts,timeout,timer.ElapsedMilliseconds) : timer.ElapsedMilliseconds>=AttemptAt(tries+1,attempts,timeout))))
                        {
                            if(timer.ElapsedMilliseconds<nextProbe) { await Task.Delay(80,token); continue; }
                            activated=true;
                            if(!focused)
                            {
                                // Never pull focus away from an unrelated application.
                                var active=MacroWindow.GetForegroundWindow();
                                if(MayRestore(active==own,active==IntPtr.Zero,previous!=null && previous.Focused(),target.BrowserHasFocus(),matches))
                                {
                                    if(!firstActivation) tries++;
                                    nextProbe=timer.ElapsedMilliseconds+350;
                                    target.Restore();
                                    inputAdapter.SetForegroundWindow(target.Handle);
                                }
                            }
                            else if(target.IsChrome && !matches && timer.ElapsedMilliseconds>=350)
                            {
                                tries++;
                                nextProbe=timer.ElapsedMilliseconds+500;
                                var select=Task.Run(()=>ChromeAccess.SelectTab(target,stamp,probeToken));
                                if(await Task.WhenAny(select,Task.Delay(timeout-(int)Math.Min(timeout,timer.ElapsedMilliseconds),token))!=select) break;
                            }
                        }
                    }
                    if(timer.ElapsedMilliseconds>=300)
                    {
                        if(badge!=null) badge.Progress="Chờ "+tries+"/"+attempts+(debug?
                            (!focused?" · tiêu điểm":!matches?" · tab":" · trang"):"");
                        status.Text=progress+" · Đang chờ đích · Thử "+tries+"/"+attempts+
                            (debug?" · "+reason+" · "+timer.ElapsedMilliseconds+" ms":"")+" · Ctrl+Shift+F11 để dừng";
                    }
                    await Task.Delay(80,token);
                }
                deadline.Cancel();
            }
            token.ThrowIfCancellationRequested();
            throw new InvalidOperationException(reason);
        }
    }
}
