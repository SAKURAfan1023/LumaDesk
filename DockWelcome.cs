#if LOCAL_DOCK
using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Threading;
using System.Threading.Tasks;

static class DockWelcome {
    static Window window;
    static readonly Brush ink=new SolidColorBrush(Color.FromRgb(25,40,64));
    static TextBlock Label(string caption,double size){
        return new TextBlock{Text=caption,FontSize=size,Foreground=ink,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,14)};
    }
    public static void Show(Action enable,Action decline){
        if(window!=null){window.Activate();return;}
        var w=window=new Window{Title="微光桌面 · 任务栏外观",Width=466,SizeToContent=SizeToContent.Height,
            WindowStartupLocation=WindowStartupLocation.CenterScreen,ResizeMode=ResizeMode.NoResize,
            Background=new SolidColorBrush(Color.FromRgb(246,249,255)),FontFamily=new FontFamily("Microsoft YaHei UI")};
        var panel=new StackPanel{Margin=new Thickness(26,24,26,22)};
        w.Content=panel;
        var title=Label("启用玻璃 Dock",23);title.FontWeight=FontWeights.SemiBold;
        panel.Children.Add(title);
        panel.Children.Add(Label("沿用 Windows 任务栏，将应用和托盘合在一起。拖动底栏上沿中央即可调整大小。",14));
        panel.Children.Add(Label("首次启用会从 GitHub 读取 Windhawk 1.7.3 官方包（约 11 MB），校验后提取运行组件。无需安装或编译。",13));
        panel.Children.Add(Label("五个模块将在 Windows 外壳中运行，系统更新后可能出现兼容问题。首次匹配系统版本时可能联网获取符号文件。可在托盘的「任务栏外观」中关闭。",13));
        var hint=Label("只用桌面面板也可以，稍后可从托盘启用。",13);
        hint.Foreground=new SolidColorBrush(Color.FromRgb(44,88,158));panel.Children.Add(hint);
        var row=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};
        panel.Children.Add(row);
        var later=new Button{Content="暂不开启",Width=103,Height=34,Margin=new Thickness(0,0,10,0)};
        var start=new Button{Content="启用 Dock",Width=122,Height=34,Foreground=Brushes.White,BorderThickness=new Thickness(0),
            Background=new SolidColorBrush(Color.FromRgb(39,100,199))};
        row.Children.Add(later);row.Children.Add(start);
        CancellationTokenSource stop=null;
        bool ready=false;
        w.Closed+=(s,e)=>{
            window=null;
            if(stop!=null)stop.Cancel();
            if(!ready&&!Desk.Ending)decline();
        };
        later.Click+=(s,e)=>w.Close();
        start.Click+=async (s,e)=>{
            start.IsEnabled=false;later.Content="取消";start.Content="准备中…";
            stop=new CancellationTokenSource(TimeSpan.FromMinutes(3));
            var token=stop.Token;
            Action<string> status=t=>w.Dispatcher.BeginInvoke(new Action(()=>hint.Text=t));
            try{
                await Task.Run(()=>{
                    var archive=DockInstall.GetArchive(Data.Folder,status,token);
                    DockInstall.Prepare(DockEngine.Root,archive,status,token);
                },token);
                if(window!=w||Desk.Ending)return;
                ready=true;
            }catch(Exception ex){
                if(window!=w||Desk.Ending)return;
                hint.Text=(token.IsCancellationRequested?"连接超时":ex.Message)+"。请重试，或将官方 1.7.3 的 windhawk_setup.exe 放在程序旁。";
                start.IsEnabled=true;later.Content="暂不开启";start.Content="重试";
            }finally{stop.Dispose();stop=null;}
            if(ready){w.Close();enable();}
        };
        w.Show();w.Activate();
    }
}
#endif
