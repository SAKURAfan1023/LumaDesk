using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Interop;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Web.Script.Serialization;
using Microsoft.Win32;
using System.Text;


using Path=System.IO.Path;
using D=System.Drawing;

class Place { public double X,Y; }
class Prefs {
 public List<string> Pins=new List<string>();
 public List<string> Added=new List<string>();
 public List<string> Games=new List<string>();
 public List<string> Cards=new List<string>{"apps","clock","system","games","places"};
 public Dictionary<string,Place> XY=new Dictionary<string,Place>();
 public double Scale=1.15; public int Cols=4; public int Tint=0;
 public bool Lock=false; public bool DefaultPins=true;
 public string ActiveTab="常用";public bool Glass=true;public int Style=0;public int Depth=2; public bool ReplaceIcons=false;
}
static class Data{
 public static string Home=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"LumaDesk");
 public static string Config=Path.Combine(Home,"desktop.json");
 public static string Exe=System.Reflection.Assembly.GetExecutingAssembly().Location;
 public static string Folder=Path.GetDirectoryName(Exe);
 public static string User=Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
 public static string Public=Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory);
 public static string Steam=Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam","SteamPath",null) as string ?? "";
 public static Prefs S=new Prefs();
 public static bool QA;
 public static void Load(){Directory.CreateDirectory(Home);try{if(File.Exists(Config))S=new JavaScriptSerializer().Deserialize<Prefs>(File.ReadAllText(Config))??new Prefs();}catch{Log("Settings not readable");} }
 public static void Save(){if(QA)return;try{string t=Config+".tmp";File.WriteAllText(t,new JavaScriptSerializer().Serialize(S),Encoding.UTF8);if(File.Exists(Config))File.Replace(t,Config,Config+".bak");else File.Move(t,Config);}catch(Exception ex){Log(ex.Message);}}
 public static void Log(string m){try{File.AppendAllText(Path.Combine(Home,"status.log"),DateTime.Now.ToString("s")+" "+m+Environment.NewLine);}catch{}}
 public static void Open(string s){try{if(s.StartsWith("shell:"))Process.Start("explorer.exe",s);else Process.Start(new ProcessStartInfo(s){UseShellExecute=true});}catch(Exception e){MessageBox.Show("无法打开此项目。请检查快捷方式。\n"+e.Message,"微光桌面");}}
 public static bool Auto{get{using(var k=Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"))return k!=null&&k.GetValue("LumaDesk")!=null;}set{using(var k=Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run")){if(value)k.SetValue("LumaDesk","\""+Exe+"\" --login");else k.DeleteValue("LumaDesk",false);}}}
}
class Item {
 public string Key,Name,File,Game,Label;public ImageSource Img,Cover;
 public Item(string f,string name,string id=""){Key=File=f;Name=Label=name;Game=id;}
 public void Go(){if(Desk.Raised)Desk.Raise();Data.Open(File);}
}
static class Catalog{
 [DllImport("shell32.dll",CharSet=CharSet.Unicode)]static extern int SHDefExtractIcon(string path,int idx,uint flags,out IntPtr big,IntPtr small,uint size);
 [DllImport("user32.dll")]static extern bool DestroyIcon(IntPtr icon);
 [DllImport("shell32.dll",CharSet=CharSet.Unicode)]static extern IntPtr SHGetFileInfo(string path,uint attrib,out INFO info,uint size,uint flags);
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]struct INFO{public IntPtr icon; public int idx;public uint attrs;[MarshalAs(UnmanagedType.ByValTStr,SizeConst=260)]public string name;[MarshalAs(UnmanagedType.ByValTStr,SizeConst=80)]public string type;}
 static Dictionary<string,ImageSource> icons=new Dictionary<string,ImageSource>();
 static Dictionary<string,ImageSource> covers=new Dictionary<string,ImageSource>();
 public static List<Item> All=new List<Item>();
 public static Item Find(string k){return All.FirstOrDefault(x=>x.Key==k);}
 public static ImageSource Load(string path,int width){
 try{var b=new BitmapImage();b.BeginInit();b.CacheOption=BitmapCacheOption.OnLoad;b.DecodePixelWidth=width;b.UriSource=new Uri(path);b.EndInit();b.Freeze();return b;}catch{return null;}}
 static ImageSource Extract(string src,int index){
 IntPtr p=IntPtr.Zero;try{if(String.IsNullOrWhiteSpace(src))return null;src=Environment.ExpandEnvironmentVariables(src.Trim('"'));
 if(!Path.IsPathRooted(src)||src.StartsWith(@"\\")||!File.Exists(src))return null;
 if(SHDefExtractIcon(src,index,0,out p,IntPtr.Zero,256)!=0||p==IntPtr.Zero)return null;var b=Imaging.CreateBitmapSourceFromHIcon(p,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());b.Freeze();return b;}catch{return null;}finally{if(p!=IntPtr.Zero)DestroyIcon(p);}}
 static ImageSource Icon(string path){
 ImageSource b;if(icons.TryGetValue(path,out b))return b;
 try{string ext=Path.GetExtension(path).ToLowerInvariant();string target=path,loc="";int idx=0;
 if(ext==".lnk"){dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));dynamic link=shell.CreateShortcut(path);
 try{target=link.TargetPath;loc=link.IconLocation;}finally{Marshal.FinalReleaseComObject(link);Marshal.FinalReleaseComObject(shell);}}
 if(ext==".url"){loc=System.IO.File.ReadLines(path).FirstOrDefault(l=>l.StartsWith("IconFile=",StringComparison.OrdinalIgnoreCase));if(loc!=null)loc=loc.Substring(9);}
 if(!String.IsNullOrEmpty(loc)){int pos=loc.LastIndexOf(',');if(pos>=0&&Int32.TryParse(loc.Substring(pos+1),out idx))loc=loc.Substring(0,pos); b=Extract(loc,idx);}
 if(b==null&&target!=null&&(target.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)||target.EndsWith(".ico",StringComparison.OrdinalIgnoreCase)))b=Extract(target,0);
 if(b==null){INFO inf;SHGetFileInfo(path,0,out inf,(uint)Marshal.SizeOf(typeof(INFO)),0x100);if(inf.icon!=IntPtr.Zero){try{b=Imaging.CreateBitmapSourceFromHIcon(inf.icon,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());b.Freeze();}finally{DestroyIcon(inf.icon);}}}
 }catch{} icons[path]=b;return b;}
 public static string GameLink(string f){try{if(Path.GetExtension(f).ToLower()==".url"){var l=File.ReadLines(f).FirstOrDefault(t=>t.StartsWith("URL=steam://rungameid/"));if(l!=null)return l.Split('/').Last().Trim();}}catch{}return "";}
 public static void Read(){
 All.Clear();var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
 foreach(var root in new[]{Data.User,Data.Public,Path.Combine(Data.User,"Apps")}){
 if(!Directory.Exists(root))continue;
 string[] files;try{files=Directory.GetFileSystemEntries(root);}catch(Exception){continue;}
 foreach(string f in files.OrderBy(z=>z)){
 try{if((File.GetAttributes(f)&(FileAttributes.Hidden|FileAttributes.System))!=0)continue;
 if(f.EndsWith("微光桌面.lnk")||f.EndsWith("LumaDesk.lnk")||!seen.Add(f))continue;
 string name=Directory.Exists(f)?Path.GetFileName(f):Path.GetFileNameWithoutExtension(f);if(String.IsNullOrWhiteSpace(name))name=Path.GetFileName(f);
 All.Add(new Item(f,name,GameLink(f)));}catch{} }}
 foreach(string f in Data.S.Added){
 if((File.Exists(f)||Directory.Exists(f))&&seen.Add(f))All.Add(new Item(f,Directory.Exists(f)?Path.GetFileName(f):Path.GetFileNameWithoutExtension(f),GameLink(f)));}
 foreach(var it in All){

 if(!it.File.StartsWith("steam:"))it.Img=Icon(it.File);
 if(!String.IsNullOrEmpty(Data.Steam)&&it.Game!=""&&it.Game.All(Char.IsDigit)){ImageSource cover;
 if(!covers.TryGetValue(it.Game,out cover)){try{string folder=Path.Combine(Data.Steam,"appcache","librarycache",it.Game);if(Directory.Exists(folder)){
 string img=Directory.GetFiles(folder,"library_*.jpg",SearchOption.AllDirectories).FirstOrDefault(a=>a.Contains("600x900")||a.Contains("capsule"));if(img!=null)cover=Load(img,320);}}catch{}covers[it.Game]=cover;}
 it.Cover=cover;if(it.Img==null)it.Img=cover;}
 }
 if(Data.S.DefaultPins){Data.S.Pins.AddRange(All.Where(i=>!i.File.StartsWith("steam:")).Take(12).Select(i=>i.Key));Data.S.DefaultPins=false;}
 foreach(var a in All.Where(x=>x.Game!=""))if(!Data.S.Games.Contains(a.Key))Data.S.Games.Add(a.Key);
 Data.Save();
 }
}
static class Stats{
 [StructLayout(LayoutKind.Sequential)]struct Memory{public uint size,load;public ulong total,free,pg,avPg,va,avVa,ex;}
 [DllImport("kernel32.dll")]static extern bool GlobalMemoryStatusEx(ref Memory m);
 [DllImport("kernel32.dll")]static extern bool GetSystemTimes(out ulong idle,out ulong kernel,out ulong user);
 [DllImport("nvapi.dll",EntryPoint="nvapi_QueryInterface",CallingConvention=CallingConvention.Cdecl)]static extern IntPtr Query(uint id);
 [UnmanagedFunctionPointer(CallingConvention.Cdecl)]delegate int NvInit();
 [UnmanagedFunctionPointer(CallingConvention.Cdecl)]delegate int NvEnum([Out]IntPtr[] handles,out int count);
 [UnmanagedFunctionPointer(CallingConvention.Cdecl)]delegate int NvUtil(IntPtr gpu,[In,Out]uint[] values);
 static T Fn<T>(uint id)where T:class{return Marshal.GetDelegateForFunctionPointer(Query(id),typeof(T)) as T;}
 static NvUtil get;static IntPtr gpu;
 static ulong prevI,prevT;
 public static int Cpu=-1,Gpu=-1,Ram;
 public static void Init(){try{if(Fn<NvInit>(0x0150E828)()==0){var arr=new IntPtr[64];int n;if(Fn<NvEnum>(0xe5ac921f)(arr,out n)==0&&n>0){gpu=arr[0];get=Fn<NvUtil>(0x60DED2ED);}}}catch{}Update();}
 public static void Update(){Cpu=Gpu=Ram=-1;ulong i,k,u;if(GetSystemTimes(out i,out k,out u)){ulong t=k+u;if(prevT>0&&t>prevT)Cpu=(int)Math.Max(0,Math.Min(100,Math.Round(100.0*(1-(double)(i-prevI)/(t-prevT)))));prevI=i;prevT=t;}
 var mem=new Memory();mem.size=(uint)Marshal.SizeOf(mem);if(GlobalMemoryStatusEx(ref mem)){Ram=(int)mem.load;}
 try{if(get!=null){uint[] v=new uint[18];v[0]=72|0x10000;if(get(gpu,v)==0&&v[2]!=0)Gpu=(int)Math.Min(100,v[3]);}}catch{get=null;}
 }
}


