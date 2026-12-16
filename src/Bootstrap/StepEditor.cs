using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Automation.Domain;
using Automation.Infrastructure;

namespace Automation.Bootstrap
{
    public sealed partial class Desktop
    {
        WorkflowMetadata SelectedWorkflow()
        {
            int i=Get<ListBox>("CatalogList").SelectedIndex;
            return i<0 || i>=catalogItems.Count ? null : catalogItems[i];
        }

        void BindStepEditor()
        {
            var preview=Get<ListBox>("StepPreview");
            var reveal=Get<CheckBox>("ShowTyped");
            Get<ListBox>("CatalogList").SelectionChanged+=delegate {
                reveal.IsChecked=false;
                RefreshSteps(-1);
            };
            reveal.Click+=delegate { RefreshSteps(preview.SelectedIndex); };
            preview.SelectionChanged+=delegate { UpdateStepButtons(); };
            preview.MouseDoubleClick+=(sender,e)=>{
                if(ItemsControl.ContainerFromElement(preview,e.OriginalSource as DependencyObject) is ListBoxItem)
                    ChangeStep("Edit");
            };
            foreach(string command in new[]{"Add","Edit","Delete","Up","Down"})
                Btn("Step"+command).Click+=delegate { ChangeStep(command); };
            Btn("CheckPoint").Click+=async delegate { await CheckDesktopPoint(); };
            UpdateStepButtons();
        }

        void RefreshSteps(int index)
        {
            var preview=Get<ListBox>("StepPreview");
            var wf=SelectedWorkflow();
            bool show=Get<CheckBox>("ShowTyped").IsChecked==true;
            var plan=wf==null ? new string[0] : TabPlan.Build(wf.Steps.ToArray());
            preview.ItemsSource=wf==null ? new string[0] :
                wf.Steps.Select((step,i)=>MacroSteps.Detail(step,i,show)+(plan[i]==null?"":" → "+
                    (plan[i]=="SelectTab"?"Chọn tab đích":plan[i]))).ToArray();
            preview.SelectedIndex=index;
            if(preview.SelectedItem!=null) preview.ScrollIntoView(preview.SelectedItem);
            UpdateStepButtons();
        }

        void UpdateStepButtons()
        {
            var list=Get<ListBox>("StepPreview");
            int i=list.SelectedIndex;
            var run=Get<TextBox>("TypedRun");
            run.Text=Get<CheckBox>("ShowTyped").IsChecked==true ? MacroSteps.TypedRun(SelectedWorkflow(),i) : "";
            run.Visibility=run.Text.Length==0?Visibility.Collapsed:Visibility.Visible;
            Btn("StepAdd").IsEnabled=SelectedWorkflow()!=null;
            Btn("StepEdit").IsEnabled=Btn("StepDelete").IsEnabled=i>=0;
            Btn("ReplayFromStep").IsEnabled=i>=0 && replayStop==null && !workflowRecorder.IsRecording;
            var selected=SelectedWorkflow();
            Btn("CheckPoint").IsEnabled=i>=0 && selected!=null && i<selected.Steps.Count &&
                IsDesktopPointer(selected.Steps[i]);
            Btn("StepUp").IsEnabled=i>0;
            Btn("StepDown").IsEnabled=i>=0 && i+1<list.Items.Count;
        }

