using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Interop;
using System.Windows.Threading;

// Micro-adjust the user's Windhawk profile. Preserve the installed module/version
// and all its other preferences. Never replace either DLL or write during a drag.
static class DockProfile {
    static readonly string Home=DockEngine.Root;
    public static readonly string Folder=Home+@"Profiles\微光 Dock\";
    public const string FileName="taskbar-icon-size.ini";
    public static readonly string Active=Home+@"AppData\Engine\Mods\"+FileName;
    public static int Height(double n){return 2*(int)Math.Round(Math.Max(52,Math.Min(96,n))/2,MidpointRounding.AwayFromZero);}
    public static int Icon(int height){return (height-4)/2;}
    public static int Width(int height){return Icon(height)+20;}
    static string Field(string text,string key,long value){
        var rx=new Regex("(?m)^"+key+@"=([0-9]+)(?=\r?$)");
        if(rx.Matches(text).Count!=1)throw new InvalidDataException(key);
        return rx.Replace(text,key+"="+value);
    }
    public static string Change(string text,int height){
        if(!Regex.IsMatch(text,@"(?m)^LibraryFileName=taskbar-icon-size_[^\r\n]+\.dll\r?$")||
            !Regex.IsMatch(text,@"(?m)^Disabled=0\r?$"))throw new InvalidDataException("size mod");
        height=Height(height);
        long t=DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        if(Regex.IsMatch(text,"(?m)^SettingsChangeTime="+t+@"\r?$"))t++;
        text=Field(text,"SettingsChangeTime",t);
        text=Field(text,"TaskbarHeight",height);
        text=Field(text,"IconSize",Icon(height));
        return Field(text,"TaskbarButtonWidth",Width(height));
    }
    public static void Set(int height){
        string copy=Folder+FileName, temp=Folder+"pending.tmp", backup=Folder+"previous.bak";
        string old=File.ReadAllText(Active);
        string text=Change(old,height);
        if(!File.Exists(copy))throw new FileNotFoundException("profile");
        File.WriteAllText(temp,text,Encoding.Unicode);
        if(File.ReadAllText(Active)!=old)throw new IOException("settings changed");
        File.Replace(temp,Active,backup);
        try{File.WriteAllText(copy,text,Encoding.Unicode);}
        catch(Exception e){Data.Log("Dock profile copy "+e.GetType().Name);}
    }
}

