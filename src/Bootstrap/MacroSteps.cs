using System;
using System.Linq;
using System.Globalization;
using Automation.Domain;
using Automation.Application;

namespace Automation.Bootstrap
{
    public static class MacroSteps
    {
        public static readonly string[] Keys = {
            "Ctrl+T","Ctrl+W","Ctrl+L","Ctrl+A","Ctrl+C","Ctrl+V","Enter","Tab","Space","Backspace","Delete",
            "Ctrl+Tab","Ctrl+Shift+Tab","Ctrl+1","Ctrl+2","Ctrl+3","Ctrl+4","Ctrl+5","Ctrl+6","Ctrl+7","Ctrl+8","Ctrl+9"
        };

        public static string[] Metadata(Step step)
        {
            if(step==null) return null;
            try { return Desktop.ParseMacroStep(step); }
            catch(InvalidOperationException) { return null; }
        }

        public static string Kind(Step step)
        {
            var meta=Metadata(step);
            if(meta==null || meta[3]=="Text") return "Text";
            if(meta[3]=="Link" || meta[3]=="SelectText") return meta[3];
            if(meta[3]=="Mouse") return step.ValueTemplate.Split(':')[0];
            return Keys.Contains(step.ValueTemplate) ? "Key" : "Text";
        }

        public static string Detail(Step step,int index,bool show)
        {
            var meta=Metadata(step);
            string app=step.Target==null ? "" : step.Target.Application;
            string header=String.Format("{0:00}   {1}   ·   ",index+1,app);
            string value=step.ValueTemplate ?? "";
            if(meta==null) return header+"Bản cũ · cần gắn lại đích"+(show?" · "+value:"");
            string payload=value.Substring(value.IndexOf(':')+1);
            string action;
            switch(Kind(step))
            {
                case "SelectText": action=show?"Chọn chữ · "+value:"Chọn văn bản (ẩn)"; break;
                case "Link": action=show?"Mở liên kết · "+value:"Mở liên kết (ẩn tên)"; break;
                case "Key": action=value; break;
                case "CtrlClick": action="Ctrl + nhấp · "+payload; break;
                case "MiddleClick": action="Nhấp giữa · "+payload; break;
                case "Click": action="Nhấp chuột · "+payload; break;
                case "Wheel": action=(value.Contains(":-")?"Cuộn xuống":"Cuộn lên")+" · "+payload; break;
                case "Drag": action="Kéo chọn · "+payload.Replace(":"," → "); break;
                default: action=show?"Gõ «"+value+"»":"Gõ văn bản (ẩn)"; break;
            }
            return header+action+"   ·   "+meta[1]+" ms   ·   Đích "+meta[2].Substring(0,6);
        }

        public static string TypedRun(WorkflowMetadata wf,int index)
        {
            if(wf==null || index<0 || index>=wf.Steps.Count) return "";
            var steps=wf.Steps;
            var meta=Metadata(steps[index]);
            if(meta==null) return "";
            Func<Step,bool> matches=step=>{
                var other=Metadata(step);
                return other!=null && other[2]==meta[2] && step.Target.Application==steps[index].Target.Application
                    && (Kind(step)=="Text" || (other[3]=="Key" && step.ValueTemplate=="Space"));
            };
            if(!matches(steps[index])) return "";
            int first=index,last=index;
            while(first>0 && matches(steps[first-1])) first--;
            while(last+1<steps.Count && matches(steps[last+1])) last++;
            var text=new System.Text.StringBuilder();
            for(int i=first;i<=last;i++)
                text.Append(Kind(steps[i])=="Key"?" ":steps[i].ValueTemplate);
            return String.Format("Chữ đã gõ · bước {0}–{1} · {2}",first+1,last+1,text);
        }

        static string Point(string point)
        {
            string[] fields=point.Split(',');
            int[] n=new int[5];
            if(fields.Length!=5) throw new ArgumentException("Điểm cần đủ X,Y,rộng,cao,DPI.");
            for(int i=0;i<5;i++)
                if(!Int32.TryParse(fields[i].Trim(),NumberStyles.None,CultureInfo.InvariantCulture,out n[i]))
                    throw new ArgumentException("Tọa độ, kích thước và DPI phải là số nguyên không âm.");
            if(n[0]>=n[2] || n[1]>=n[3] || n[4]==0) throw new ArgumentException("Điểm ngoài cửa sổ hoặc DPI bằng 0.");
            return String.Join(",",n);
        }

