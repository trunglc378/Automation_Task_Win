using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Automation.Domain;
using Automation.Application.Ports;

namespace Automation.Infrastructure
{
    // One immutable set of user-selected files per run. No window automation.
    public sealed class TextBatchAdapter : IWorkflowAdapter, ITargetProbe
    {
        public const string Id = "local.text.check";
        public const string Version = "1";
        readonly string[] files;
        readonly string output, phrase;
        public TextBatchAdapter(string[] files, string output, string phrase)
        {
            this.files = Array.ConvertAll(files, path => LocalFilePath.Validate(path));
            this.output = LocalFilePath.Validate(output);
            this.phrase = phrase ?? "";
        }
        public RunSpec CreateSpec(string id)
        {
            var rows = new List<RecordInput>();
            for (int i=0; i<files.Length; i++)
                rows.Add(new RecordInput { RecordId=id+"-"+i, RecordKey=(i+1).ToString(),
                    Variables=new Dictionary<string,string>{{"index", i.ToString()}} });
            return new RunSpec { RunId=id, PathRef=Id, VersionHash=Version, Records=rows,
                Dependencies=new DependencySet { Names=new string[0] } };
        }
        public Task<WorkflowDefinition> LoadAsync(string path, string version, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            if (path!=Id || version!=Version) throw new InvalidDataException("Sai phiên bản quy trình.");
            return Task.FromResult(new WorkflowDefinition { Steps=new[] {
                new Step { Key="check", HasExternalEffect=true, ValueTemplate="${index}" } } });
        }
        public Task<ValidationResult> ValidateAsync(WorkflowDefinition d, DependencySet deps, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            return Task.FromResult(new ValidationResult { IsValid=files.Length>0 && Directory.Exists(output)
                && d!=null && d.Steps!=null && d.Steps.Count==1 && d.Steps[0].Key=="check" });
        }
        public Task<StepOutcome> ExecuteAsync(BoundStep step, VerifiedTarget target, CancellationToken ct)
        {
            return Task.Run(delegate {
                int i;
                if (step.Step.Key!="check" || !Int32.TryParse(step.Value,out i) || i<0 || i>=files.Length)
                    return StepOutcome.Of(OutcomeKind.Failed,"Dòng không hợp lệ.");
                var dest=Path.Combine(output,(i+1).ToString("D5")+".txt");
                string temp=null;
                bool writing=false;
                try {
                    string body;
                    using (var input=File.OpenRead(LocalFilePath.Validate(files[i]))) {
                        if (input.Length>16*1024*1024) return StepOutcome.Of(OutcomeKind.Failed,"Tệp vượt 16 MiB.");
                        using (var reader=new StreamReader(input,new UTF8Encoding(false,true),false))
                            body=reader.ReadToEnd().TrimStart('\uFEFF');
                    }
                    ct.ThrowIfCancellationRequested();
                    bool found=phrase.Length==0 ? !String.IsNullOrWhiteSpace(body) :
                        body.IndexOf(phrase,StringComparison.OrdinalIgnoreCase)>=0;
                    var result=Path.GetFileName(files[i])+Environment.NewLine+(found?"Đạt":"Không đạt");
                    LocalFilePath.Validate(output);
                    LocalFilePath.Validate(dest,true);
                    var candidate=dest+"."+Guid.NewGuid().ToString("N")+".tmp";
                    using (var stream=new FileStream(candidate,FileMode.CreateNew,FileAccess.Write,FileShare.None)) {
                        temp=candidate;
                        using (var writer=new StreamWriter(stream,Encoding.UTF8)) writer.Write(result);
                    }
                    ct.ThrowIfCancellationRequested();
                    LocalFilePath.Validate(output);
                    LocalFilePath.Validate(dest,true);
                    writing=true;
                    File.Move(temp,dest);
                    return StepOutcome.Of(OutcomeKind.Confirmed,result,new Evidence { Kind=EvidenceKind.Saved,Reference=Path.GetFileName(dest) });
                } catch (OperationCanceledException) { return StepOutcome.Of(OutcomeKind.NotDispatched,"Đã ngắt trước khi lưu."); }
                  catch (DecoderFallbackException) { return StepOutcome.Of(OutcomeKind.Failed,"Sai mã UTF-8."); }
                  catch (UnauthorizedAccessException) { return StepOutcome.Of(OutcomeKind.Failed,"Không có quyền truy cập."); }
                  catch (IOException) { return StepOutcome.Of(writing?OutcomeKind.Unknown:OutcomeKind.Failed,"Kiểm tra tệp đích."); }
                finally { try { if(temp!=null) File.Delete(LocalFilePath.Validate(temp,true)); } catch (IOException) {} catch (UnauthorizedAccessException) {} }
            });
        }
        public Task<IReadOnlyList<WindowRef>> FindAsync(TargetSpec spec,CancellationToken ct)
        { return Task.FromResult<IReadOnlyList<WindowRef>>(new WindowRef[0]); }
        public Task<bool> IsCurrentAsync(WindowRef target,string record,string key,CancellationToken ct)
        { return Task.FromResult(false); }
    }
}
