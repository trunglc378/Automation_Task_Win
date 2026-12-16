using System;
using System.Collections.Generic;
using Automation.Application;
using Automation.Bootstrap;
using Automation.Domain;
using Automation.Infrastructure;

internal static class MacroChecks
{
    static bool Rejected(Action action)
    {
        try { action(); return false; }
        catch(ArgumentException) { return true; }
        catch(InvalidOperationException) { return true; }
    }
    public static void Run(Action<bool,string> check)
    {
        check(Desktop.ChromeAttemptDue(0,3,10000,500) && !Desktop.ChromeAttemptDue(1,3,10000,550)
            && !Desktop.ChromeAttemptDue(0,0,10000,9000),"Chrome fast first retry, spaced subsequent attempts");
        check(ChromeAccess.LinkMatches("https://cafef.vn/A","news","https://cafef.vn/A")
            && !ChromeAccess.LinkMatches("https://cafef.vn/A","https://cafef.vn/A","https://cafef.vn.evil/A")
            && ChromeAccess.LinkMatches("Tin mới","Tin mới",""),"exact Chrome URL or accessible name");
        check(ChromeAccess.RecordLink("Bài viết","https://cafef.vn/bai.htm")=="https://cafef.vn/bai.htm"
            && ChromeAccess.RecordLink("Bài viết","https://cafef.vn/?token=abc")=="Bài viết"
            && ChromeAccess.RecordLink("https://a.vn/?token=abc",null)==null
            && ChromeAccess.RecordLink("","javascript:void(0)")==null,"avoid capturing URL parameters or scripts");
        string desktopId=MacroWindow.Fingerprint("explorer","Program Manager");
        check(MacroWindow.IsDesktopIdentity("explorer","Progman",desktopId),"step 34 desktop is the Explorer shell");
        check(!MacroWindow.IsDesktopIdentity("explorer","CabinetWClass",desktopId) &&
              !MacroWindow.IsDesktopIdentity("chrome","Progman",desktopId) &&
              !MacroWindow.IsDesktopIdentity("explorer","Progman","other"),"never minimize for ordinary Explorer or wrong desktop");
        var desktopStep=MacroSteps.Create(null,"@explorer#2",desktopId,"120","Click","2559,448,3840,1507,96");
        check(Desktop.IsDesktopPointer(desktopStep) &&
            !Desktop.IsDesktopPointer(MacroSteps.Create(null,"@explorer#2",desktopId,"120","Key","Enter")),
            "dry check is restricted to desktop pointer steps");
        check(Desktop.StopMessage("34/241","covered").Contains("34/241 · covered") &&
            !Desktop.StopMessage("35/241",null).Contains("covered"),"retain pause reason only for stopped step");
        int px,py;
        MacroWindow.ValidatePoint("2559,448,3840,1507,96",3840,1507,96,out px,out py);
        check(px-1920==639 && py==448,"step 34 maps dual-monitor desktop at negative origin");
        check(MacroWindow.Covers(488,207,1432,848,px-1920,py),"SATW covers step 34");
        check(!MacroWindow.Covers(-1920,0,0,1080,639,448) && MacroWindow.Covers(-1920,0,0,1080,-1,1079),
            "negative display bounds and separated target");
        check(Rejected(()=>MacroWindow.ValidatePoint("2559,448,3840,1507,96",1920,1080,96,out px,out py)),
            "changed desktop dimensions prevent click");
        check(Rejected(()=>MacroWindow.ValidatePoint("2559,448,3840,1507,96",3840,1507,120,out px,out py)),
            "changed desktop DPI prevents click");
        check(Rejected(()=>MacroWindow.ValidatePoint("3840,448,3840,1507,96",3840,1507,96,out px,out py)),
            "out of bounds desktop click rejected");
        check(Desktop.RecoverySetting("3",0,9)==3 && Desktop.RecoverySetting("10",1,60)==10 &&
              Desktop.RecoverySetting("0",0,9)==0,"recovery settings and manual mode");
        check(Rejected(()=>Desktop.RecoverySetting("0",1,60)) && Rejected(()=>Desktop.RecoverySetting("10",0,9))
              && Rejected(()=>Desktop.RecoverySetting("61",1,60)),"invalid recovery limits");
        check(Desktop.AttemptAt(1,3,10000)==0 && Desktop.AttemptAt(2,3,10000)==3333 &&
              Desktop.AttemptAt(3,3,10000)==6666,"three attempts share ten seconds");
        check(Desktop.MayRestore(false,false,false,true,true) && !Desktop.MayRestore(false,false,false,true,false),
            "recover matching Chrome after popup only for expected title");
        check(!Desktop.MayRestore(false,false,false,false,true) && Desktop.MayRestore(true,false,false,false,false),
            "do not steal focus from unrelated app");
        string title=MacroWindow.Fingerprint("chrome","Bài báo - Google Chrome");
        check(ChromeAccess.MatchesTab("Bài báo",title) && !ChromeAccess.MatchesTab("Bài",title),
              "exact Chrome tab fingerprint only");
        check(MacroWindow.SameBrowserTarget(14,14,title,title) && !MacroWindow.SameBrowserTarget(14,17,title,title) &&
              !MacroWindow.SameBrowserTarget(14,14,title,"different"),"step 58 requires same browser process and expected page");
        var phrase=MacroSteps.Create(null,"@chrome#1",title,"400","SelectText","Khánh Phương và vợ");
        check(MacroSteps.Kind(phrase)=="SelectText" && !MacroSteps.Detail(phrase,0,false).Contains("Khánh")
            && MacroSteps.Detail(phrase,0,true).Contains("Khánh Phương và vợ"),"select phrase instead of dragging pixels");
        check(Rejected(()=>MacroSteps.Create(null,"Chrome",title,"0","SelectText","  ")),"reject blank selection");
        var link=MacroSteps.Create(null,"Chrome",title,"500","Link","Bài báo");
        var savedLink=WorkflowCatalog.Deserialize(WorkflowCatalog.Serialize(new WorkflowMetadata {
            Name="Đọc",Id="link",Steps=new List<Step>{link} })).Steps[0];
        check(MacroSteps.Kind(savedLink)=="Link" && !MacroSteps.Detail(savedLink,0,false).Contains("Bài báo")
              && MacroSteps.Detail(savedLink,0,true).Contains("Bài báo"),"accessible link saved, masked and restored");
        check(Rejected(()=>MacroSteps.Create(null,"Chrome",title,"100","Link","  ")),"reject empty link");
        var blank=MacroWindow.Fingerprint("chrome","Thẻ mới - Google Chrome");
        var open=MacroSteps.Create(null,"@chrome#1",title,"100","Click","522,20,1920,1032,96");
        var address=MacroSteps.Create(null,"@chrome#1",blank,"150","Click","541,54,1920,1032,96");
        var tabPlan=TabPlan.Build(new[]{open,address});
        check(tabPlan[0]=="Ctrl+T" && tabPlan[1]=="Ctrl+L" && open.ValueTemplate.StartsWith("Click:"),"new tab and address bar independent of original coordinates");
        check(TabPlan.Command(open,MacroSteps.Create(null,"@chrome#1",MacroWindow.Fingerprint("chrome","B"),"0","Key","Tab"))=="SelectTab",
              "tab strip selection uses destination instead of pointer position");
        check(TabPlan.Command(open,MacroSteps.Create(null,"@explorer#2",blank,"0","Click","541,54,1920,1032,96"))==null,
              "do not infer tab commands across apps");
        check(TabPlan.Command(MacroSteps.Create(null,"@chrome#1",title,"0","Click","541,455,1920,1032,96"),address)==null,
              "preserve ordinary page clicks");
        check(WindowsGlobalInputHook.Shortcut(87,false)=="Ctrl+W" && WindowsGlobalInputHook.Shortcut(87,true)==null &&
            MacroSteps.Kind(MacroSteps.Create(null,"Chrome",title,"0","Key","Ctrl+W"))=="Key","explicit close tab shortcut only");
        check(TabPlan.Command(open,open)==null && TabPlan.Command(open,null)==null,"do not guess close tab from click");
        var recorder=new WorkflowRecorder();
        recorder.StartFlexible();
        check(!recorder.TryCapture(RecordedActionKind.KeyPress,"@chrome#1","Key","x",false),"no input before consent");
        recorder.ApproveWindow("@chrome#1");
        recorder.ApproveWindow("@winword#2");
        check(recorder.TryCapture(RecordedActionKind.KeyPress,"@chrome#1","Key","x",false)
            && recorder.TryCapture(RecordedActionKind.KeyPress,"@winword#2","Key","y",false)
            && !recorder.TryCapture(RecordedActionKind.KeyPress,"@chrome#3","Key","z",false),"flexible capture scoped to approved windows");
        check(!recorder.TryCapture(RecordedActionKind.KeyPress,"@winword#2","Key","secret",true),"flexible ignores sensitive field");
        recorder.Stop();
        recorder.StartFlexible();
        check(!recorder.TryCapture(RecordedActionKind.KeyPress,"@chrome#1","Key","x",false),"consent expires after stop");
        recorder.Stop();
        check(MacroWindow.ProcessAlias("@chrome#1")=="chrome" && MacroWindow.ProcessAlias("Word")==null,"resolve process alias without document title");
        recorder.Start("Word; Chrome");
        string first=MacroWindow.Fingerprint("chrome","Bài báo 01");
        string second=MacroWindow.Fingerprint("chrome","Tab mới");
        string doc=MacroWindow.Fingerprint("winword","Tài liệu thử");
        check(first!=second && second!=doc,"tab and document signatures differ");
        check(!recorder.TryCapture(RecordedActionKind.KeyPress,"Mail","Key","?",false),"unselected window skipped");
        check(!recorder.TryCapture(RecordedActionKind.KeyPress,"Chrome","Key","sensitive",true),"password excluded");
        recorder.TryCapture(RecordedActionKind.KeyPress,"Word","Key","A",false,"SATW2:0:"+doc+":Key");
        recorder.TryCapture(RecordedActionKind.Click,"Chrome","Mouse","Wheel:12,34,800,600,96:-120",false,"SATW2:305:"+first+":Mouse");
        recorder.TryCapture(RecordedActionKind.Click,"Chrome","Mouse","Drag:12,34,800,600,96:65,91,800,600,96",false,"SATW2:115:"+first+":Mouse");
        recorder.TryCapture(RecordedActionKind.KeyPress,"Chrome","Key","Ctrl+C",false,"SATW2:150:"+first+":Key");
        recorder.TryCapture(RecordedActionKind.KeyPress,"Word","Key","Ctrl+V",false,"SATW2:190:"+doc+":Key");
        recorder.Stop();
        var steps=recorder.ToWorkflowDefinition("Word; Chrome").Steps;
        var saved=WorkflowCatalog.Serialize(new WorkflowMetadata { Id="example", Name="test", Steps=new List<Step>(steps) });
        var loaded=WorkflowCatalog.Deserialize(saved).Steps;
        check(loaded.Count==5 && loaded[0].Target.Application=="Word" && loaded[1].Target.Application=="Chrome" &&
            loaded[4].Target.Application=="Word" && !saved.Contains("sensitive"),"Word to Chrome to Word round trip");
        check(Desktop.DescribeStep(loaded[0],0).Contains("Gõ văn bản (ẩn)") &&
            Desktop.DescribeStep(loaded[1],1).Contains("Cuộn xuống") &&
            Desktop.DescribeStep(loaded[3],3).Contains("Ctrl+C"),"preview hides text and exposes action types");
        check(Desktop.ParseMacroStep(loaded[1])[1]=="305" && loaded[1].ValueTemplate.EndsWith(":-120") &&
              loaded[2].ValueTemplate.StartsWith("Drag:"),"wheel direction, drag and delay survive save");
        check(loaded[3].ValueTemplate=="Ctrl+C" && loaded[4].ValueTemplate=="Ctrl+V","copy and paste remain commands");
        check(WindowsGlobalInputHook.Shortcut(67,false)=="Ctrl+C" && WindowsGlobalInputHook.Shortcut(86,false)=="Ctrl+V"
            && WindowsGlobalInputHook.Shortcut(84,false)=="Ctrl+T" && WindowsGlobalInputHook.Shortcut(76,false)=="Ctrl+L"
            && WindowsGlobalInputHook.Shortcut(9,true)=="Ctrl+Shift+Tab","browser shortcuts");
        int sends=0, ticks=0;
        Func<System.Threading.Tasks.Task> tick=()=>{ticks++;return System.Threading.Tasks.Task.FromResult(0);};
        check(Desktop.WaitForCopy(7,100,true,()=>ticks>=48?8u:7u,()=>true,()=>sends++,tick).Result==8 && sends==1,"Chrome retries copy once when unchanged");
        sends=ticks=0;
        check(Desktop.WaitForCopy(7,100,true,()=>ticks>=3?9u:7u,()=>true,()=>sends++,tick).Result==9 && sends==0,"early copy needs no retry");
        ticks=0;
        check(Desktop.WaitForCopy(7,100,true,()=>7u,()=>ticks<4,()=>sends++,tick).Result==0 && sends==0,"lost target blocks copy retry");
        ticks=0;
        check(Desktop.WaitForCopy(7,100,false,()=>7u,()=>true,()=>sends++,tick).Result==0 && sends==0,"supervised copy never resends");
        check(!Desktop.PasteAllowed(0,0) && !Desktop.PasteAllowed(8,9) && Desktop.PasteAllowed(8,8),"block stale clipboard");
        check(Desktop.ParseRepeat("1")==1 && Desktop.ParseRepeat("10")==10 && Desktop.ParseRepeat("999")==999,"repeat bounds");
        check(Rejected(()=>Desktop.ParseRepeat("0")) && Rejected(()=>Desktop.ParseRepeat("-3")) &&
            Rejected(()=>Desktop.ParseRepeat("1000")) && Rejected(()=>Desktop.ParseRepeat("abc")),"invalid repeats rejected");
        check(Rejected(()=>Desktop.ParseMacroStep(new Step { Target=new TargetSpec { Selector="Point(10,20)" } })),"legacy macro cannot replay blindly");
        string folder=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"satw-editor-"+Guid.NewGuid().ToString("N"));
        var catalog=new WorkflowCatalog(folder);
        try
        {
            var wf=catalog.Save(new WorkflowMetadata { Name="Kiểm tra",Steps=loaded });
            var text=MacroSteps.Create(null,"Chrome",second,"450","Text","sneaker");
            MacroSteps.SaveChange(catalog,wf,"Add",2,text);
            check(Rejected(()=>MacroSteps.SaveChange(catalog,wf,"Delete",0,null)),"stale edit refused");
            wf=catalog.Load(wf.Id);
            check(wf.Steps.Count==6 && wf.Steps[2].ValueTemplate=="sneaker" && wf.Steps[3].ValueTemplate.StartsWith("Drag:"),"insert before drag");
            check(MacroSteps.Detail(wf.Steps[2],2,true).Contains("sneaker") && !Desktop.DescribeStep(text,2).Contains("sneaker"),"opt-in text");
            var sequence=new WorkflowMetadata { Steps=new List<Step>{
                MacroSteps.Create(null,"Chrome",first,"0","Text","ignore"),
                MacroSteps.Create(null,"Chrome",second,"0","Text","snea"),
                MacroSteps.Create(null,"Chrome",second,"0","Text","ker"),
                MacroSteps.Create(null,"Chrome",second,"0","Key","Enter"),text } };
            check(MacroSteps.TypedRun(sequence,2).EndsWith("· sneaker") && MacroSteps.TypedRun(sequence,3)=="","preview joins only adjacent text on same target");
            var indices=Desktop.ReplayIndices(sequence,0);
            check(Desktop.FirstMatchingStep(sequence,indices,second)==1 &&
                  Desktop.FirstMatchingStep(sequence,indices,doc)==-1,"starting title mismatch suggests a later matching step only");
            var tail=Desktop.ReplayIndices(sequence,2);
            check(tail.Length==3 && tail[0]==2 && tail[2]==4 && Desktop.FirstMatchingStep(sequence,tail,second)==2,
                "selected playback preserves original step positions");
            check(Rejected(()=>Desktop.ReplayIndices(sequence,-1)) && Rejected(()=>Desktop.ReplayIndices(sequence,5)),
                "invalid start rejected");
            check(Rejected(()=>Desktop.ReplayIndices(wf,5)) && Desktop.ReplayIndices(wf,4).Length==2,
                "resume requires copy in same run before paste");
            check(WindowsGlobalInputHook.PointerAction("502,21,1920,1032,96","501,21,1920,1032,96",false,false).StartsWith("Click:") &&
                  WindowsGlobalInputHook.PointerAction("502,21,1920,1032,96","521,21,1920,1032,96",false,false).StartsWith("Drag:"),
                "one pixel click jitter is not a drag");
            var updated=MacroSteps.Create(text,"Chrome",second,"120","Text",@"giày | C:\new\photos");
            MacroSteps.SaveChange(catalog,wf,"Edit",2,updated);
            wf=catalog.Load(wf.Id);
            check(wf.Steps[2].Key==text.Key && wf.Steps[2].ValueTemplate==updated.ValueTemplate && Desktop.ParseMacroStep(wf.Steps[2])[1]=="120","edit Unicode, pipes, backslashes and delay");
            MacroSteps.SaveChange(catalog,wf,"Up",2,null);
            wf=catalog.Load(wf.Id);
            check(wf.Steps[1].Key==text.Key,"move up");
            MacroSteps.SaveChange(catalog,wf,"Down",1,null);
            wf=catalog.Load(wf.Id);
            check(wf.Steps[2].Key==text.Key,"move down");
            MacroSteps.SaveChange(catalog,wf,"Delete",2,null);
            wf=catalog.Load(wf.Id);
            check(wf.Steps.Count==5 && wf.Steps[2].Key==loaded[2].Key,"delete only selection");
            check(MacroSteps.Kind(MacroSteps.Create(null,"Chrome",second,"0","Text","Ctrl+V"))=="Text" &&
                  MacroSteps.Kind(MacroSteps.Create(null,"Chrome",second,"0","Key","Ctrl+V"))=="Key","literal shortcut distinct from command");
            const string pt="30,40,800,600,96";
            foreach(string kind in new[]{"Click","CtrlClick","MiddleClick","Drag","Wheel"})
            {
                var pointer=MacroSteps.Create(null,"Chrome",first,"20",kind,pt+(kind=="Wheel"?":-120":kind=="Drag"?":80,40,800,600,96":""));
                check(MacroSteps.Kind(pointer)==kind && MacroSteps.Detail(pointer,0,false).Contains(pt),"edit "+kind);
            }
            check(WindowsGlobalInputHook.PointerAction(pt,pt,false,true)=="CtrlClick:"+pt &&
                  WindowsGlobalInputHook.PointerAction(pt,pt,true,false)=="MiddleClick:"+pt,"new tab pointer commands");
            check(Rejected(()=>MacroSteps.Create(null,"Chrome",second,"0","Click","800,50,800,600,96")) &&
                  Rejected(()=>MacroSteps.Create(null,"Chrome",second,"0","Wheel",pt+":0")) &&
                  Rejected(()=>MacroSteps.Create(null,"Chrome",second,"31000","Text","abc")) &&
                  Rejected(()=>MacroSteps.Create(null,"Chrome",second,"0","Key","Ctrl+Z")),"invalid step values rejected");
            var single=catalog.Save(new WorkflowMetadata { Name="Một bước",Steps=new List<Step>{text} });
            check(MacroSteps.SaveChange(catalog,single,"Delete",0,null)==-1 && catalog.Load(single.Id).Steps.Count==0,"empty workflow retained");
            check(MacroSteps.SaveChange(catalog,catalog.Load(single.Id),"Add",0,text)==0,"restore first step");
        }
        finally { System.IO.Directory.Delete(folder,true); }
    }
}
