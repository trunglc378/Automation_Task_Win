using System;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Controls;
using System.Windows.Interop;
using Automation.Domain;
using Automation.Infrastructure;

namespace Automation.Bootstrap
{
    public sealed partial class Desktop
    {
        long lastRecordedAt;
        CancellationTokenSource replayStop;
        bool pauseRequested;
        void CheckPause()
        {
            if(pauseRequested) throw new InvalidOperationException("Bạn đã yêu cầu tạm dừng trước thao tác tiếp theo.");
        }
        const int StopId=0x5341;
        [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr hwnd,int id,uint modifiers,uint vk);
        [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr hwnd,int id);

        IntPtr ReplayHotKey(IntPtr h,int msg,IntPtr w,IntPtr l,ref bool handled)
        {
            if(msg==0x0312 && w.ToInt32()==StopId && replayStop!=null)
            {
                handled=true;
                replayStop.Cancel();
            }
            return IntPtr.Zero;
        }

        public static string DescribeStep(Step step,int index)
        {
            return MacroSteps.Detail(step,index,false);
        }

        public static int ParseRepeat(string text)
        {
            int count;
            if(!Int32.TryParse(text,NumberStyles.None,CultureInfo.InvariantCulture,out count) || count<1 || count>999)
                throw new ArgumentException("Số lượt phải là số nguyên từ 1 đến 999.");
            return count;
        }

        public static string[] ParseMacroStep(Step step)
        {
            var parts=(step.Target==null?"":step.Target.Selector??"").Split(':');
            int delay;
            if(parts.Length!=4 || parts[0]!="SATW2" || !Int32.TryParse(parts[1],out delay)
                || delay<0 || delay>30000 || parts[2].Length!=44 ||
                (parts[3]!="Key" && parts[3]!="Mouse" && parts[3]!="Text" && parts[3]!="Link" && parts[3]!="SelectText") || String.IsNullOrWhiteSpace(step.Target.Application)
                || String.IsNullOrEmpty(step.ValueTemplate))
                throw new InvalidOperationException("Bản ghi cũ hoặc thiếu đích. Hãy ghi lại để lưu cửa sổ, tab và tổ hợp phím.");
            return parts;
        }

        // One tick is 50 ms. Never repeat paste or replay the drag automatically.
        public static async Task<uint> WaitForCopy(uint before,int ticks,bool retry,Func<uint> sequence,
            Func<bool> sameTarget,Action resend,Func<Task> delay)
        {
            for(int poll=1;poll<=ticks;poll++)
            {
                await delay();
                if(!sameTarget()) return 0;
                uint current=sequence();
                if(current!=0 && current!=before) return current;
                if(retry && poll==40 && ticks>=60 && current==before && before!=0)
                    resend();
            }
            return 0;
        }

        public static bool PasteAllowed(uint copied,uint current)
        {
            return copied!=0 && copied==current;
        }

        public static int[] ReplayIndices(WorkflowMetadata workflow,int start)
        {
            if(start<0 || start>=workflow.Steps.Count)
                throw new InvalidOperationException("Hãy chọn bước bắt đầu trong danh sách bên phải.");
            var indices=Enumerable.Range(start,workflow.Steps.Count-start)
                .Where(i=>workflow.Steps[i]!=null && workflow.Steps[i].Enabled!=false).ToArray();
            if(indices.Length==0) throw new InvalidOperationException("Không có bước được bật.");
            bool copy=false;
            foreach(int index in indices)
            {
                var step=workflow.Steps[index];
                var meta=MacroSteps.Metadata(step);
                if(meta==null)
                    throw new InvalidOperationException("Bước "+(index+1)+" thiếu mã đích. Với bản ghi cũ, hãy ghi lại hoặc sửa và gắn lại đích trước khi chạy.");
                if(meta[3]!="Key") continue;
                if(step.ValueTemplate=="Ctrl+C") copy=true;
                if(step.ValueTemplate=="Ctrl+V" && !copy)
                    throw new InvalidOperationException("Bước "+(index+1)+" cần Ctrl+C. Hãy chạy từ trước bước chọn và sao chép văn bản.");
            }
            return indices;
        }