        void ChangeStep(string command)
        {
            var wf=SelectedWorkflow();
            if(wf==null || workflowRecorder.IsRecording || replayStop!=null) return;
            var list=Get<ListBox>("StepPreview");
            int i=list.SelectedIndex;
            if(i<0 && command!="Add") return;
            try
            {
                Step replacement=null;
                if(command=="Add" || command=="Edit")
                {
                    bool add=command=="Add";
                    if(add) i=i<0 ? wf.Steps.Count : i+1;
                    int reference=add ? i-1 : i;
                    replacement=StepDialog.Open(view,reference<0?null:wf.Steps[reference],add,i);
                    if(replacement==null) return;
                }
                if(command=="Delete" && MessageBox.Show(view,"Xóa bước "+(i+1)+" khỏi "+wf.Name+"?",
                    "Xóa một bước",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes) return;
                bool show=Get<CheckBox>("ShowTyped").IsChecked==true;
                int next=MacroSteps.SaveChange(workflowCatalog,wf,command,i,replacement);
                RefreshCatalogList();
                Get<ListBox>("CatalogList").SelectedIndex=catalogItems.FindIndex(x=>x.Id==wf.Id);
                Get<CheckBox>("ShowTyped").IsChecked=show;
                RefreshSteps(next);
                Get<TextBlock>("RecordStatus").Text="Đã lưu · "+list.Items.Count+" bước. Kiểm tra đúng tab trước khi phát.";
            }
            catch(Exception e) { Get<TextBlock>("RecordStatus").Text="Lỗi cập nhật bước · "+e.Message; }
        }
    }

    internal static class StepDialog
    {
        static void Field(StackPanel panel,string title,Control input)
        {
            panel.Children.Add(new TextBlock { Text=title, Margin=new Thickness(0,10,0,4),FontWeight=FontWeights.SemiBold });
            input.Padding=new Thickness(6);
            panel.Children.Add(input);
        }

