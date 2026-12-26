using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Path=System.IO.Path;
using System.Windows.Threading;
using Microsoft.Win32;

static class Launcher {
 static int page=0,gamePage=0,previous=-1;static bool search; static string query="";
 public static string[] groups={"常用","全部","游戏","工具","文件"};
 static bool Game(Item a){return a.Game!=""||a.Name=="Steam";}
 static bool Document(Item a){return Directory.Exists(a.File)||!new[]{".lnk",".exe",".url"}.Contains(Path.GetExtension(a.File).ToLowerInvariant())&&!a.File.StartsWith("steam:");}
 static string Group{get{return Data.S.ActiveTab;}set{Data.S.ActiveTab=value;Data.Save();}}
 static List<Item> ListApps(){
 var all=Catalog.All;
 if(search)return all.Where(i=>(i.Label+" "+i.Name+" "+Path.GetFileNameWithoutExtension(i.File)).IndexOf(query,StringComparison.OrdinalIgnoreCase)>=0).OrderBy(i=>i.Name).ToList();
 if(Group=="常用")return Data.S.Pins.Select(Catalog.Find).Where(i=>i!=null).ToList();
 return all.Where(i=>Group=="全部"||Group=="游戏"&&Game(i)||Group=="工具"&&!Game(i)&&!Document(i)||Group=="文件"&&Document(i)).OrderBy(i=>i.Name).ToList();}
 public static void Select(string group){previous=search?-1:Array.IndexOf(groups,Group);Group=group;page=0;search=false;query="";Desk.RefreshApps();}
 public static void Search(){search=true;query="";page=0;Desk.RefreshApps();}
 static void Add(IEnumerable<string> files){foreach(var f in files){if(!File.Exists(f)&&!Directory.Exists(f))continue;
 if(Catalog.Find(f)==null&&!Data.S.Added.Contains(f))Data.S.Added.Add(f);Data.S.Pins.Remove(f);Data.S.Pins.Insert(0,f);}
 Data.Save();Catalog.Read();Select("常用");}
 public static void Pick(){var d=new OpenFileDialog{Title="添加应用、快捷方式或文件",Multiselect=true,Filter="所有文件|*.*|应用和快捷方式|*.exe;*.lnk;*.url"}; if(d.ShowDialog()==true)Add(d.FileNames);}
 static void Context(Border anchor,Item i){var m=U.MenuBox();U.Menu(m,"打开 "+i.Label,i.Go);bool pin=Data.S.Pins.Contains(i.Key);
 U.Menu(m,pin?"从常用移除":"添加到常用",()=>{if(pin)Data.S.Pins.Remove(i.Key);else Data.S.Pins.Insert(0,i.Key);Data.Save();Desk.RefreshApps();});
 U.Menu(m,"置于常用首位",()=>{Data.S.Pins.Remove(i.Key);Data.S.Pins.Insert(0,i.Key);Select("常用");});
 if(!i.File.StartsWith("steam:"))U.Menu(m,"查看所在文件夹",()=>Data.Open(Path.GetDirectoryName(i.File)));
 if(Data.S.Added.Contains(i.File)){U.Menu(m,"移除面板入口",()=>{Data.S.Added.Remove(i.File);Data.S.Pins.Remove(i.File);Data.Save();Catalog.Read();Desk.RefreshApps();});}
 U.ShowMenu(anchor,m);}
 static Border Tile(Item i,double width){
 var box=new Canvas{Width=width,Height=93};
 var art=Marks.App(i);U.Add(box,art,(width-52)/2,7,52,52);
 var n=U.Text(i.Label,13.1,U.Ink);n.TextAlignment=TextAlignment.Center;U.Add(box,n,2,64,width-4,21);
 var b=U.Click(box,i.Go,i.Name,"#00FFFFFF",17,"#1BFFFFFF");
 b.MouseRightButtonUp+=(s,e)=>{e.Handled=true;Context(b,i);};
 if(!search&&Group=="常用")U.Drag(b,i.Key,key=>{if(!Data.S.Pins.Contains(key))return;U.Sort(Data.S.Pins,key,i.Key);Desk.Later(Desk.RefreshApps);});
 return b;}
 public static void PreviewPages(Pane w,string root){
 var saved=Group;Group="全部";int pages=(ListApps().Count+3*Data.S.Cols-1)/(3*Data.S.Cols);
 for(page=0;page<Math.Min(6,pages);page++){Apps(w);w.UpdateLayout();U.Snap((FrameworkElement)w.Content,Path.Combine(root,"all"+page+".png"));}
 Group=saved;page=0;Apps(w);}
 public static void Apps(Pane w){
 int cols=Data.S.Cols;double width=cols*100+40;
 w.Init(width,432);var host=w.C;
 w.Put(U.Text("应用",20,U.Ink,true),26,20,106,38);
 w.Put(U.Btn("\uE721",()=>{if(search)Select(Group);else Search();},"搜索全部应用"),width-173,18,33,33);
 w.Put(U.Btn("\uE710",Pick,"添加应用或文件","#ACFFFFFF",17),width-133,18,33,33);
 w.Put(U.Btn("\uE713",()=>Desk.Settings(),"自定义桌面和组件"),width-93,18,33,33);
 w.Put(U.Btn(Desk.Raised?"\uE73F":"\uE712",()=>{if(Desk.Raised)Desk.Raise();else Desk.Menu(w);},Desk.Raised?"返回桌面层":"更多操作"),width-53,18,33,33);
 Canvas items=new Canvas{Width=width-32,Height=322};
 w.Put(items,16,105,width-32,322);
 Action paint=()=>{items.Children.Clear();var list=ListApps();int size=cols*3,count=Math.Max(1,(int)Math.Ceiling(list.Count/(double)size));page=Math.Max(0,Math.Min(page,count-1));
 int pos=0;foreach(var a in list.Skip(page*size).Take(size)){var tile=Tile(a,100);U.Add(items,tile,4+(pos%cols)*100,(pos/cols)*96,100,93);pos++;}
 if(pos==0){var txt=U.Text(search?"没有找到匹配的项目":Group=="常用"?"在「全部」中右键添加常用应用":"这里暂时没有项目",14,U.Muted);txt.TextAlignment=TextAlignment.Center;U.Add(items,txt,0,95,width-32,50);}
 if(count>1){
 for(int j=0;j<count;j++){int index=j;var dot=U.Box(j==page?4:3,j==page?U.Accent:"#472D3F5B");dot.Width=j==page?15:6;dot.Height=6;
 var bt=U.Click(U.Center(dot),()=>{page=index;Desk.RefreshApps();},"第 "+(j+1)+" 页");U.Add(items,bt,(width-32-count*21)/2+j*21,288,21,26);}
 U.Add(items,U.Btn("\uE76B",()=>{page=(page+count-1)%count;Desk.RefreshApps();},"上一页","#50FFFFFF",12),6,287,29,27);
 U.Add(items,U.Btn("\uE76C",()=>{page=(page+1)%count;Desk.RefreshApps();},"下一页","#50FFFFFF",12),width-67,287,29,27);}
 else if(search)U.Add(items,U.Text(list.Count+" 个结果",12,U.Muted),16,291,width-135,20);
 };
 if(search){
 var box=new TextBox{Text=query,Background=Brushes.Transparent,BorderThickness=new Thickness(0),FontFamily=new FontFamily(U.Face),Foreground=U.B(U.Ink),FontSize=14,VerticalContentAlignment=VerticalAlignment.Center,Padding=new Thickness(12,0,8,0)};
 w.Put(U.Box(15,"#BBFFFFFF",box),22,63,width-83,34);w.Put(U.Btn("\uE711",()=>Select(Group),"关闭搜索"),width-55,63,34,34);
 box.TextChanged+=(s,e)=>{query=box.Text;page=0;paint();};box.PreviewKeyDown+=(s,e)=>{if(e.Key==Key.Escape){Select(Group);e.Handled=true;}if(e.Key==Key.Enter){var a=ListApps().FirstOrDefault();if(a!=null){Select(Group);a.Go();}e.Handled=true;}};
 box.Dispatcher.BeginInvoke(new Action(()=>{if(box.IsLoaded){w.Activate();box.Focus();box.CaretIndex=query.Length;}}),DispatcherPriority.Input);}
 else{w.Put(U.Box(17,"#17202A40"),21,62,width-42,34);double tw=(width-48)/5;for(int j=0;j<groups.Length;j++){var tab=groups[j];bool sel=Group==tab;
 var b=U.Click(U.Center(U.Text(tab,13,sel?U.Ink:U.Muted,sel)),()=>Select(tab),"","#00FFFFFF",14,sel?"#24FFFFFF":"#50FFFFFF");
 if(sel){var pill=U.Box(14,"#C2FFFFFF");pill.IsHitTestVisible=false;Panel.SetZIndex(pill,1);if(previous>=0&&previous!=j&&SystemParameters.ClientAreaAnimation){var slide=new TranslateTransform();pill.RenderTransform=slide;var anim=new System.Windows.Media.Animation.DoubleAnimation((previous-j)*tw,0,TimeSpan.FromMilliseconds(235)){EasingFunction=new System.Windows.Media.Animation.CubicEase()};slide.BeginAnimation(TranslateTransform.XProperty,anim);}previous=-1;pill.BorderBrush=U.Grad("#E0FFFFFF","#45FFFFFF");pill.BorderThickness=new Thickness(1);U.Shadow(pill,5,1,.13);w.Put(pill,24+j*tw,65,tw,28);}Panel.SetZIndex(b,2);w.Put(b,24+j*tw,65,tw,28);}}
 paint();host.MouseWheel+=(s,e)=>{int n=(ListApps().Count+cols*3-1)/(cols*3);if(n<=1)return;page=(page+(e.Delta<0?1:n-1))%n;paint();e.Handled=true;};
 host.AllowDrop=true;host.DragOver+=(s,e)=>{if(e.Data.GetDataPresent(DataFormats.FileDrop)){e.Effects=DragDropEffects.Copy;e.Handled=true;}};
 host.Drop+=(s,e)=>{if(e.Data.GetDataPresent(DataFormats.FileDrop)){var f=(string[])e.Data.GetData(DataFormats.FileDrop);Desk.Later(()=>Add(f));e.Handled=true;}};
 }
 public static void Games(Pane w){
 double width=Data.S.Cols*100+40;var list=Data.S.Games.Select(Catalog.Find).Where(i=>i!=null&&i.Cover!=null).ToList();
 int num=Data.S.Cols-1;double cw=(width-44-(num-1)*12)/num,ch=Math.Round(cw*1.49);w.Init(width,Math.Round(ch+86));
 w.Put(U.Glyph("\uE7FC",22,U.Ink),21,17,27,28);w.Put(U.Text("游戏库",16,U.Ink,true),53,19.5,120,28);
 Action<int> turn=n=>{if(list.Count==0)return;gamePage=(gamePage+n+list.Count)%list.Count;Games(w);};
 if(list.Count>num){w.Put(U.Btn("\uE76B",()=>turn(-1),"上一款","#7DFFFFFF",12),width-91,17,30,30);w.Put(U.Btn("\uE76C",()=>turn(1),"下一款","#7DFFFFFF",12),width-53,17,30,30);}
 if(list.Count==0)w.Put(U.Text("没有可用的 Steam 本地封面",14,U.Muted),22,80,width-44,32);
 for(int j=0;j<Math.Min(num,list.Count);j++){var a=list[(gamePage+j)%list.Count];var plate=U.Box(15,"#4AFFFFFF");plate.Background=new ImageBrush(a.Cover){Stretch=Stretch.UniformToFill};RenderOptions.SetBitmapScalingMode(plate,BitmapScalingMode.HighQuality);
 var outline=U.Box(15,"#00FFFFFF");outline.BorderThickness=new Thickness(1);outline.BorderBrush=U.B("#69FFFFFF");plate.Child=outline;
 var under=U.Box(15,"#7C172543");U.Shadow(under,8,3,.48);w.Put(under,23+(cw+12)*j,59,cw-2,ch-2);var tile=U.Click(plate,a.Go,a.Name,"#00000000",16,"#00000000");tile.MouseRightButtonUp+=(s,e)=>{e.Handled=true;Context(tile,a);};
 U.Drag(tile,a.Key,k=>{if(!Data.S.Games.Contains(k))return;U.Sort(Data.S.Games,k,a.Key);Desk.Later(()=>Games(w));});
 w.Put(tile,22+(cw+12)*j,58,cw,ch);}
 w.C.MouseWheel+=(s,e)=>turn(e.Delta>0?-1:1);}
}

