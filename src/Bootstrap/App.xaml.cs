using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using Microsoft.Win32;
using Automation.Domain;
using Automation.Application;
using Automation.Infrastructure;

namespace Automation.Bootstrap
{
    public sealed class Desktop
    {
        readonly Window view;
        string[] files = new string[0];
        string id, output;
        ExecutionCoordinator coordinator;
        bool busy;
        long seq = -1;
        T Get<T>(string name) where T:class { return (T)view.FindName(name); }
        Button Btn(string name) { return Get<Button>(name); }
        void Status(string value) { Get<TextBlock>("Status").Text=value; }
        public Window View { get { return view; } }

        [STAThread]
        public static void Main()
        {
            var app=new System.Windows.Application();
            app.Run(new Desktop().View);
        }
        public Desktop()
        {
            using(var stream=typeof(Desktop).Assembly.GetManifestResourceStream("WorkflowsView.xaml"))
                view=(Window)XamlReader.Load(stream);
            Btn("Choose").Click+=delegate {
                var dialog=new OpenFileDialog { Filter="Văn bản UTF-8|*.txt",Multiselect=true };
                if(dialog.ShowDialog(view)!=true) return;
                files=dialog.FileNames.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
                Get<ListBox>("Items").ItemsSource=files;
                Get<TextBlock>("Summary").Text=files.Length+" tệp đã chọn";
                Get<ProgressBar>("Progress").Value=0;
                Status("Sẵn sàng. Mỗi tệp tối đa 16 MiB.");
            };
            Btn("Save").Click+=delegate { Config(true); };
            Btn("Open").Click+=delegate { Config(false); };
            Btn("Start").Click+=async delegate { await Start(); };
            Btn("Pause").Click+=async delegate { await ControlRun("pause"); };
            Btn("Resume").Click+=async delegate { await ControlRun("resume"); };
            Btn("Stop").Click+=async delegate { await ControlRun("stop"); };
            view.Closing+=delegate(object sender,System.ComponentModel.CancelEventArgs e) {
                e.Cancel=busy;
                if(busy) Status("Hãy dừng lượt chạy trước khi đóng.");
            };
        }
        void Config(bool save)
        {
            FileDialog dialog=save?(FileDialog)new SaveFileDialog():new OpenFileDialog();
            dialog.Filter="Cấu hình tìm kiếm|*.satw";
            if(dialog.ShowDialog(view)!=true) return;
            try {
                var localPath=LocalFilePath.Validate(dialog.FileName,save);
                if (!String.Equals(Path.GetExtension(localPath),".satw",StringComparison.OrdinalIgnoreCase) ||
                    files.Contains(localPath,StringComparer.OrdinalIgnoreCase)) {
                    Status("Chọn tệp cấu hình .satw riêng, khác các tệp đầu vào.");
                    return;
                }
                var query=Get<TextBox>("Query");
                if(save) File.WriteAllText(localPath,"SATW1\n"+query.Text);
                else {
                    if(new FileInfo(localPath).Length>2048) throw new InvalidDataException();
                    var s=File.ReadAllText(localPath);
                    if(!s.StartsWith("SATW1\n",StringComparison.Ordinal) || s.Length>262) throw new InvalidDataException();
                    query.Text=s.Substring(6);
                }
                Status(save?"Đã lưu điều kiện tìm kiếm.":"Đã mở điều kiện tìm kiếm. Danh sách tệp giữ nguyên.");
            } catch(Exception) { Status("Không thể đọc hoặc ghi cấu hình. Kiểm tra định dạng và quyền truy cập."); }
        }
        void Controls(bool running,bool paused,bool review=false)
        {
            busy=running;
            foreach(var name in new[]{"Choose","Start","Open","Save"}) Btn(name).IsEnabled=!busy;
            Get<TextBox>("Query").IsEnabled=!busy;
            Btn("Pause").IsEnabled=busy&&!paused&&!review;
            Btn("Resume").IsEnabled=busy&&paused;
            Btn("Stop").IsEnabled=busy;
        }
        public static RunRepository OpenStore(string dir)
        {
            dir=LocalFilePath.Validate(dir);
            var schema=Path.Combine(dir,"schema."+Guid.NewGuid().ToString("N")+".sql");
            using(var src=typeof(Desktop).Assembly.GetManifestResourceStream("schema.sql"))
            using(var dst=new FileStream(schema,FileMode.CreateNew,FileAccess.Write)) src.CopyTo(dst);
            try { return new RunRepository(LocalFilePath.Validate(Path.Combine(dir,"progress.sqlite"),true),schema); }
            finally { File.Delete(schema); }
        }
        async Task Start()
        {
            if(files.Length==0) { Status("Chọn ít nhất một tệp TXT."); return; }
            var dialog=new SaveFileDialog { Title="Đặt tên thư mục kết quả mới",FileName="KetQua-"+DateTime.Now.ToString("yyyyMMdd-HHmmss"),AddExtension=false };
            if(dialog.ShowDialog(view)!=true) return;
            try {
                output=LocalFilePath.Validate(dialog.FileName,true);
                if(Directory.Exists(output)||File.Exists(output)) { Status("Tên đã tồn tại. Chọn tên mới."); return; }
                Directory.CreateDirectory(output);
                id=Guid.NewGuid().ToString("N");
                seq=-1;
                var adapter=new TextBatchAdapter(files,output,Get<TextBox>("Query").Text);
                coordinator=new ExecutionCoordinator(OpenStore(output),adapter,new TargetGuard(adapter));
                coordinator.SnapshotChanged+=s=>view.Dispatcher.InvokeAsync(()=>Update(s));
                Controls(true,false,true);
                Btn("Stop").IsEnabled=false;
                Status("Đang tạo phiên và kiểm tra đầu vào…");
                var spec=adapter.CreateSpec(id);
                await Task.Run(async delegate { await coordinator.StartAsync(spec,RunMode.Continuous,CancellationToken.None); });
            } catch(Exception e) { Fault(e); }
        }
        async Task ControlRun(string command)
        {
            try {
                if(command=="pause") await coordinator.PauseAsync(id);
                else if(command=="stop") await coordinator.EmergencyStopAsync(id);
                else {
                    Controls(true,false,true);
                    Btn("Stop").IsEnabled=false;
                    await Task.Run(async delegate { await coordinator.ResumeAsync(id,CancellationToken.None); });
                }
            } catch(Exception e) { Fault(e); }
        }
        void Fault(Exception e)
        {
            id=null;
            Controls(false,false);
            Status("Không hoàn tất ("+e.GetType().Name+"). Kiểm tra thư mục trước khi chạy lại: "+output);
        }
        void Update(RunSnapshot s)
        {
            if(s.RunId!=id || s.Sequence<=seq) return;
            seq=s.Sequence;
            bool paused=s.State==RunState.Paused;
            bool review=s.State==RunState.Review;
            Controls(review || paused || s.State==RunState.Running || s.State==RunState.Ready,paused,review);
            if (s.State==RunState.Ready) {
                Btn("Pause").IsEnabled=false;
                Btn("Stop").IsEnabled=false;
            }
            var bar=Get<ProgressBar>("Progress");
            bar.Maximum=files.Length;
            bar.Value=s.Confirmed+s.Failed+s.Unknown;
            string[] states={"Sẵn sàng","Đang chạy","Tạm dừng","Cần đối chiếu","Hoàn tất","Lỗi","Đã hủy","Đã dừng"};
            Get<TextBlock>("Summary").Text=String.Format("{0}   •   Đã ghi {1}/{2}   •   Lỗi {3}   •   Chưa rõ {4}",states[(int)s.State],s.Confirmed,files.Length,s.Failed,s.Unknown);
            Status((s.Unknown>0?"Đối chiếu trước khi chạy lại. ":"")+"Thư mục kết quả: "+output);
        }
    }
}
