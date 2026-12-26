using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Input;
using System.Runtime.InteropServices;
using System.Windows.Threading;
using Microsoft.Win32;
using System.Windows.Media.Imaging;

static class Native{
 [DllImport("user32.dll")]public static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int w,int he,uint flag);
 [DllImport("user32.dll")]public static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")]public static extern IntPtr GetShellWindow();
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr FindWindowEx(IntPtr p,IntPtr a,string cls,string name);
 [DllImport("user32.dll")]public static extern bool IsWindowVisible(IntPtr h);
 [DllImport("user32.dll")]static extern IntPtr SendMessageTimeout(IntPtr h,int msg,IntPtr w,IntPtr l,uint flags,uint timeout,out IntPtr result);
 [DllImport("user32.dll")]public static extern int GetWindowLong(IntPtr h,int i);
 [DllImport("user32.dll")]public static extern int SetWindowLong(IntPtr h,int i,int v);
 [DllImport("user32.dll")]public static extern bool RegisterHotKey(IntPtr h,int id,uint mod,uint key);
 [DllImport("user32.dll")]public static extern bool UnregisterHotKey(IntPtr h,int id);
 public static IntPtr View(){IntPtr p=GetShellWindow(),v=FindWindowEx(p,IntPtr.Zero,"SHELLDLL_DefView",null);if(v!=IntPtr.Zero)return v;
 IntPtr w=IntPtr.Zero;while((w=FindWindowEx(IntPtr.Zero,w,"WorkerW",null))!=IntPtr.Zero){v=FindWindowEx(w,IntPtr.Zero,"SHELLDLL_DefView",null);if(v!=IntPtr.Zero)return v;}return IntPtr.Zero;}
 public static bool DesktopForeground(){IntPtr f=GetForegroundWindow();return f==GetShellWindow()||f==IntPtr.Zero||FindWindowEx(f,IntPtr.Zero,"SHELLDLL_DefView",null)!=IntPtr.Zero;}
 public static bool IconsVisible(){var v=View();if(v==IntPtr.Zero)return false;var l=FindWindowEx(v,IntPtr.Zero,"SysListView32",null);return l!=IntPtr.Zero&&(GetWindowLong(l,-16)&0x10000000)!=0;}
 public static bool SetIcons(bool visible){var h=View();if(h==IntPtr.Zero)return false;
 if(IconsVisible()!=visible){IntPtr n;SendMessageTimeout(h,0x111,new IntPtr(0x7402),IntPtr.Zero,2,1200,out n);}return IconsVisible()==visible;}
 public static bool Finish(Window w,double radius){
 var helper=new WindowInteropHelper(w);var h=helper.Handle;if(h==IntPtr.Zero)return false;
 if(!Desk.Lab)SetWindowLong(h,-20,(GetWindowLong(h,-20)|0x80)&~0x40000);
 var a=PresentationSource.FromVisual(w);double d=a==null?1:a.CompositionTarget.TransformToDevice.M11;
 return Backdrop.Apply(w,radius,d); }
 public static void Bottom(Window w){DesktopLayer.Lower(w);}
}
static class U{
 public const string Ink="#161924",Muted="#363A49",Accent="#0864CE",Face="Segoe UI Variable Text, Noto Sans SC, Microsoft YaHei UI",Display="Segoe UI Variable Display, Noto Sans SC, Microsoft YaHei UI";
 public static Color Col(string c){return (Color)ColorConverter.ConvertFromString(c);}
 public static SolidColorBrush B(string c){var b=new SolidColorBrush(Col(c));b.Freeze();return b;}
 public static LinearGradientBrush Grad(string a,string b,double deg=60){return new LinearGradientBrush(Col(a),Col(b),deg);}
 public static TextBlock Text(string s,double size=14,string col=Ink,bool bold=false,string font=Face){
 var t=new TextBlock{Text=s,FontFamily=new FontFamily(size>=19&&font==Face?Display:font),FontSize=size,Foreground=B(col),FontWeight=bold?(font==Face?FontWeights.Medium:FontWeights.SemiBold):FontWeights.Normal,VerticalAlignment=VerticalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis};TextOptions.SetTextFormattingMode(t,TextFormattingMode.Ideal);TextOptions.SetTextRenderingMode(t,TextRenderingMode.Grayscale);System.Windows.Documents.Typography.SetKerning(t,true);return t;}
 public static FrameworkElement Glyph(string code,double size=17,string color=Ink){return new Grid{Children={Center(Marks.Symbol(code,size,color))}};}
 public static void Add(Panel p,FrameworkElement f,double x,double y,double w=Double.NaN,double h=Double.NaN){if(!Double.IsNaN(w))f.Width=w;if(!Double.IsNaN(h))f.Height=h;Canvas.SetLeft(f,x);Canvas.SetTop(f,y);p.Children.Add(f);}
 public static T Center<T>(T t)where T:FrameworkElement{t.VerticalAlignment=VerticalAlignment.Center;t.HorizontalAlignment=HorizontalAlignment.Center;return t;}
 public static Border Box(double r,string col,UIElement child=null){return new Border{Child=child,CornerRadius=new CornerRadius(r),Background=B(col)};}
 public static Border Click(UIElement child,Action fn,string tip="",string color="#00FFFFFF",double radius=13,string hover="#CDFFFFFF"){
 var q=Box(radius,color,child);q.Cursor=Cursors.Hand;if(tip!="")q.ToolTip=tip;
 var idle=B(color);var over=B(hover);
 q.MouseEnter+=(s,e)=>{if(!(Window.GetWindow(q) is Pane))q.Background=over;};
 q.MouseLeave+=(s,e)=>{if(q.Background==over)q.Background=idle;};
 q.MouseLeftButtonDown+=(s,e)=>{e.Handled=true;q.Opacity=.68;};
 q.MouseLeave+=(s,e)=>q.Opacity=1;
 q.MouseLeftButtonUp+=(s,e)=>{e.Handled=true;if(q.Opacity<.99){q.Opacity=1;fn();}};
 return q;}
 public static Border Btn(string glyph,Action action,string tip,string fill="#20FFFFFF",double size=16){
 var q=Click(Center(Glyph(glyph,size)),action,tip,"#0DFFFFFF",20,"#86FFFFFF");
 return q;}
 // A single foreground surface. The native window compositor supplies all background blur.
 public static Border Glass(UIElement child,double radius=30){
 int t=Data.S.Tint;
 var bg=t==0?Grad("#52FFFFFF","#27ECF6FF",68):t==2?Grad("#B5FFFFFF","#8BF1F6FF",68):Grad("#70FFFFFF","#5BF1F6FF",68);
 var rim=new LinearGradientBrush{StartPoint=new Point(.09,0),EndPoint=new Point(.85,1)};
 string[] colors={"#FFFFFFFF","#6BFFFFFF","#29FFFFFF","#A4FFFFFF","#F0FFFFFF"};
 for(int i=0;i<colors.Length;i++)rim.GradientStops.Add(new GradientStop(Col(colors[i]),i*.25));
 var g=new Grid();
 g.Children.Add(new Border{CornerRadius=new CornerRadius(radius),Background=bg});
 g.Children.Add(new Border{CornerRadius=new CornerRadius(radius-1),Margin=new Thickness(1),BorderThickness=new Thickness(1.4),BorderBrush=Grad("#42FFFFFF","#30253450",68)});
 g.Children.Add(child);
 g.Children.Add(new Border{CornerRadius=new CornerRadius(radius),BorderThickness=new Thickness(1.25),BorderBrush=rim,IsHitTestVisible=false});
 return new Border{Child=g,CornerRadius=new CornerRadius(radius),Background=Brushes.Transparent};}
 public static void Shadow(UIElement el,double blur=12,double off=3,double opacity=.18){el.Effect=new DropShadowEffect{Color=Col("#25385A"),BlurRadius=blur,ShadowDepth=off,Opacity=opacity,Direction=270};}
 public static MenuItem Menu(ItemsControl m,string title,Action fn){var x=new MenuItem{Header=title,Padding=new Thickness(9,6,10,6)};x.Click+=(s,e)=>fn();m.Items.Add(x);return x;}
 public static ContextMenu MenuBox(){return new ContextMenu{FontFamily=new FontFamily(Face),FontSize=14,Padding=new Thickness(5),MinWidth=154};}
 public static void ShowMenu(FrameworkElement target,ContextMenu menu){menu.PlacementTarget=target;menu.Placement=System.Windows.Controls.Primitives.PlacementMode.MousePoint;menu.IsOpen=true;}
 public static void Drag(Border box,string key,Action<string> drop){
 box.Tag=drop;
 Point start=new Point(),anchor=new Point();bool moved=false;
 box.PreviewMouseLeftButtonDown+=(s,e)=>{start=e.GetPosition(null);anchor=e.GetPosition((IInputElement)box.Parent);moved=false;box.CaptureMouse();};
 box.PreviewMouseMove+=(s,e)=>{
 if(!box.IsMouseCaptured||e.LeftButton!=MouseButtonState.Pressed)return;
 if(!moved&&(e.GetPosition(null)-start).Length<6)return;
 moved=true;box.Opacity=.57;box.Cursor=Cursors.SizeAll;
 var offset=e.GetPosition((IInputElement)box.Parent)-anchor;
 box.RenderTransform=new TranslateTransform(offset.X,offset.Y);Panel.SetZIndex(box,10);};
 box.LostMouseCapture+=(s,e)=>{box.RenderTransform=Transform.Identity;Panel.SetZIndex(box,0);box.Cursor=Cursors.Hand;};
 box.PreviewMouseLeftButtonUp+=(s,e)=>{
 if(!box.IsMouseCaptured)return;
 bool reorder=moved||(e.GetPosition(null)-start).Length>=6;
 box.ReleaseMouseCapture();
 if(!reorder)return;
 e.Handled=true;box.Opacity=1;
 var parent=box.Parent as Panel;if(parent==null)return;
 var p=e.GetPosition(parent);
 foreach(var target in parent.Children.OfType<Border>()){
 var accept=target.Tag as Action<string>;if(accept==null||target==box)continue;
 var pos=target.TranslatePoint(new Point(),parent);
 if(new Rect(pos,target.RenderSize).Contains(p)){accept(key);break;}}
 };}
 public static void Sort(List<string> list,string key,string dst){int b=list.IndexOf(dst);if(b<0||key==dst)return;list.Remove(key);list.Insert(Math.Min(b,list.Count),key);Data.Save();}
 public static void Snap(FrameworkElement root,string file){
 int w=(int)Math.Ceiling(root.ActualWidth),h=(int)Math.Ceiling(root.ActualHeight);if(w==0||h==0)return;
 var r=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);r.Render(root);var e=new PngBitmapEncoder();e.Frames.Add(BitmapFrame.Create(r));using(var f=File.Create(file))e.Save(f);}
}
class Pane:Window{
 public bool Acrylic; public readonly Perspective Tilt=new Perspective();
 public string Id;public Canvas C;public double W,H;public Action<DateTime> Tick;public bool Moving;public Action Repaint;
 public Pane(string id){Id=id;WindowStyle=WindowStyle.None;ShowInTaskbar=false;ResizeMode=ResizeMode.NoResize;AllowsTransparency=true;Background=Brushes.Transparent;ShowActivated=false;WindowStartupLocation=WindowStartupLocation.Manual;Title="微光 · "+Desk.Titles[id];if(Desk.Lab)ShowInTaskbar=true;UseLayoutRounding=true;
 TextOptions.SetTextFormattingMode(this,TextFormattingMode.Ideal);TextOptions.SetTextRenderingMode(this,TextRenderingMode.Grayscale);
 SourceInitialized+=(s,e)=>{
    Acrylic=Native.Finish(this,30*Desk.Scale);
    if(!Data.QA){
        var h=new WindowInteropHelper(this).Handle;
        DesktopLayer.DisableTransitions(h);
        HwndSource.FromHwnd(h).AddHook(KeepOnDesktop);
    }
 }; 
 StateChanged+=(s,e)=>{if(WindowState==WindowState.Minimized&&!Desk.Ending){Dispatcher.BeginInvoke(new Action(()=>{if(!Desk.Ending&&IsLoaded){WindowState=WindowState.Normal;Native.Bottom(this);}}));}};
 Closing+=(s,e)=>{if(!Desk.Ending&&!Desk.Rebuilding){e.Cancel=true;Desk.Later(()=>Desk.Toggle(Id));}};
 MouseLeftButtonDown+=(s,e)=>{if(Data.S.Lock||e.Handled||Desk.Raised||e.LeftButton!=MouseButtonState.Pressed)return;
 if(e.OriginalSource is System.Windows.Controls.Primitives.TextBoxBase)return;
 e.Handled=true;Moving=true;try{DragMove();}catch{}finally{Moving=false;}Desk.Place(this,true);};
 MouseRightButtonUp+=(s,e)=>{if(!e.Handled){e.Handled=true;Desk.Menu(this);}};
 Deactivated+=(s,e)=>{if(!Desk.Raised&&!Moving&&IsVisible)Native.Bottom(this);};
 }
 IntPtr KeepOnDesktop(IntPtr hwnd,int message,IntPtr wp,IntPtr lp,ref bool handled){
    if(message==0x112&&(wp.ToInt64()&0xFFF0)==0xF020&&!Desk.Ending)handled=true;
    return IntPtr.Zero;
 }
 public static double MarginX{get{return Math.Ceiling(Math.Max(28,Desk.Work.Width*.016));}} public double Pad,Cap,BodyWidth,BodyHeight;
 public double X{get{return Left+Pad;}set{Left=value-Pad;}}
 public double Y{get{return Top+Cap;}set{Top=value-Cap;}}
 public void Init(double w,double h){
 W=w;H=h;Tick=null;C=new Canvas{Width=w,Height=h,Background=Brushes.Transparent};
 BodyWidth=Math.Ceiling(w*Desk.Scale);BodyHeight=Math.Ceiling(h*Desk.Scale);
 Pad=MarginX;double vertical=Math.Ceiling(Desk.Work.Height*.064)+12;Cap=vertical;
 Width=BodyWidth+2*Pad;Height=BodyHeight+vertical+Cap;
 Content=Crystal.Frame(this);
 if(IsLoaded){Desk.Clamp(this);Acrylic=Native.Finish(this,30*Desk.Scale);}}
 public void Put(FrameworkElement o,double x,double y,double w=Double.NaN,double h=Double.NaN){U.Add(C,o,x,y,w,h);}
 public void Header(string title,string symbol,string color=U.Accent){Put(U.Glyph(symbol,19,U.Ink),22,16,24,26);Put(U.Text(title,16,U.Ink,true),51,18.5,W-105,26);Put(U.Btn("\uE712",()=>Desk.Menu(this),"组件选项","#35FFFFFF"),W-51,14,31,31);}
}

