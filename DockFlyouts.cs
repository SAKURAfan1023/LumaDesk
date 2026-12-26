using System;
using System.Text;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Threading;

// Native taskbar popups can retain a right-edge anchor after their buttons move.
// Only adjust known shell surfaces opened from the bottom bar on the primary display.
static class DockFlyouts {
    const uint Show=0x8002,Uncloak=0x8018;
    delegate void EventProc(IntPtr hook,uint ev,IntPtr hwnd,int obj,int child,uint thread,uint ms);
    static readonly EventProc handler=Opened;
    static IntPtr showHook,uncloakHook;
    [StructLayout(LayoutKind.Sequential)] struct Point {public int x,y;}
    [StructLayout(LayoutKind.Sequential)] struct Box {public int l,t,r,b;}
    [DllImport("user32.dll")]static extern IntPtr SetWinEventHook(uint first,uint last,IntPtr mod,EventProc proc,uint pid,uint tid,uint flags);
    [DllImport("user32.dll")]static extern bool UnhookWinEvent(IntPtr hook);
    [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetClassName(IntPtr h,StringBuilder s,int n);
    [DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr h,out Box r);
    [DllImport("user32.dll")]static extern bool GetCursorPos(out Point p);
    [DllImport("user32.dll")]static extern IntPtr GetAncestor(IntPtr h,uint type);
    [DllImport("dwmapi.dll")]static extern int DwmGetWindowAttribute(IntPtr h,int key,out int val,int size);
    [DllImport("kernel32.dll")]static extern IntPtr OpenThread(uint access,bool inherit,uint tid);
    [DllImport("kernel32.dll")]static extern int GetThreadDescription(IntPtr thread,out IntPtr ptr);
    [DllImport("kernel32.dll")]static extern IntPtr LocalFree(IntPtr p);
    [DllImport("kernel32.dll")]static extern bool CloseHandle(IntPtr h);
    public static void Start(){
        if(Data.QA||showHook!=IntPtr.Zero)return;
        showHook=SetWinEventHook(Show,Show,IntPtr.Zero,handler,0,0,2);
        uncloakHook=SetWinEventHook(Uncloak,Uncloak,IntPtr.Zero,handler,0,0,2);
        Data.Log("Dock popups show="+(showHook!=IntPtr.Zero)+" uncloak="+(uncloakHook!=IntPtr.Zero));
    }
    public static void Stop(){
        if(showHook!=IntPtr.Zero)UnhookWinEvent(showHook);
        if(uncloakHook!=IntPtr.Zero)UnhookWinEvent(uncloakHook);
        showHook=uncloakHook=IntPtr.Zero;
    }
    static string CoreSurface(uint pid,uint thread){
        using(var p=Process.GetProcessById((int)pid)){
            if(!p.ProcessName.Equals("ShellExperienceHost",StringComparison.OrdinalIgnoreCase))return null;
        }
        var t=OpenThread(0x800,false,thread);if(t==IntPtr.Zero)return null;
        IntPtr s=IntPtr.Zero;
        try{
            if(GetThreadDescription(t,out s)!=0)return null;
            string name=Marshal.PtrToStringUni(s);
            return name=="QuickActions"?"quick":name=="ActionCenter"?"calendar":null;
        }finally{if(s!=IntPtr.Zero)LocalFree(s);CloseHandle(t);}
    }
    static string Kind(IntPtr h,uint pid,uint thread){
        var buf=new StringBuilder(96);GetClassName(h,buf,buf.Capacity);
        string cls=buf.ToString();
        if(cls=="Windows.UI.Core.CoreWindow")return CoreSurface(pid,thread);
        if(cls=="ControlCenterWindow"){
            using(var p=Process.GetProcessById((int)pid))
                return p.ProcessName.Equals("ShellHost",StringComparison.OrdinalIgnoreCase)?"quick":null;
        }
        uint explorer;GetWindowThreadProcessId(Native.GetShellWindow(),out explorer);
        if(pid!=explorer)return null;
        switch(cls){
            case "TopLevelWindowForOverflowXamlIsland":return "overflow";
            case "Shell_InputSwitchTopLevelWindow":return "language";
            case "TaskListThumbnailWnd":return "previews";
            default:return null;
        }
    }
    internal static int Target(int x,int width,int left,int right,int gap){
        return Math.Max(left+gap,Math.Min(right-gap-width,x-width/2));
    }
    static IntPtr last;
    static int stamp;
    static void Opened(IntPtr hook,uint ev,IntPtr h,int obj,int child,uint tid,uint time){
        if(obj!=0||child!=0||h==IntPtr.Zero||Desk.Ending||!DockGrip.Available)return;
        try{
            Point click;
            if(!GetCursorPos(out click))return;
            var area=System.Windows.Forms.SystemInformation.WorkingArea;
            var screen=System.Windows.Forms.Screen.PrimaryScreen.Bounds;
            if(click.y<area.Bottom||!screen.Contains(click.x,click.y)||GetAncestor(h,2)!=h)return;
            uint pid;
            uint thread=GetWindowThreadProcessId(h,out pid);
            string kind=Kind(h,pid,thread);
            if(kind==null)return;
            int now=Environment.TickCount;
            if(h==last&&unchecked((uint)(now-stamp))<220)return;
            last=h;stamp=now;
            int gap=Math.Max(4,(screen.Bottom-area.Bottom)/10);
            var check=new DispatcherTimer(DispatcherPriority.Normal);
            // Windhawk handles these before display. Only observe their geometry here.
            bool observeOnly=kind=="overflow"||kind=="language";
            int step=0;bool moved=false;
            int firstStep=-1,firstLeft=0,firstTop=0;
            bool firstAligned=false,changed=false;
            Action align=()=>{
                uint owner;Box r;int cloaked;
                if(Desk.Ending||!DockGrip.Available||GetWindowThreadProcessId(h,out owner)!=thread||owner!=pid||
                    !Native.IsWindowVisible(h)||!GetWindowRect(h,out r)||
                    (DwmGetWindowAttribute(h,14,out cloaked,4)==0&&cloaked!=0))return;
                int w=r.r-r.l,ht=r.b-r.t;
                if(w<32||w>=area.Width-2*gap||ht<24||ht>area.Height||r.r<=area.Left||r.l>=area.Right)return;
                if(r.b<area.Bottom-160||r.t>=screen.Bottom)return;
                int x=Target(click.x,w,area.Left,area.Right,gap);
                int y=r.b>area.Bottom?Math.Max(area.Top,area.Bottom-ht-gap):r.t;
                bool outside=click.x<r.l||click.x>=r.r;
                bool far=Math.Abs(r.l-x)>Math.Max(48,w/4);
                if(kind=="previews"&&!outside)far=false;
                bool aligned=!outside&&!far&&y==r.t;
                if(firstStep<0){firstStep=step;firstLeft=r.l;firstTop=r.t;firstAligned=aligned;}
                if(firstLeft!=r.l||firstTop!=r.t)changed=true;
                if(!observeOnly&&!aligned&&step<3){
                    if(Native.SetWindowPos(h,IntPtr.Zero,x,y,0,0,0x4215))moved=true;
                }
                if(step==3)Data.Log("Dock popup "+kind+" moved="+moved+" aligned="+aligned+
                    " firstSample="+firstStep+" firstAligned="+firstAligned+" changed="+changed+
                    " dx="+(r.l-x)+" dy="+(r.t-y));
            };
            check.Interval=TimeSpan.FromMilliseconds(55);
            check.Tick+=(s,e)=>{
                step++;if(step==3)check.Stop();
                try{align();}catch{check.Stop();}
            };
            align();check.Start();
        }catch(Exception){}
    }
}

