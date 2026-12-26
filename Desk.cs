using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Forms=System.Windows.Forms;
using Microsoft.Win32;
using D=System.Drawing;
partial class Desk{
 public static readonly Dictionary<string,string> Titles=new Dictionary<string,string>{
 {"apps","应用"},{"clock","时钟"},{"system","系统与电量"},{"games","游戏库"},{"places","常用位置"}};
 static Dictionary<string,Pane> widgets=new Dictionary<string,Pane>();
 static Application app;static Forms.NotifyIcon tray;
 static DispatcherTimer timer,scan;static Window settings;
 static List<FileSystemWatcher> watchers=new List<FileSystemWatcher>();
 static Mutex one;static EventWaitHandle wake,restore;
 public static double Scale=1;
 public static bool Ending,Rebuilding,Raised,Lab;
 static bool overlay,owns;static IntPtr appHandle; static bool registered;
 static int count=0; static string lastDate="";
 public static void Later(Action fn){app.Dispatcher.BeginInvoke(fn);}

 public static Rect Work{get{return SystemParameters.WorkArea;}}
 static void MainTick(){
 var now=DateTime.Now;
  if(lastDate!=now.ToString("yyyyMMdd")){lastDate=now.ToString("yyyyMMdd");Data.Log("layout ok  "+Native.IconsVisible()+" visible icons,  cpu "+Stats.Cpu+" gpu "+Stats.Gpu+" ram "+Stats.Ram);}
 if(widgets.ContainsKey("system"))Stats.Update();
 foreach(var w in widgets.Values)if(w.Tick!=null)w.Tick(now);
 DockControl.Tick();DesktopLayer.Check();DockGrip.Sync();
 if(count%10==0&&!Data.QA&&owns&&Native.IconsVisible()){owns=false;Data.Log("Explorer icons visible by user choice");}
 count++;
 }
 public static void Notify(string msg){if(tray!=null)tray.ShowBalloonTip(2600,"微光桌面",msg,Forms.ToolTipIcon.Info);}
 public static void Clamp(Pane w){var s=Work;if(!double.IsNaN(w.X))w.X=Math.Round(Math.Max(s.Left,Math.Min(s.Right-w.BodyWidth,w.X)));if(!double.IsNaN(w.Y))w.Y=Math.Round(Math.Max(s.Top+0,Math.Min(s.Bottom-w.BodyHeight,w.Y)));}
 public static void Place(Pane w,bool user){
 Rect s=Work;double mx=Math.Round(Math.Max(24*Scale,Math.Min(34*Scale,s.Width*.022))),my=Math.Round(Math.Min(s.Height*.063,76*Scale));
 double gap=Math.Round(20*Scale);double l=mx+s.Left,t=my+s.Top;
 if(user){foreach(var o in widgets.Values.Where(x=>x!=w)){double[] xs={o.X,o.X+o.BodyWidth-w.BodyWidth,o.X+o.BodyWidth+gap,o.X-w.BodyWidth-gap};double[] ys={o.Y,o.Y+o.BodyHeight+gap,o.Y-w.BodyHeight-gap,o.Y+o.BodyHeight-w.BodyHeight};foreach(double x in xs)if(Math.Abs(w.X-x)<10)w.X=x;foreach(double y in ys)if(Math.Abs(w.Y-y)<10)w.Y=y;}
 Clamp(w);Data.S.XY[w.Id]=new Place{X=(w.X-s.X)/Math.Max(1,s.Width-w.BodyWidth),Y=(w.Y-s.Y)/Math.Max(1,s.Height-w.BodyHeight)};ArrangeColumn();Data.Save();return;}
 if(Data.S.XY.ContainsKey(w.Id)){var p=Data.S.XY[w.Id];w.X=s.Left+p.X*(s.Width-w.BodyWidth);w.Y=s.Top+p.Y*(s.Height-w.BodyHeight);Clamp(w);return;}
 bool right=w.Id=="apps"||w.Id=="games";
 if(right){l=s.Right-mx-w.BodyWidth;if(w.Id=="games")t+=Math.Ceiling(432*Scale)+gap;}
 else if(w.Id=="system")t+=Math.Ceiling(184*Scale)+gap;
 else if(w.Id=="places"){
    Pane above;
    if(widgets.TryGetValue("system",out above)||widgets.TryGetValue("clock",out above)){
        l=above.X;t=above.Y+above.BodyHeight+gap;
    }
 }
 w.X=l;w.Y=t;Clamp(w);}
 static void ArrangeColumn(){
    Pane w;

    if(widgets.TryGetValue("places",out w)&&!Data.S.XY.ContainsKey("places"))Place(w,false);
    Perspective.Arrange(widgets);
 }
 static Pane NewPane(string id){
 var w=new Pane(id);widgets[id]=w;w.Repaint=()=>Widgets.Paint(w);
 w.Repaint();if(w.Tick!=null)w.Tick(DateTime.Now);Place(w,false);w.Show();Native.Bottom(w);w.Tilt.Layout(w);
 if(id=="apps"){appHandle=new WindowInteropHelper(w).Handle;var src=HwndSource.FromHwnd(appHandle);src.AddHook(Hook);
 if(!Data.QA)registered=Native.RegisterHotKey(appHandle,900,0x4003,0x20);}

 return w;}
 static IntPtr Hook(IntPtr hwnd,int msg,IntPtr wp,IntPtr lp,ref bool h){if(msg==0x312&&wp.ToInt32()==900){h=true;Later(Raise);}return IntPtr.Zero;}
 public static void Raise(){var w=widgets["apps"];Raised=!Raised;if(Raised)DesktopMount.Float(w);w.Topmost=Raised;Launcher.Apps(w);if(Raised){w.Activate();}else Native.Bottom(w);}
 public static void Refresh(string id){Pane w;if(widgets.TryGetValue(id,out w)){w.Repaint();if(w.Tick!=null)w.Tick(DateTime.Now);}}
 public static void RefreshApps(){Refresh("apps");Refresh("games");}
 static void Reflow(){
 var area=Work;Scale=Math.Min(Data.S.Scale,Math.Min((area.Height-10)/820d,(area.Width-20)/(Data.S.Cols*100+484d)));
 Scale=Math.Max(.55,Scale);
 // Migrate the former two windows once. Stored Y is relative to the usable height.
 if(Data.S.Cards.Remove("battery")){
    if(!Data.S.Cards.Contains("system"))Data.S.Cards.Add("system");
    Place saved;
    if(Data.S.XY.TryGetValue("system",out saved)){
       double oldRange=area.Height-Math.Ceiling(202*Scale);
       double newRange=area.Height-Math.Ceiling(Activity.Height*Scale);
       saved.Y=Math.Min(1,saved.Y*oldRange/Math.Max(1,newRange));
    }
    Data.S.XY.Remove("battery");
    Data.Save();
 }
 Data.S.Cards.RemoveAll(id=>!Titles.ContainsKey(id));
 foreach(string id in Data.S.Cards.ToArray()){if(!Titles.ContainsKey(id))continue;
 if(!widgets.ContainsKey(id)){NewPane(id);continue;}var w=widgets[id];Refresh(w.Id);Place(w,false);}
 ArrangeColumn();
 }
 public static void Toggle(string id){
 if(id=="apps"){Settings();return;}
 if(widgets.ContainsKey(id)){Rebuilding=true;try{widgets[id].Close();widgets.Remove(id);Data.S.Cards.Remove(id);}finally{Rebuilding=false;}}
 else{Data.S.Cards.Add(id);NewPane(id);}ArrangeColumn();Data.Save();if(settings!=null)SettingsBody();}
 public static void Menu(Pane w){
 var m=U.MenuBox();U.Menu(m,"自定义桌面",Settings);
 if(w.Id=="apps"){U.Menu(m,"添加应用或文件",Launcher.Pick);U.Menu(m,"打开桌面文件夹",()=>Data.Open(Data.User));U.Menu(m,"重新扫描快捷方式",()=>{Catalog.Read();RefreshApps();});}
 U.Menu(m,Data.S.Lock?"解锁位置":"锁定位置",()=>{Data.S.Lock=!Data.S.Lock;Data.Save();});
 if(w.Id!="apps")U.Menu(m,"收起「"+Titles[w.Id]+"」",()=>Toggle(w.Id));
 m.Items.Add(new Separator());U.Menu(m,"恢复 Windows 桌面并退出",()=>Stop(true));U.ShowMenu(w,m);}
 static void BringSettings(){if(settings!=null){settings.Activate();return;}Settings();}
 public static void Settings(){
 if(settings!=null){settings.Activate();return;}
 var w=new Window{Title="微光桌面 · 自定义",Width=490,Height=589,WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,Background=Brushes.Transparent,AllowsTransparency=true,ShowInTaskbar=Lab,Topmost=true,WindowStartupLocation=WindowStartupLocation.CenterScreen};
 settings=w;w.Closed+=(s,e)=>settings=null;w.KeyDown+=(s,e)=>{if(e.Key==Key.Escape)w.Close();};w.MouseLeftButtonDown+=(s,e)=>{if(!e.Handled&&e.LeftButton==MouseButtonState.Pressed)w.DragMove();};SettingsBody();w.Show();Native.Finish(w,30*settingsScale);w.Activate();}
 static double settingsScale;
 static void SettingsBody(){
 var w=settings;if(w==null)return;
 var c=new Canvas{Width=490,Height=589,Background=Brushes.Transparent};settingsScale=Math.Min(1,(Work.Height-12)/589);w.Width=490*settingsScale;w.Height=589*settingsScale;
 Action<FrameworkElement,double,double,double,double> put=(obj,x,y,ww,hh)=>U.Add(c,obj,x,y,ww,hh);
 put(U.Text("自定义桌面",22,U.Ink,true),26,17,218,38);
 put(U.Btn("\uE711",w.Close,"完成","#9FFFFFFF"),432,19,34,34);
 put(U.Text("显示组件",15,U.Muted,true),26,67,100,26);
 put(U.Click(U.Center(U.Text("＋ 添加应用",13,U.Accent,true)),()=>{w.Close();Launcher.Pick();},"添加应用、快捷方式或其他文件","#95FFFFFF"),344,65,120,30);
 var icons=new Dictionary<string,string>{{"clock","\uE823"},{"system","\uE9D9"},{"games","\uE7FC"},{"places","\uE8B7"}};
 int index=0;
 foreach(var pair in icons){
 string id=pair.Key;bool on=widgets.ContainsKey(id);const double rowWidth=214;var row=new Canvas{Width=rowWidth,Height=42};
 U.Add(row,U.Glyph(pair.Value,17,on?U.Accent:U.Muted),13,8,23,26);
 U.Add(row,U.Text(Titles[id],14,U.Ink,on),42,8,126,26);
 U.Add(row,U.Glyph(on?"\uE73E":"\uE710",14,on?U.Accent:U.Muted),rowWidth-33,9,20,24);
 var b=U.Click(row,()=>Toggle(id),on?"收起组件":"显示组件",on?"#DBFFFFFF":"#58FFFFFF",14);
 put(b,25+(index%2)*226,105+(index/2)*49,rowWidth,42);index++;}
 Action<string,string[],int,int,Action<int>> line=(name,vals,selected,top,choose)=>{
 put(U.Text(name,14,U.Muted),27,top,120,34);double ww=317d/vals.Length;for(int i=0;i<vals.Length;i++){int n=i;bool active=i==selected;
 var b=U.Click(U.Center(U.Text(vals[n],13,active?"#FFFFFF":U.Ink,active)),()=>{choose(n);Data.Save();Reflow();SettingsBody();Native.Finish(w,30*settingsScale);},vals[n],active?U.Accent:"#99FFFFFF",13,active?"#358BFD":"#FCFFFFFF");
 put(b,149+n*ww,top,ww-5,34);}};
 line("应用列数",new[]{"3 列","4 列","5 列"},Data.S.Cols-3,213,i=>Data.S.Cols=i+3);
 double[] scale={.85,1,1.15,1.3};line("整体尺寸",new[]{"小","标准","大","特大"},Array.IndexOf(scale,Data.S.Scale),257,i=>Data.S.Scale=scale[i]);
 line("玻璃质感",new[]{"通透","柔雾","凝白"},Data.S.Tint,301,i=>Data.S.Tint=i);
 line("时钟背景",new[]{"随时间","晴昼","月夜"},Data.S.Style,345,i=>Data.S.Style=i);
 line("固定倾角",new[]{"关闭","轻微","明显"},Data.S.Depth,389,i=>Data.S.Depth=i);
 Action<string,bool,double,Action> cb=(t,on,x,fn)=>{var b=U.Click(U.Center(U.Text((on?"✓  ":"")+t,13,on?U.Accent:U.Muted,true)),()=>{fn();Data.Save();SettingsBody();},t,on?"#D7FFFFFF":"#65FFFFFF");put(b,x,445,139,35);};
 cb("登录自启",!Data.QA&&Data.Auto,25,()=>{if(!Data.QA)Data.Auto=!Data.Auto;});cb("锁定位置",Data.S.Lock,175,()=>Data.S.Lock=!Data.S.Lock);
 cb("背景模糊",Data.S.Glass,325,()=>{Data.S.Glass=!Data.S.Glass;Reflow();Native.Finish(w,30*settingsScale);});
 put(U.Click(U.Center(U.Text("重置位置",13,U.Ink,true)),()=>{Data.S.XY.Clear();Data.S.Lock=false;Data.Save();Reflow();SettingsBody();},"保留常用应用和已选组件","#A6FFFFFF"),25,494,120,37);
 put(U.Click(U.Center(U.Text("恢复 Windows 桌面",13,"#AE4051",true)),()=>Stop(true),"恢复原图标、关闭面板并取消面板自启","#A6FFFFFF"),153,494,194,37);
 put(U.Click(U.Center(U.Text("完成",14,"#FFFFFF",true)),w.Close,"完成",U.Accent,15,"#448BFD"),355,494,109,37);
 var hint=U.Text(registered?"拖动卡片空白处移动   ·   Ctrl + Alt + 空格 呼出应用":"拖动卡片空白处移动   ·   托盘双击呼出应用",12,U.Muted);hint.TextAlignment=TextAlignment.Center;put(hint,12,545,466,24);
 var bg=U.Box(30,"#68F6FAFF",c);w.Content=new Viewbox{Child=U.Glass(bg)};}
 static void SetupTray(){
 tray=new Forms.NotifyIcon{Text="微光桌面  ·  双击呼出应用",Icon=D.Icon.ExtractAssociatedIcon(Data.Exe),Visible=true};var m=new Forms.ContextMenuStrip();
 m.Items.Add("自定义桌面",null,(s,e)=>Later(BringSettings));m.Items.Add("呼出 / 放回应用",null,(s,e)=>Later(Raise));m.Items.Add("打开桌面文件夹",null,(s,e)=>Data.Open(Data.User));
 m.Items.Add("显示 / 隐藏原图标",null,(s,e)=>Later(()=>{bool v=!Native.IconsVisible();if(Native.SetIcons(v)){owns=Data.S.ReplaceIcons=!v;Data.Save();}}));
 m.Items.Add(new Forms.ToolStripSeparator());m.Items.Add("恢复 Windows 桌面并取消自启",null,(s,e)=>Later(()=>Stop(true)));m.Items.Add("本次退出并显示原图标",null,(s,e)=>Later(()=>Stop(false)));
 DockControl.Attach(m);tray.ContextMenuStrip=m;tray.DoubleClick+=(s,e)=>Later(Raise);}
 static void FileEvent(object o,FileSystemEventArgs e){if(Ending||e.Name=="desktop.ini")return;Later(()=>{scan.Stop();scan.Start();});}
 static void Watch(){
 scan=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(900)};scan.Tick+=(s,e)=>{scan.Stop();Catalog.Read();RefreshApps();};
 foreach(var dir in new[]{Data.User,Data.Public})if(Directory.Exists(dir)){var fw=new FileSystemWatcher(dir);fw.NotifyFilter=NotifyFilters.FileName|NotifyFilters.DirectoryName;fw.Created+=FileEvent;fw.Deleted+=FileEvent;fw.Renamed+=new RenamedEventHandler(FileEvent);fw.EnableRaisingEvents=true;watchers.Add(fw);}
 SystemEvents.DisplaySettingsChanged+=(s,e)=>Later(Reflow);}
 public static void Stop(bool uninstall){
 if(Ending)return;Ending=true;Data.Save();if(uninstall&&!Data.QA)Data.Auto=false;
 foreach(var w in widgets.Values)DesktopMount.Float(w);
 if(!Data.QA){if(owns||(uninstall&&Data.S.ReplaceIcons))Native.SetIcons(true);if(uninstall){Data.S.ReplaceIcons=false;Data.Save();}if(registered)Native.UnregisterHotKey(appHandle,900);}
 if(tray!=null){tray.Visible=false;tray.Dispose();}foreach(var fw in watchers)fw.Dispose();
 app.Shutdown();}
 static void Start(){
 if(Data.QA&&!Lab)BatteryCard.Prime();
 Stats.Init();Catalog.Read();if(!Data.S.Cards.Contains("apps"))Data.S.Cards.Insert(0,"apps");

 Reflow();

 SetupTray();if(!Environment.GetCommandLineArgs().Contains("--login"))Notify("右键托盘图标自定义桌面，或按 Ctrl + Alt + 空格呼出应用。");Watch();DesktopLayer.Start(widgets);DockGrip.Sync();DockFlyouts.Start();
 if(!overlay&&Data.S.ReplaceIcons){owns=Native.IconsVisible()&&Native.SetIcons(false);if(Native.IconsVisible())Notify("桌面图标没有自动隐藏，可在桌面右键的「查看」中切换。");}
 timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};timer.Tick+=(s,e)=>MainTick();timer.Start();
 Data.Log("active cards="+widgets.Count+" hidden="+!Native.IconsVisible()+" hotkey="+registered+" work="+Work+" scale="+Scale+" depth="+Data.S.Depth+" rounded="+widgets.Values.Count(w=>w.Acrylic&&Backdrop.Aligned(w)));
 }
 [STAThread]static void Main(string[] args){
 if(args.Contains("--icon")){Brand.Write();return;}
 DockControl.WaitForPrevious(args);
 Lab=false;Data.Load();Data.QA=false;overlay=args.Contains("--preview");
 if(!Data.QA){
 bool fresh;one=new Mutex(true,@"Local\LumaDesk_single_1",out fresh);wake=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\LumaDesk_show_1");
 restore=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\LumaDesk_restore_1"); if(args.Contains("--restore")){if(!fresh){restore.Set();return;}if(Data.S.ReplaceIcons)Native.SetIcons(true);Data.S.ReplaceIcons=false;Data.Save();Data.Auto=false;return;} if(DockControl.Connect(args,fresh))return; if(!fresh){if(!args.Contains("--login"))wake.Set();return;}
 }
 app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
 app.DispatcherUnhandledException+=(s,e)=>{Data.Log(e.Exception.ToString());e.Handled=true;if(widgets.Count==0||tray==null){if(owns)Native.SetIcons(true);app.Shutdown(1);}};
 app.SessionEnding+=(s,e)=>{Data.Save();Ending=true;};
 app.Exit+=(s,e)=>{DockFlyouts.Stop();if(!Data.QA)DockControl.Close();BluetoothPower.Stop();DesktopLayer.Stop();if(tray!=null)tray.Dispose();};
 app.Startup+=(s,e)=>{try{if(!Data.QA){ThreadPool.RegisterWaitForSingleObject(wake,(o,t)=>Later(BringSettings),null,-1,false);ThreadPool.RegisterWaitForSingleObject(restore,(o,t)=>Later(()=>Stop(true)),null,-1,false);}Start();}catch(Exception ex){Data.Log(ex.ToString());if(owns)Native.SetIcons(true);app.Shutdown(1);}};
 app.Run();GC.KeepAlive(one);}
}
static class Brand{
 public static void Write(){var gr=new DrawingVisual();using(var c=gr.RenderOpen()){
 c.DrawRoundedRectangle(U.Grad("#55BEFC","#6054EC",55),null,new Rect(6,6,244,244),65,65);
 c.DrawEllipse(new RadialGradientBrush(U.Col("#B55EFFD3"),Colors.Transparent),null,new Point(83,67),85,66);
 c.DrawRoundedRectangle(U.B("#EFFFFFFF"),null,new Rect(51,53,64,150),21,21);
 c.DrawRoundedRectangle(U.B("#BFFFFFFF"),null,new Rect(132,53,73,69),21,21);
 c.DrawRoundedRectangle(U.B("#F7FFFFFF"),null,new Rect(132,139,73,64),21,21);}
 using(var f=new BinaryWriter(File.Create("Luma.ico"))){int[] dims={16,24,32,48,64,128,256};var images=new List<byte[]>();f.Write((short)0);f.Write((short)1);f.Write((short)dims.Length);int offset=6+16*dims.Length;
 foreach(int d in dims){var bit=new RenderTargetBitmap(d,d,96d*d/256d,96d*d/256d,PixelFormats.Pbgra32);bit.Render(gr);var e=new PngBitmapEncoder();e.Frames.Add(BitmapFrame.Create(bit));var st=new MemoryStream();e.Save(st);byte[] bytes=st.ToArray();images.Add(bytes);f.Write((byte)d);f.Write((byte)d);f.Write((short)0);f.Write((short)1);f.Write((short)32);f.Write(bytes.Length);f.Write(offset);offset+=bytes.Length;}
 foreach(var bytes in images)f.Write(bytes);}}
}