sealed class DockGrip:Window {
    [StructLayout(LayoutKind.Sequential)] struct Box {public int left,top,right,bottom;}
    [StructLayout(LayoutKind.Sequential)] struct Pixel {public int x,y;}
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr FindWindow(string name,string caption);
    [DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr hwnd,out Box area);
    [DllImport("user32.dll")]static extern IntPtr WindowFromPoint(Pixel pos);
    [DllImport("user32.dll")]static extern IntPtr GetAncestor(IntPtr h,uint which);
    static DockGrip grip;
    public static bool Available{get{return grip!=null&&grip.IsVisible&&!grip.dragging;}}
    readonly TextBlock value;
    readonly Popup tip;
    int current,start,wanted;
    double originY,dpi=1;
    bool dragging,reported,confirmed;
    readonly DispatcherTimer settle=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(850)};
    public static void Sync(){
        if(Data.QA||Desk.Ending)return;
        if(!DockEngine.Active){if(grip!=null)grip.Suspend();return;}
        try{
            if(grip==null){
                if(!File.Exists(DockProfile.Folder+DockProfile.FileName))return;
                grip=new DockGrip();
            }
            grip.Align();
        }catch(Exception ex){Data.Log("Dock edge "+ex.GetType().Name);}
    }
    DockGrip(){
        WindowStyle=WindowStyle.None;ShowInTaskbar=false;ShowActivated=false;ResizeMode=ResizeMode.NoResize;
        WindowStartupLocation=WindowStartupLocation.Manual;Title="微光 · 任务栏尺寸";
        Topmost=true;AllowsTransparency=true;Background=U.B("#01FFFFFF");Width=86;Height=9;
        Cursor=Cursors.SizeNS;UseLayoutRounding=true;
        // Alpha 1 on the window keeps layered-window hit testing. Draw no handle.
        Content=new Grid{Background=Brushes.Transparent};
        value=U.Center(U.Text("",13,"#FFFFFF",true));
        var card=U.Box(15,"#EE202833",value);card.Width=170;card.Height=34;
        card.BorderBrush=U.B("#65FFFFFF");card.BorderThickness=new Thickness(1);
        tip=new Popup{AllowsTransparency=true,Placement=PlacementMode.AbsolutePoint,Child=card,
            StaysOpen=true,IsHitTestVisible=false};
        MouseLeftButtonDown+=Down;
        MouseMove+=(s,e)=>{if(dragging)Preview(e);};
        MouseLeftButtonUp+=(s,e)=>{if(!dragging)return;Preview(e);EndDrag();if(wanted!=start)Commit(wanted);e.Handled=true;};
        MouseRightButtonDown+=(s,e)=>{if(dragging){EndDrag();e.Handled=true;}};
        PreviewKeyDown+=(s,e)=>{if(dragging&&e.Key==Key.Escape){EndDrag();e.Handled=true;}};
        LostMouseCapture+=(s,e)=>{if(dragging)EndDrag();};
        Closed+=(s,e)=>{settle.Stop();tip.IsOpen=false;};
        settle.Tick+=(s,e)=>{
            settle.Stop();Align();
            if(IsVisible&&wanted!=current)Desk.Notify("系统未应用新高度，请尝试退出微光桌面后重新打开。");
        };
    }
    void Idle(){tip.IsOpen=false;}
    void Hint(double y,string text){
        value.Text=text;tip.HorizontalOffset=Left+Width/2-85;
        tip.VerticalOffset=y-47;tip.IsOpen=true;
    }
    void Down(object sender,MouseButtonEventArgs e){
        e.Handled=true;
        if(settle.IsEnabled)return;
        if(e.ClickCount==2){Idle();if(current!=68)Commit(68);return;}
        if(!CaptureMouse())return;
        originY=Top+e.GetPosition(this).Y;start=wanted=current;dragging=true;
    }
    void Preview(MouseEventArgs e){
        double y=Top+e.GetPosition(this).Y;
        wanted=DockProfile.Height(start+(originY-y)*.5);
        if(wanted==start&&!tip.IsOpen)return;
        Hint(Math.Min(y,Top),"高度 "+wanted+"   ·   图标 "+DockProfile.Icon(wanted));
    }
    void EndDrag(){dragging=false;if(IsMouseCaptured)ReleaseMouseCapture();Idle();}
    void Commit(int h){
        try{
            DockProfile.Set(h);wanted=h;settle.Start();Data.Log("Dock request="+h);
        }catch(Exception ex){
            Data.Log("Dock save "+ex.Message);
            Desk.Notify("未能写入，请确认微光桌面可以写入本地配置。");
        }
    }
    void Align(){
        if(dragging||settle.IsEnabled)return;
        var tray=FindWindow("Shell_TrayWnd",null);Box r;
        if(tray==IntPtr.Zero||!GetWindowRect(tray,out r)||!Native.IsWindowVisible(tray)){
            Suspend();return;
        }
        dpi=System.Windows.Forms.Screen.PrimaryScreen.Bounds.Width/SystemParameters.PrimaryScreenWidth;
        int h=(int)Math.Round((r.bottom-r.top)/dpi),mid=(r.left+r.right)/2;
        var screen=System.Windows.Forms.Screen.PrimaryScreen.Bounds;
        if(h<52||h>96||Math.Abs(screen.Bottom-r.bottom)>2||Math.Abs(r.top-System.Windows.Forms.SystemInformation.WorkingArea.Bottom)>2){
            Suspend();return;
        }
        // Display only over the real, unobscured taskbar. No global mouse hook.
        var near=WindowFromPoint(new Pixel{x=mid+(int)(52*dpi),y=r.top+(int)(8*dpi)});
        bool clear=GetAncestor(near,2)==tray;
        if(!reported||current!=h){
            Data.Log("Dock edge bar="+h+" x="+mid+" y="+r.top+" clear="+clear);
            reported=true;
        }
        current=h;
        if(!clear){Suspend();return;}
        double l=mid/dpi-Width/2,t=r.top/dpi;
        if(Left!=l)Left=l;if(Top!=t)Top=t;
        if(WindowState==WindowState.Minimized)WindowState=WindowState.Normal;
        if(!IsVisible)Show();
        var center=WindowFromPoint(new Pixel{x=mid,y=r.top+(int)(4*dpi)});
        var self=new WindowInteropHelper(this).Handle;
        if(GetAncestor(center,2)==tray)Native.SetWindowPos(self,new IntPtr(-1),0,0,0,0,0x213);
        if(!confirmed&&center==self){confirmed=true;Data.Log("Dock edge ready");}
    }
    void Suspend(){if(IsVisible){Idle();Hide();}}
}