        public static Step Create(Step original,string app,string stamp,string delay,string kind,string value)
        {
            int ms;
            if(!Int32.TryParse(delay,NumberStyles.None,CultureInfo.InvariantCulture,out ms) || ms>30000)
                throw new ArgumentException("Thời gian chờ từ 0 đến 30.000 ms.");
            if(String.IsNullOrWhiteSpace(app) || app.Contains(";") || stamp==null || stamp.Length!=44)
                throw new ArgumentException("Chọn đúng một cửa sổ đích.");
            if(String.IsNullOrEmpty(value)) throw new ArgumentException("Hãy nhập nội dung bước.");
            string type=kind;
            if(kind=="Key")
            {
                if(!Keys.Contains(value)) throw new ArgumentException("Phím chưa hỗ trợ.");
            }
            else if(kind=="SelectText")
            {
                if(String.IsNullOrWhiteSpace(value) || value.Length>512 || value.Any(Char.IsControl))
                    throw new ArgumentException("Nhập cụm chữ cần chọn trên một dòng, tối đa 512 ký tự.");
            }
            else if(kind=="Link")
            {
                value=value.Trim();
                if(value.Length==0 || value.Any(Char.IsControl)) throw new ArgumentException("Nhập tên liên kết Chrome trên một dòng.");
            }
            else if(kind=="Text")
            {
                if(value.Any(Char.IsControl)) throw new ArgumentException("Tách Enter và Tab thành bước phím riêng.");
            }
            else
            {
                type="Mouse";
                var parts=value.Split(':');
                if((kind=="Click" || kind=="CtrlClick" || kind=="MiddleClick") && parts.Length==1) value=kind+":"+Point(value);
                else if(kind=="Drag" && parts.Length==2)
                {
                    string start=Point(parts[0]), end=Point(parts[1]);
                    if(!start.Split(',').Skip(2).SequenceEqual(end.Split(',').Skip(2)))
                        throw new ArgumentException("Hai điểm phải cùng kích thước cửa sổ và DPI.");
                    value="Drag:"+start+":"+end;
                }
                else if(kind=="Wheel" && parts.Length==2)
                {
                    short delta;
                    if(!Int16.TryParse(parts[1],out delta) || delta==0) throw new ArgumentException("Độ cuộn khác 0, ví dụ -120.");
                    value="Wheel:"+Point(parts[0])+":"+delta;
                }
                else throw new ArgumentException("Kiểm tra lại định dạng thao tác chuột.");
            }
            return new Step {
                Key=original==null?"step-"+Guid.NewGuid().ToString("N"):original.Key,
                HasExternalEffect=original!=null && original.HasExternalEffect,
                Target=new TargetSpec { Application=app.Trim(), Selector="SATW2:"+ms+":"+stamp+":"+type },
                ValueTemplate=value
            };
        }

        public static int SaveChange(WorkflowCatalog catalog,WorkflowMetadata selected,string command,int index,Step replacement)
        {
            if(String.IsNullOrEmpty(selected.Id) || selected.Id.IndexOfAny(System.IO.Path.GetInvalidFileNameChars())>=0)
                throw new InvalidOperationException("Mã quy trình không hợp lệ.");
            var current=catalog.Load(selected.Id);
            if(current==null || current.VersionHash!=selected.VersionHash)
                throw new InvalidOperationException("Quy trình đã thay đổi. Hãy tải lại danh mục.");
            var list=current.Steps;
            if(command=="Add" || command=="Edit")
            {
                if(replacement==null) throw new ArgumentException("Thiếu bước.");
                Desktop.ParseMacroStep(replacement);
                if(command=="Add") list.Insert(index,replacement);
                else list[index]=replacement;
            }
            else if(command=="Delete") list.RemoveAt(index);
            else if(command=="Up" || command=="Down")
            {
                int next=index+(command=="Up"?-1:1);
                var step=list[index];
                list[index]=list[next];
                list[next]=step;
                index=next;
            }
            else throw new ArgumentException("Lệnh không hợp lệ.");
            catalog.Save(current);
            return Math.Min(index,list.Count-1);
        }
    }
}
