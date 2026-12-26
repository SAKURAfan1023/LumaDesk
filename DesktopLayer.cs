using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;

// Explorer can move the desktop in front of ordinary windows without minimizing them.
// Keep each pane and its glass immediately above that surface, below ordinary apps.
static class DesktopLayer {
    const int Prev=3, Next=2;
    const uint Keep=0x213; // no move, no resize, no activation, no owner reorder
    static readonly IntPtr Bottom=new IntPtr(1);
    static readonly string name="LumaDesk.Anchor."+Guid.NewGuid().ToString("N");
    static Dictionary<string,Pane> panes;
    static IntPtr anchor,host,hook,reorder,desktop;
    static bool checking;
    public static bool Batching{get;private set;}
    [DllImport("user32.dll")]static extern IntPtr GetDesktopWindow();
    [DllImport("user32.dll")]static extern IntPtr BeginDeferWindowPos(int count);
    [DllImport("user32.dll")]static extern IntPtr DeferWindowPos(IntPtr batch,IntPtr h,IntPtr after,int x,int y,int w,int height,uint flags);
    [DllImport("user32.dll")]static extern bool EndDeferWindowPos(IntPtr batch);
    [DllImport("dwmapi.dll")]static extern int DwmSetWindowAttribute(IntPtr h,int attribute,ref int data,int size);
    public static void DisableTransitions(IntPtr h){
        int on=1;
        DwmSetWindowAttribute(h,3,ref on,4);
    }
    static bool showing,pending;
    static DispatcherTimer settle;
    static readonly EventProc foreground=OnForeground;
    delegate void EventProc(IntPtr h,uint ev,IntPtr window,int obj,int child,uint thread,uint ms);
    [DllImport("user32.dll")]static extern IntPtr SetWinEventHook(uint first,uint last,IntPtr module,EventProc cb,uint process,uint thread,uint flags);
    [DllImport("user32.dll")]static extern bool UnhookWinEvent(IntPtr h);
    [DllImport("user32.dll")]static extern IntPtr GetWindow(IntPtr h,int code);
    [DllImport("user32.dll")]static extern IntPtr GetAncestor(IntPtr h,uint flags);
    [DllImport("user32.dll")]static extern bool IsWindow(IntPtr h);
    [DllImport("user32.dll")]static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")]static extern bool DestroyWindow(IntPtr h);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr FindWindowEx(IntPtr parent,IntPtr after,string cls,string text);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr CreateWindowEx(int ex,string cls,string title,uint style,int l,int t,int w,int h,IntPtr parent,IntPtr menu,IntPtr inst,IntPtr param);
    [StructLayout(LayoutKind.Sequential)]struct XY{public int x,y;}
    [DllImport("user32.dll")]static extern IntPtr WindowFromPoint(XY pt);
    static IntPtr Handle(Window p){return new WindowInteropHelper(p).Handle;}
    static IntPtr Desktop(){
        var v=Native.View();
        return v==IntPtr.Zero?Native.GetShellWindow():GetAncestor(v,2);
    }
    public static void Start(Dictionary<string,Pane> windows){
        if(Data.QA)return;
        panes=windows;
        // This hidden, zero-size reference stays at the normal bottom even during Show Desktop.
        anchor=CreateWindowEx(0x08000080,"STATIC",name,0x80000000,0,0,0,0,IntPtr.Zero,IntPtr.Zero,IntPtr.Zero,IntPtr.Zero);
        if(anchor!=IntPtr.Zero)Native.SetWindowPos(anchor,Bottom,0,0,0,0,Keep);
        settle=new DispatcherTimer(DispatcherPriority.Normal){Interval=TimeSpan.FromMilliseconds(230)};
        settle.Tick+=(s,e)=>{settle.Stop();Check();if(showing)Report();};
        desktop=GetDesktopWindow();
        hook=SetWinEventHook(3,3,IntPtr.Zero,foreground,0,0,2);
        reorder=SetWinEventHook(0x8004,0x8004,IntPtr.Zero,foreground,0,0,2);
        Check();
        Data.Log("Desktop tracking host="+(host!=IntPtr.Zero)+" anchor="+(anchor!=IntPtr.Zero)+" event="+(hook!=IntPtr.Zero)+" reorder="+(reorder!=IntPtr.Zero));
    }
    public static void Stop(){
        panes=null;
        if(settle!=null)settle.Stop();
        if(hook!=IntPtr.Zero){UnhookWinEvent(hook);hook=IntPtr.Zero;}
        if(reorder!=IntPtr.Zero){UnhookWinEvent(reorder);reorder=IntPtr.Zero;}
        if(anchor!=IntPtr.Zero){DestroyWindow(anchor);anchor=IntPtr.Zero;}
    }
    static void OnForeground(IntPtr h,uint ev,IntPtr w,int obj,int child,uint thread,uint ms){
        if(panes==null||Desk.Ending||checking||DesktopMount.Changing)return;
        if(ev==0x8004){
            if(w!=desktop&&w!=host)return;
            if(showing==IsRaised())return;
        }else if(w!=host&&w!=Native.GetShellWindow()&&!showing)return;
        // The out-of-context callback runs on our dispatcher thread. Act before
        // returning to the message loop, including when Explorer activates first.
        try{
            Check(ev==3?"focus":"order",ms);
            if(ev==3&&w==host&&!showing&&!DesktopMount.Supported(host)){
                for(int i=0;i<5&&!IsRaised();i++)System.Threading.Thread.Sleep(1);
                Check("entry",ms);
            }
            if(ev==3)Request();
        }catch(Exception ex){Data.Log("Layer event "+ex.GetType().Name);}
    }
    static void Request(){
        if(pending||panes==null||Desk.Ending)return;
        pending=true;
        Desk.Later(()=>{
            pending=false;
            if(Desk.Ending||panes==null)return;
            Check();
            settle.Stop();settle.Start();
        });
    }
    static bool IsRaised(){
        if(host==IntPtr.Zero||!Native.IsWindowVisible(host))return false;
        if(anchor==IntPtr.Zero)return Native.GetForegroundWindow()==host;
        return GetWindow(host,Next)!=IntPtr.Zero&&FindWindowEx(IntPtr.Zero,host,"STATIC",name)==anchor;
    }
    // A tool window immediately preceding the desktop may itself be topmost.
    // HWND_TOP raises a normal window only within the non-topmost group.
    static void Place(IntPtr h){
        var before=showing?GetWindow(host,Prev):Bottom;
        if(before==h)return;
        if(showing&&before!=IntPtr.Zero&&(Native.GetWindowLong(before,-20)&8)!=0)before=IntPtr.Zero;
        Native.SetWindowPos(h,before,0,0,0,0,Keep);
    }
    public static void Lower(Window w){
        if(Desk.Lab||Desk.Ending||DesktopMount.Changing)return;
        if(panes!=null&&w is Pane&&DesktopMount.Attach((Pane)w,host,true))return;
        var h=Handle(w);if(h==IntPtr.Zero)return;
        if(panes!=null&&showing){Request();return;}
        Native.SetWindowPos(h,Bottom,0,0,0,0,Keep);
    }
    // Send all visible faces and the translucent surfaces as one z-order change.
    static bool MoveTogether(List<Pane> group){
        var after=showing?GetWindow(host,Prev):Bottom;
        while(showing&&after!=IntPtr.Zero&&group.Exists(p=>Handle(p)==after||Backdrop.GlassHandle(p)==after))
            after=GetWindow(after,Prev);
        if(showing&&after!=IntPtr.Zero&&(Native.GetWindowLong(after,-20)&8)!=0)after=IntPtr.Zero;
        var batch=BeginDeferWindowPos(group.Count*2);
        if(batch==IntPtr.Zero)return false;
        foreach(var p in group){
            var front=Handle(p);var glass=Backdrop.GlassHandle(p);
            batch=DeferWindowPos(batch,front,after,0,0,0,0,Keep);
            if(batch==IntPtr.Zero)return false;
            if(glass!=IntPtr.Zero){
                batch=DeferWindowPos(batch,glass,front,0,0,0,0,Keep);
                if(batch==IntPtr.Zero)return false;
            }
            if(showing)after=glass!=IntPtr.Zero?glass:front;
        }
        Batching=true;
        try{return EndDeferWindowPos(batch);}
        finally{Batching=false;}
    }
    public static void Check(string source="tick",uint ms=0){
        if(checking)return;
        checking=true;
        try{Repair(source,ms);}finally{checking=false;}
    }
    static void Repair(string source,uint ms){
        if(panes==null||Desk.Ending)return;
        var old=host;
        if(host==IntPtr.Zero||!IsWindow(host))host=Desktop();
        if(host==IntPtr.Zero)return;
        bool now=IsRaised(),changed=now!=showing||old!=host;
        showing=now;
        int attached=0;
        List<Pane> group=null;
        foreach(var p in panes.Values){
            if(!p.IsLoaded||p.Moving||!p.IsVisible||(Desk.Raised&&p.Id=="apps"))continue;
            var h=Handle(p);if(h==IntPtr.Zero)continue;
            bool minimized=p.WindowState==WindowState.Minimized||IsIconic(h);
            if(minimized)p.WindowState=WindowState.Normal;
            if(DesktopMount.Attach(p,host)){
                attached++;
                if(changed)Backdrop.EnsureAligned(p);
                continue;
            }
            if(!changed&&!minimized&&!showing)continue;
            if(changed||minimized||FindWindowEx(IntPtr.Zero,host,null,p.Title)==h){
                if(group==null)group=new List<Pane>(panes.Count);
                group.Add(p);
            }
            else Backdrop.EnsureAligned(p);
        }
        if(changed&&attached>0){
            Data.Log("Desktop owned="+attached+" show="+showing+" source="+source);
            if(showing&&!settle.IsEnabled)settle.Start();
        }
        if(group!=null){
            bool combined=MoveTogether(group);
            if(!combined)foreach(var p in group)Place(Handle(p));
            foreach(var p in group)Backdrop.EnsureAligned(p);
            int delay=ms==0?-1:unchecked(Environment.TickCount-(int)ms);
            Data.Log("Desktop show="+showing+" placed="+group.Count+" source="+source+" batch="+combined+" delayMs="+delay);
            if(changed&&showing&&!settle.IsEnabled)settle.Start();
        }
    }
    static void Report(){
        if(panes==null||Desk.Ending)return;
        int visible=0,hit=0,glass=0,top=0;
        foreach(var p in panes.Values){
            var h=Handle(p);
            if(!IsIconic(h)&&Native.IsWindowVisible(h))visible++;
            if(Backdrop.Aligned(p))glass++;
            if((Native.GetWindowLong(h,-20)&8)!=0)top++;
            var pt=p.PointToScreen(new Point(p.Width*.5,p.Height*.5));
            if(WindowFromPoint(new XY{x=(int)pt.X,y=(int)pt.Y})==h)hit++;
        }
        Data.Log("Desktop check panes="+panes.Count+" visible="+visible+" hit="+hit+" glass="+glass+" top="+top);
    }
}