        public static Step Open(Window owner,Step reference,bool add,int index)
        {
            var dialog=new Window { Owner=owner,Title=(add?"Thêm bước ":"Sửa bước ")+(index+1),
                Width=540,Height=Math.Min(590,SystemParameters.WorkArea.Height),MinWidth=365,
                WindowStartupLocation=WindowStartupLocation.CenterOwner,FontSize=14,ShowInTaskbar=false };
            var panel=new StackPanel { Margin=new Thickness(20,6,20,16) };
            dialog.Content=new ScrollViewer { Content=panel,VerticalScrollBarVisibility=ScrollBarVisibility.Auto };
            var meta=MacroSteps.Metadata(reference);
            string oldApp=reference==null || reference.Target==null ? "" : reference.Target.Application;
            var app=new TextBox { Text=oldApp,MaxLength=256 };
            Field(panel,"Cửa sổ đích (ví dụ Chrome hoặc Word)",app);
            var bind=new CheckBox { Content="Gắn với tab/cửa sổ đang mở khi lưu",Margin=new Thickness(0,8,0,0),
                IsChecked=meta==null,IsEnabled=meta!=null };
            panel.Children.Add(bind);
            panel.Children.Add(new TextBlock { TextWrapping=TextWrapping.Wrap,Text=meta==null?
                "Mở đúng trang trước khi lưu. Chỉ lưu mã đối chiếu tiêu đề.":
                "Bỏ chọn để dùng mã đích "+meta[2].Substring(0,6)+(add?" của bước trước.":" đã ghi.")+" Nếu đổi trang, hãy mở đúng tab và đánh dấu ô trên." });
            string[] kinds={"Text","Key","Click","Wheel","Drag","CtrlClick","MiddleClick","Link","SelectText"};
            var kind=new ComboBox { ItemsSource=new[]{"Gõ văn bản","Phím / tổ hợp phím","Nhấp chuột","Cuộn chuột","Kéo chọn","Ctrl + nhấp trái","Nhấp chuột giữa","Chrome · Mở liên kết theo tên","Chrome · Chọn văn bản"} };
            Field(panel,"Thao tác",kind);
            var value=new TextBox { TextWrapping=TextWrapping.Wrap,MaxHeight=88,VerticalScrollBarVisibility=ScrollBarVisibility.Auto };
            var key=new ComboBox { ItemsSource=MacroSteps.Keys,SelectedIndex=0,Padding=new Thickness(6) };
            Field(panel,"Nội dung",value);
            panel.Children.Add(key);
            var hint=new TextBlock { Margin=new Thickness(0,5,0,0),TextWrapping=TextWrapping.Wrap };
            panel.Children.Add(hint);
            string[] hints={
                "Gõ nguyên văn, ví dụ sneaker. Nội dung lưu trên máy. Tránh nhập mật khẩu hoặc dữ liệu nhạy cảm.",
                "Ctrl+T mở tab, Ctrl+W đóng tab Chrome, Ctrl+L chọn thanh địa chỉ. Ctrl+V cần Ctrl+C thành công trong cùng lượt.",
                "X,Y,rộng,cao,DPI trong vùng cửa sổ. Ví dụ 100,200,1280,720,96. Vị trí có thể thay đổi khi trang tải lại.",
                "X,Y,rộng,cao,DPI:độ cuộn. Ví dụ 100,200,1280,720,96:-120 để cuộn xuống. Số dương cuộn lên.",
                "Điểm đầu:điểm cuối. Ví dụ 100,200,1280,720,96:180,200,1280,720,96.",
                "X,Y,rộng,cao,DPI. Ctrl + nhấp liên kết thường mở tab nền. Dùng Ctrl+Tab để chuyển tab.",
                "X,Y,rộng,cao,DPI. Nhấp giữa lên liên kết thường mở tab nền.",
                "Nhập URL đầy đủ (https://…) nếu Chrome cung cấp URL, hoặc tên liên kết chính xác. Ứng dụng chờ một liên kết duy nhất trong trang và mở bằng UI Automation.",
                "Thay tọa độ bằng cụm chữ chính xác trên trang. Giữ bước Ctrl+C phía sau. Cụm chữ được lưu cục bộ."
            };
            kind.SelectionChanged+=delegate {
                int i=kind.SelectedIndex;
                key.Visibility=i==1?Visibility.Visible:Visibility.Collapsed;
                value.Visibility=i==1?Visibility.Collapsed:Visibility.Visible;
                hint.Text=hints[i];
            };
            string initial=add?"Text":MacroSteps.Kind(reference);
            kind.SelectedIndex=Math.Max(0,Array.IndexOf(kinds,initial));
            if(!add)
            {
                if(initial=="Key") key.SelectedItem=reference.ValueTemplate;
                else value.Text=meta!=null && meta[3]=="Mouse" ?
                    reference.ValueTemplate.Substring(reference.ValueTemplate.IndexOf(':')+1) : reference.ValueTemplate;
            }
            var delay=new TextBox { Text=add || meta==null?"300":meta[1],MaxLength=5 };
            Field(panel,"Chờ trước bước (0–30.000 ms)",delay);
            var bar=new StackPanel { Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,16,0,0) };
            panel.Children.Add(bar);
            var save=new Button { Content="Lưu bước",Padding=new Thickness(14,7,14,7) };
            bar.Children.Add(new Button { Content="Hủy",IsCancel=true,Margin=new Thickness(0,0,10,0),Padding=save.Padding });
            bar.Children.Add(save);
            Step result=null;
            save.Click+=delegate {
                try
                {
                    string name=app.Text.Trim();
                    if(bind.IsChecked!=true && !String.Equals(name,oldApp,StringComparison.OrdinalIgnoreCase))
                        throw new ArgumentException("Đổi cửa sổ cần đánh dấu gắn lại đích.");
                    string stamp=bind.IsChecked==true ? MacroWindow.Resolve(new[]{name})[name].CurrentStamp() : meta[2];
                    result=MacroSteps.Create(add?null:reference,name,stamp,delay.Text.Trim(),kinds[kind.SelectedIndex],
                        kind.SelectedIndex==1?(string)key.SelectedItem:value.Text);
                    dialog.DialogResult=true;
                }
                catch(Exception ex) { MessageBox.Show(dialog,ex.Message,"Kiểm tra bước",MessageBoxButton.OK,MessageBoxImage.Warning); }
            };
            return dialog.ShowDialog()==true ? result : null;
        }
    }
}