        public static int FirstMatchingStep(WorkflowMetadata workflow,int[] indices,string stamp)
        {
            string app=workflow.Steps[indices[0]].Target.Application;
            foreach(int i in indices)
            {
                var step=workflow.Steps[i];
                if(String.Equals(step.Target.Application,app,StringComparison.OrdinalIgnoreCase)
                    && ParseMacroStep(step)[2]==stamp) return i;
            }
            return -1;
        }

        System.Windows.WindowState? savedReplayState;

        void RestoreReplayWindow()
        {
            if(!savedReplayState.HasValue) return;
            if(view.WindowState==System.Windows.WindowState.Minimized)
                view.WindowState=savedReplayState.Value;
            savedReplayState=null;
        }

        async Task PrepareDesktop(MacroWindow target,string stamp,string value,bool showDesktop,CancellationToken token)
        {
            // Desktop can be covered even when Explorer owns the foreground.
            // Expose the point BEFORE asking Explorer to acquire focus.
            int x,y;
            string spec=value.Split(':')[1];
            target.MapPoint(spec,out x,out y);
            token.ThrowIfCancellationRequested();
            if(view.WindowState!=System.Windows.WindowState.Minimized)
            {
                savedReplayState=view.WindowState;
                view.WindowState=System.Windows.WindowState.Minimized;
            }
            if(showDesktop) MacroWindow.MinimizeDesktopWindows();
            for(int n=0;n<16;n++)
            {
                await Task.Delay(75,token);
                if(!target.IsDesktop(stamp)) throw new InvalidOperationException("Đích màn hình nền đã thay đổi.");
                if(MacroWindow.RootAt(x,y)==target.Handle) break;
            }
            target.ScreenPoint(spec,out x,out y);
            if(!target.Focused()) inputAdapter.SetForegroundWindow(target.Handle);
        }

        async Task ClearPointerPath(MacroWindow target,string value,string stamp,CancellationToken token)
        {
            var parts=value.Split(':');
            int count=parts[0]=="Drag"?2:1;
            var own=new WindowInteropHelper(view).Handle;
            for(int i=1;i<=count;i++)
            {
                int x,y;
                target.MapPoint(parts[i],out x,out y);
                if(MacroWindow.RootAt(x,y)==target.Handle || !MacroWindow.Covers(own,x,y)) continue;
                savedReplayState=view.WindowState;
                view.WindowState=System.Windows.WindowState.Minimized;
                // Wait for the compositor, without sending any input.
                for(int n=0;n<10;n++)
                {
                    await Task.Delay(60,token);
                    if(MacroWindow.RootAt(x,y)==target.Handle && target.Focused()) break;
                }
                token.ThrowIfCancellationRequested();
                if(!target.Alive() || target.CurrentStamp()!=stamp)
                    throw new InvalidOperationException("Cửa sổ đích đã đổi khi thu nhỏ SATW.");
                break;
            }
            for(int i=1;i<=count;i++)
            {
                int x,y;
                target.ScreenPoint(parts[i],out x,out y);
            }
        }

        public static bool IsDesktopPointer(Step step)
        {
            var meta=MacroSteps.Metadata(step);
            return meta!=null && meta[3]=="Mouse" && meta[2]==MacroWindow.Fingerprint("explorer","Program Manager");
        }

        public static string StopMessage(string progress,string reason)
        {
            return "Đã dừng. "+progress+(String.IsNullOrWhiteSpace(reason)?"":" · "+reason);
        }

        async Task CheckDesktopPoint()
        {
            int index=Get<ListBox>("StepPreview").SelectedIndex;
            var wf=SelectedWorkflow();
            if(wf==null || index<0 || index>=wf.Steps.Count || replayStop!=null || workflowRecorder.IsRecording) return;
            var step=wf.Steps[index];
            if(!IsDesktopPointer(step)) return;
            var status=Get<TextBlock>("RecordStatus");
            string prefix="Kiểm tra bước "+(index+1)+" · Không gửi thao tác. ";
            try
            {
                string stamp=ParseMacroStep(step)[2];
                string name=step.Target.Application;
                var expected=new System.Collections.Generic.Dictionary<string,string> { {name,stamp} };
                var target=MacroWindow.Resolve(expected.Keys,expected)[name];
                if(!target.IsDesktop(stamp)) throw new InvalidOperationException("Chưa xác định đúng màn hình nền.");
                view.IsEnabled=false;
                var parts=step.ValueTemplate.Split(':');
                int x,y;
                target.MapPoint(parts[1],out x,out y);
                savedReplayState=view.WindowState;
                view.WindowState=System.Windows.WindowState.Minimized;
                await Task.Delay(600);
                target.ScreenPoint(parts[1],out x,out y);
                status.Text=prefix+"Điểm X="+x+", Y="+y+" không bị che khi SATW thu nhỏ. Kiểm tra vị trí biểu tượng trước khi chạy.";
            }
            catch(Exception ex) { status.Text=prefix+ex.Message; }
            finally
            {
                view.IsEnabled=true;
                RestoreReplayWindow();
            }
        }

