using System;
using System.Windows;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using Windows.UI.Composition;
using Windows.UI.Composition.Desktop;
using System.Runtime.CompilerServices;

sealed class Backdrop{
 [ComImport,Guid("29E691FA-4567-4DCA-B319-D0F207EB6807"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface IDesktop{void CreateDesktopWindowTarget(IntPtr hwnd,[MarshalAs(UnmanagedType.Bool)]bool top,out IntPtr target);}
 [StructLayout(LayoutKind.Sequential)]struct Options{public int size,thread,apt;}
 [DllImport("CoreMessaging.dll")]static extern int CreateDispatcherQueueController(Options options,out IntPtr queue);
 [DllImport("dwmapi.dll")]static extern int DwmSetWindowAttribute(IntPtr h,int attribute,ref int data,int size);
 static Compositor comp;static IntPtr queue;
 static ConditionalWeakTable<Window,Backdrop> layer=new ConditionalWeakTable<Window,Backdrop>();
 DesktopWindowTarget target;SpriteVisual surface;CompositionRoundedRectangleGeometry outline;
 IntPtr host,front;
 [StructLayout(LayoutKind.Sequential)]struct RectI{public int l,t,r,b;}
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr CreateWindowEx(int style,string cls,string name,uint flags,int x,int y,int w,int h,IntPtr p,IntPtr menu,IntPtr instance,IntPtr args);
 [DllImport("user32.dll")]static extern bool DestroyWindow(IntPtr hwnd);
 [DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr hwnd,out RectI rect);
 [DllImport("user32.dll")]static extern bool IsIconic(IntPtr hwnd);
 [DllImport("user32.dll")]static extern IntPtr GetWindow(IntPtr h,int command);

 public static bool Aligned(Window w){
 Backdrop b;RectI a,c;
 return layer.TryGetValue(w,out b)&&Native.IsWindowVisible(b.host)&&GetWindow(b.front,2)==b.host&&GetWindowRect(b.front,out a)&&GetWindowRect(b.host,out c)&&a.Equals(c)&&b.surface.Clip!=null&&b.surface.IsVisible;}
 public static void EnsureAligned(Pane w){
    Backdrop b;
    if(Data.S.Glass&&layer.TryGetValue(w,out b)&&!Aligned(w))b.Sync();
 }
 public static IntPtr AnyHandle(Pane p){
    Backdrop b;return layer.TryGetValue(p,out b)?b.host:IntPtr.Zero;
 }
 public static IntPtr GlassHandle(Pane p){
    Backdrop b;
    return Data.S.Glass&&layer.TryGetValue(p,out b)&&Native.IsWindowVisible(b.host)?b.host:IntPtr.Zero;
 }
 void Sync(){
 if(host==IntPtr.Zero)return;
 RectI r;if(!Data.S.Glass||!Native.IsWindowVisible(front)||IsIconic(front)||!GetWindowRect(front,out r)){
 Native.SetWindowPos(host,IntPtr.Zero,0,0,0,0,0x97);return;}
 Native.SetWindowPos(host,front,r.l,r.t,r.r-r.l,r.b-r.t,0x250);
 }
 IntPtr Changed(IntPtr h,int msg,IntPtr wp,IntPtr lp,ref bool handled){if(msg==0x47&&!DesktopLayer.Batching&&!DesktopMount.Changing)Sync();return IntPtr.Zero;}
 void Close(){if(target!=null)target.Dispose();if(host!=IntPtr.Zero)DestroyWindow(host);host=IntPtr.Zero;}
 Backdrop(Window w){
 if(comp==null){
 if(queue==IntPtr.Zero)Marshal.ThrowExceptionForHR(CreateDispatcherQueueController(new Options{size=12,thread=2,apt=2},out queue));
 comp=new Compositor();}
 front=new WindowInteropHelper(w).Handle;
 var h=host=CreateWindowEx(0x082000A0,"STATIC","",0x80000000,0,0,1,1,IntPtr.Zero,IntPtr.Zero,IntPtr.Zero,IntPtr.Zero);
 if(h==IntPtr.Zero)throw new InvalidOperationException("Cannot create glass surface");
 try{int enable=1;
 if(w is Pane&&!Data.QA)DesktopLayer.DisableTransitions(h);
 Marshal.ThrowExceptionForHR(DwmSetWindowAttribute(h,17,ref enable,4));
 IntPtr t;((IDesktop)(object)comp).CreateDesktopWindowTarget(h,false,out t);
 try{target=(DesktopWindowTarget)Marshal.GetObjectForIUnknown(t);}finally{Marshal.Release(t);}
 surface=comp.CreateSpriteVisual();
 outline=comp.CreateRoundedRectangleGeometry();
 surface.Clip=comp.CreateGeometricClip(outline);
 surface.Brush=comp.CreateHostBackdropBrush();target.Root=surface;
 HwndSource.FromHwnd(front).AddHook(Changed);
 w.Closed+=(s,e)=>{layer.Remove(w);Close();};
 }catch{Close();throw;}
 }
 double left,top,density;
 public static void UpdateView(Pane w){
 Backdrop b;if(layer.TryGetValue(w,out b)&&b.density>0)w.Tilt.Project(w,b.left,b.top,b.density,b.surface);}
 public static bool Apply(Window w,double radius,double dpi){
 try{
 Backdrop b;
 if(!layer.TryGetValue(w,out b)){if(!Data.S.Glass)return false;b=new Backdrop(w);layer.Add(w,b);}
 var pane=w as Pane;
 double lip=pane==null?0:.50*Desk.Scale;
 double x=pane==null?0:pane.Pad+lip,y=pane==null?0:pane.Cap+lip;
 double width=pane==null?w.Width:pane.BodyWidth-2*lip,height=pane==null?w.Height:pane.BodyHeight-2*lip;
 b.surface.Offset=new Vector3((float)(x*dpi),(float)(y*dpi),0);
 b.surface.Size=b.outline.Size=new Vector2((float)(width*dpi),(float)(height*dpi));
 b.outline.CornerRadius=new Vector2((float)((radius-lip)*dpi));
 b.surface.Opacity=pane==null?1f:Data.S.Tint==0?.79f:Data.S.Tint==1?.975f:1f;
 b.left=x;b.top=y;b.density=dpi;
 if(pane!=null){UpdateView(pane);}
 b.surface.IsVisible=Data.S.Glass;b.Sync();return Data.S.Glass;
 }catch(Exception ex){Data.Log("backdrop "+ex.ToString());return false;}}
}