        string lastReplayFailure;
        int? replayRepeatOverride;

        async Task<string> PlayMacroOnceAsync(WorkflowMetadata workflow,int start)
        {
            lastReplayFailure=null;
            replayRepeatOverride=1;
            try
            {
                await PlayMacroAsync(workflow,start);
                return lastReplayFailure;
            }
            finally { replayRepeatOverride=null; }
        }

        async Task PlayMacroAsync(WorkflowMetadata workflow,int start)
        {
            var status=Get<TextBlock>("RecordStatus");
            if(replayStop!=null || !TryAcquireLease("replay:"+workflow.Id))
            {
                status.Text="Hãy kết thúc tác vụ đang giữ desktop trước.";
                return;
            }
            var source=HwndSource.FromHwnd(new WindowInteropHelper(view).Handle);
            bool registered=false;
            string progress="",pauseReason=null;
            replayStop=new CancellationTokenSource();
            var ct=replayStop.Token;
            try
            {
                int count=replayRepeatOverride.HasValue ? replayRepeatOverride.Value : ParseRepeat(Get<TextBox>("RepeatCount").Text.Trim());
                var indices=ReplayIndices(workflow,start);
                var steps=indices.Select(i=>workflow.Steps[i]).ToArray();
                var parsed=steps.Select(ParseMacroStep).ToArray();
                var plan=TabPlan.Build(steps);
                var targets=new System.Collections.Generic.Dictionary<string,MacroWindow>(StringComparer.OrdinalIgnoreCase);
                var known=new System.Collections.Generic.List<MacroWindow>();
                int attempts=RecoverySetting(Get<TextBox>("RecoveryAttempts").Text,0,9);
                int seconds=RecoverySetting(Get<TextBox>("RecoverySeconds").Text,1,60);
                var mode=Get<ComboBox>("RecoveryMode");
                if(mode.SelectedIndex==1) attempts=0;
                mode.IsEnabled=false;
                int skipped=0;
                source.AddHook(ReplayHotKey);
                registered=RegisterHotKey(source.Handle,StopId,6,0x7A);
                if(!registered) throw new InvalidOperationException("Không đăng ký được Ctrl+Shift+F11. Hãy giải phóng phím tắt trước.");
                Btn("ReplayFromStep").IsEnabled=Btn("ReplayWorkflowButton").IsEnabled=Btn("DeleteWorkflowButton").IsEnabled=Btn("RecordToggle").IsEnabled=false;
                Get<TextBox>("RecoverySeconds").IsEnabled=Get<TextBox>("RecoveryAttempts").IsEnabled=Get<TextBox>("RepeatCount").IsEnabled=false;
                Get<WrapPanel>("StepTools").IsEnabled=Get<ListBox>("CatalogList").IsEnabled=false;
                Get<ComboBox>("CaptureScope").IsEnabled=false;
                ShowBadge(false);
                pauseRequested=false;
                Btn("PauseReplayButton").IsEnabled=Btn("StopReplay").IsEnabled=true;
                MacroWindow previous=null;
                for(int round=1;round<=count;round++)
                {
                    uint copied=0;
                    string originalStamp=null,confirmedStamp=null,confirmedApp=null;
                    for(int i=0;i<steps.Length;i++)
                    {
                        ct.ThrowIfCancellationRequested();
                        var step=steps[i];
                        var meta=parsed[i];
                        MacroWindow target;
                        targets.TryGetValue(step.Target.Application,out target);
                        string action=plan[i];
                        bool selecting=action=="SelectTab";
                        string recorded=selecting?parsed[i+1][2]:meta[2];
                        if(confirmedApp!=step.Target.Application || originalStamp!=recorded) confirmedStamp=null;
                        string stamp=confirmedStamp??recorded;
                        string kind=action==null?meta[3]:"Key";
                        progress=String.Format("Lượt {0}/{1} · Bước {2}/{3} · {4}",round,count,indices[i]+1,workflow.Steps.Count,step.Target.Application);
                        var preview=Get<ListBox>("StepPreview");
                        if(indices[i]<preview.Items.Count) { preview.SelectedIndex=indices[i]; preview.ScrollIntoView(preview.Items[indices[i]]); }
                        status.Text=progress+" · Ctrl+Shift+F11 để dừng";
                        string value=action??step.ValueTemplate;
                        bool delay=true,manual=false,showDesktop=false;
                        while(true)
                        {
                            bool sent=false;
                            string reason;
                            System.Collections.Generic.IReadOnlyList<MacroWindow> choices=null;
                            try
                            {
                                if(badge!=null) badge.Progress=(indices[i]+1)+"/"+workflow.Steps.Count;
                                if(delay)
                                {
                                    int remaining=Math.Max(i==0?250:25,Int32.Parse(meta[1]));
                                    while(remaining>0)
                                    {
                                        CheckPause();
                                        int slice=Math.Min(remaining,150);
                                        await Task.Delay(slice,ct);
                                        remaining-=slice;
                                    }
                                }
                                CheckPause();
                                if(target==null)
                                {
                                    string name=step.Target.Application;
                                    var expected=new System.Collections.Generic.Dictionary<string,string>(StringComparer.OrdinalIgnoreCase) { {name,stamp} };
                                    bool chrome=String.Equals(name,"Chrome",StringComparison.OrdinalIgnoreCase) ||
                                        String.Equals(MacroWindow.ProcessAlias(name),"chrome",StringComparison.OrdinalIgnoreCase);
                                    var launch=System.Diagnostics.Stopwatch.StartNew();
                                    for(int probe=0;target==null;probe++)
                                    {
                                        ct.ThrowIfCancellationRequested();
                                        CheckPause();
                                        try { target=MacroWindow.Resolve(expected.Keys,expected)[name]; }
                                        catch(InvalidOperationException)
                                        {
                                            var all=MacroWindow.FindCandidates(name);
                                            if(all.Count>1) { choices=all; throw; }
                                            if(!chrome || probe>=attempts || launch.ElapsedMilliseconds>=seconds*1000) throw;
                                        }
                                        if(target==null)
                                        {
                                            if(badge!=null) badge.Progress="Chờ Chrome";
                                            status.Text=progress+" · Đang chờ cửa sổ Chrome";
                                            await Task.Delay(Math.Min(1000,seconds*1000/Math.Max(1,attempts)),ct);
                                        }
                                    }
                                    if(targets.Any(pair=>!String.Equals(pair.Key,name,StringComparison.OrdinalIgnoreCase)
                                        && pair.Value.Alive() && pair.Value.Handle==target.Handle))
                                    {
                                        target=null;
                                        throw new InvalidOperationException("Cửa sổ đã được dùng cho đích khác. Mở cửa sổ riêng rồi chọn Tiếp tục.");
                                    }
                                }
                                if(action!=null && !target.IsChrome) throw new InvalidOperationException("Bước này yêu cầu Chrome.");
                                if(kind=="Mouse" && target.IsDesktop(stamp))
                                {
                                    bool expose=showDesktop;
                                    showDesktop=false;
                                    await PrepareDesktop(target,stamp,value,expose,ct);
                                }
                                var ready=await RecoverTarget(known,target,previous,stamp,kind=="Link"?value:null,
                                    attempts,seconds,progress,manual,ct);
                                CheckPause();
                                target=ready.Window;
                                if(!known.Any(w=>w.Handle==target.Handle)) known.Add(target);
                                targets[step.Target.Application]=target;
                                ct.ThrowIfCancellationRequested();
                                if(!target.Focused() || !target.MatchesStamp(stamp))
                                    throw new InvalidOperationException("Đích vừa thay đổi. Kiểm tra lại cửa sổ.");
                                if(selecting)
                                {
                                    // Recovery has already selected and verified the destination tab.
                                    previous=target;
                                    break;
                                }
                                if(kind=="SelectText")
                                {
                                    await Task.Run(()=>ChromeAccess.SelectPhrase(target,stamp,value,ct),ct);
                                }
                                else if(kind=="Link")
                                {
                                    sent=true;
                                    await Task.Run(()=>{
                                        ct.ThrowIfCancellationRequested();
                                        if(!target.Focused() || target.CurrentStamp()!=stamp) throw new InvalidOperationException("Trang đã đổi trước khi mở liên kết.");
                                        ready.Link.Invoke();
                                    },ct);
                                }
                                else if(kind=="Mouse")
                                {
                                    await ClearPointerPath(target,value,stamp,ct);
                                    CheckPause();
                                    if(target.IsChrome && value.StartsWith("Drag:",StringComparison.Ordinal) &&
                                        i+1<steps.Length && parsed[i+1][3]=="Key" && steps[i+1].ValueTemplate=="Ctrl+C")
                                    {
                                        int x,y;
                                        target.ScreenPoint(value.Split(':')[1],out x,out y);
                                        if(await Task.Run(()=>ChromeAccess.StartsOnImage(x,y),ct))
                                            throw new InvalidOperationException("Điểm kéo nằm trên ảnh. Dừng và sửa bước này thành Chrome · Chọn văn bản, nhập cụm chữ cần sao chép.");
                                        CheckPause();
                                    }
                                    await inputAdapter.PointerAsync(target,value,target.CurrentStamp(),()=>sent=true,ct);
                                }
                                else
                                {
                                    if(WindowsGlobalInputHook.IsSensitiveContext(target.Handle,target.Caption()) || !target.Focused() || !target.MatchesStamp(stamp))
                                        throw new InvalidOperationException("Không xác nhận được ô nhập an toàn.");
                                    if(kind=="Text")
                                    {
                                        sent=true;
                                        if(inputAdapter.SendUnicodeText(value)!=value.Length*2)
                                            throw new InvalidOperationException("Không gửi đủ văn bản.");
                                    }
                                    else if(value.StartsWith("Ctrl+",StringComparison.Ordinal))
                                    {
                                        if(value=="Ctrl+W" && (!target.IsChrome || confirmedStamp!=null))
                                            throw new InvalidOperationException("Chỉ đóng tab Chrome đúng với tiêu đề đã ghi.");
                                        uint before=MacroWindow.GetClipboardSequenceNumber();
                                        if(value=="Ctrl+V" && !PasteAllowed(copied,before))
                                            throw new InvalidOperationException("Không có lần sao chép hợp lệ trong lượt này hoặc clipboard đã thay đổi.");
                                        sent=true;
                                        inputAdapter.Shortcut(value);
                                        if(value=="Ctrl+C")
                                        {
                                            copied=0;
                                            int ticks=target.IsChrome?Math.Min(seconds,6)*20:40;
                                            if(badge!=null) badge.Progress="Chờ Ctrl+C";
                                            copied=await WaitForCopy(before,ticks,target.IsChrome && attempts>0,
                                                MacroWindow.GetClipboardSequenceNumber,
                                                ()=>!pauseRequested && target.Focused() && target.CurrentStamp()==stamp,
                                                ()=>{
                                                    if(WindowsGlobalInputHook.IsSensitiveContext(target.Handle,target.Caption()) ||
                                                        !target.Focused() || target.CurrentStamp()!=stamp ||
                                                        MacroWindow.GetClipboardSequenceNumber()!=before) return;
                                                    ct.ThrowIfCancellationRequested();
                                                    inputAdapter.Shortcut("Ctrl+C");
                                                },()=>Task.Delay(50,ct));
                                            if(copied==0) throw new InvalidOperationException("Chưa xác nhận được Ctrl+C. Mở đúng trang, bôi đen lại đoạn cần sao chép rồi quay về SATW và bấm Thử lại.");
                                        }
                                    }
                                    else { sent=true; ReplayKeyOrText(value); }
                                }
                                previous=target;
                                break;
                            }
                            catch(OperationCanceledException) { throw; }
                            catch(Exception ex) { reason=ex.Message; }
                            {
                                ct.ThrowIfCancellationRequested();
                                if(i==0 && !sent && target!=null && target.Alive())
                                {
                                    int match=FirstMatchingStep(workflow,indices,target.CurrentStamp());
                                    if(match>indices[0]) reason+=" Tiêu đề hiện khớp bước "+(match+1)+". Có thể dừng và chọn chạy từ bước đó sau khi kiểm tra.";
                                }
                                pauseReason=reason;
                                status.Text=progress+" · Đã tạm dừng.";
                                bool canBind=!sent && target!=null && target.Alive() && !target.MatchesStamp(stamp)
                                    && value!="Ctrl+W" && !TabPlan.NewTab(recorded);
                                RestoreReplayWindow();
                                Decision decision;
                                if(badge!=null) badge.Hide();
                                bool desktop=!sent && kind=="Mouse" && target!=null && target.IsDesktop(stamp);
                                pauseRequested=false;
                                Btn("PauseReplayButton").IsEnabled=false;
                                try { decision=await PauseReplayWithChoices(progress,reason,sent,ct,canBind?target:null,desktop,sent && kind=="Key" && value=="Ctrl+C",choices); }
                                finally
                                {
                                    Btn("PauseReplayButton").IsEnabled=true;
                                    if(badge!=null && !ct.IsCancellationRequested) badge.Show();
                                }
                                if(decision==Decision.PickWindow && pickedWindow!=null)
                                {
                                    target=pickedWindow;
                                    targets[step.Target.Application]=target;
                                    if(!known.Any(w=>w.Handle==target.Handle)) known.Add(target);
                                    if(!target.MatchesStamp(stamp))
                                    {
                                        originalStamp=recorded;
                                        confirmedApp=step.Target.Application;
                                        stamp=confirmedStamp=target.CurrentStamp();
                                    }
                                    pickedWindow=null;
                                    decision=Decision.Resume;
                                }
                                if(decision==Decision.Desktop)
                                {
                                    showDesktop=true;
                                    decision=Decision.Resume;
                                }
                                if(decision==Decision.UseTab)
                                {
                                    originalStamp=recorded;
                                    confirmedApp=step.Target.Application;
                                    stamp=confirmedStamp=confirmedTabStamp;
                                    decision=Decision.Resume;
                                }
                                if(decision==Decision.Stop) throw new OperationCanceledException();
                                pauseReason=null;
                                if(decision==Decision.Skip)
                                {
                                    if(meta[3]=="Key" && value=="Ctrl+C") copied=0;
                                    previous=null;
                                    skipped++;
                                    break;
                                }
                                manual=true;
                                delay=decision==Decision.Retry;
                                status.Text=progress+" · Đang kiểm tra lại đích…";
                            }
                        }
                    }
                }
                status.Text=String.Format("Đã kết thúc {0} lượt · Đã phát {1} bước · Bỏ qua {2} bước.",count,count*steps.Length-skipped,skipped);
            }
            catch(OperationCanceledException) { lastReplayFailure=StopMessage(progress,pauseReason); status.Text=lastReplayFailure; }
            catch(Exception ex) { lastReplayFailure="Đã dừng. "+progress+" · "+ex.Message; status.Text=lastReplayFailure; }
            finally
            {
                if(registered) UnregisterHotKey(source.Handle,StopId);
                if(source!=null) source.RemoveHook(ReplayHotKey);
                replayStop.Dispose();
                replayStop=null;
                ReleaseActiveLease();
                Btn("ReplayWorkflowButton").IsEnabled=Btn("DeleteWorkflowButton").IsEnabled=Btn("RecordToggle").IsEnabled=true;
                Get<TextBox>("RecoverySeconds").IsEnabled=Get<TextBox>("RecoveryAttempts").IsEnabled=Get<TextBox>("RepeatCount").IsEnabled=true;
                Get<WrapPanel>("StepTools").IsEnabled=Get<ListBox>("CatalogList").IsEnabled=true;
                Get<ComboBox>("RecoveryMode").IsEnabled=true;
                EndBadge();
                RestoreReplayWindow();
                Get<ComboBox>("CaptureScope").IsEnabled=true;
                Btn("PauseReplayButton").IsEnabled=Btn("StopReplay").IsEnabled=false;
                UpdateStepButtons();
            }
        }
    }
}
