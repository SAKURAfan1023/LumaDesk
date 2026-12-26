#if LOCAL_DOCK
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Runtime.InteropServices;

// The portable runtime is cached per user. Use the same Windhawk 1.7.3 API
// as the local build. Do not search the current directory for the engine.
static class DockEngine {
    public static readonly string Root=Path.Combine(Data.Home,"Dock-0.2.0")+@"\";
    const string Library="windhawk.dll";
    static readonly string FullLibrary=Root+@"Engine\1.7.3\32\"+Library;
    static readonly string Store=Root+@"AppData\Engine\";
    static readonly string Mods=Store+@"Mods\";
    static IntPtr session;
    static IntPtr runtime;
    [DllImport("kernel32.dll", CharSet=CharSet.Unicode, SetLastError=true)]
    static extern IntPtr LoadLibraryEx(string path,IntPtr file,uint flags);
    [DllImport("kernel32.dll", CharSet=CharSet.Unicode)]
    static extern IntPtr GetModuleHandle(string name);
    internal static void Bind(){
        VerifyProfile();
        if(runtime!=IntPtr.Zero)return;
        if(GetModuleHandle(Library)!=IntPtr.Zero)throw new InvalidOperationException("进程中已有任务栏引擎");
        runtime=LoadLibraryEx(FullLibrary,IntPtr.Zero,0x100|0x800);
        if(runtime==IntPtr.Zero)throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
    }
    public static bool Active {get{return session!=IntPtr.Zero;}}
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport(Library,ExactSpelling=true,CallingConvention=CallingConvention.Cdecl)]
    static extern IntPtr GlobalHookSessionStart();
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport(Library,ExactSpelling=true,CallingConvention=CallingConvention.Cdecl)]
    static extern bool GlobalHookSessionHandleNewProcesses(IntPtr handle);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport(Library,ExactSpelling=true,CallingConvention=CallingConvention.Cdecl)]
    static extern bool GlobalHookSessionEnd(IntPtr handle);
    static void Verify(string file,string hash){
        using(var sha=SHA256.Create())using(var stream=File.OpenRead(file))
            if(BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","")!=hash)
                throw new InvalidDataException("版本或配置已变化 "+Path.GetFileName(file));
    }
    public static bool Standalone(){
        using(var me=Process.GetCurrentProcess()){
            foreach(var p in Process.GetProcessesByName("windhawk"))using(p)
                if(p.SessionId==me.SessionId)return true;
        }
        return false;
    }
    static void VerifyProfile(){
        if(Environment.Is64BitProcess||new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator))
            throw new InvalidOperationException("请用普通用户运行微光桌面");
        if(!File.ReadLines(Root+@"AppData\settings.ini").Contains("SafeMode=0"))
            throw new InvalidOperationException("已保留安全模式");
        DockInstall.VerifyRuntime(Root);
        Verify(FullLibrary,"67CDAAF26D342B3F2A2A84EA6F7474AC43340711675B66EDEF34CC3FCEE1EA8F");
        Verify(Root+@"Engine\1.7.3\64\windhawk.dll","0AAD074CAF156200BE7A77E4615F9171CEA884CDE96BAF90397366C28C4F10A1");
        Verify(Root+@"Engine\1.7.3\engine.ini","28635EB4F7D91636D650F853886633258195513BA17B2555EA9C89789F2C9296");
        // Exact four-shell-process allowlist, all other processes excluded.
        Verify(Store+"settings.ini","A941A9AC3643A316033B178A1ECAC0D268385B254BBF6CECC87818666719B958");
        var approved=new[]{
            "local@luma-tray-anchor_1.1_544337.dll 148868322FE31945FF55C2B95016AC75ECD84CBAE5AC2C9DB3A61E68B2B3489A",
            "shell-flyout-positions_1.4_959519.dll DA75D8E34E76143F54CFEB65B105677E56652A30D49A1944E3952FE019F914FB",
            "taskbar-icon-size_1.3.11_496508.dll 08465FDBA44F98D4DDAAA6FC02CCBB61A4D6AC29540DF051CFBB86B4081DD51A",
            "windows-11-notification-center-styler_1.8_642682.dll 8928276296F1AB2CF55C8AFFFCCFC9C663519F21814EA80F32C4F0E6CDE4239B",
            "windows-11-taskbar-styler_1.11.2_818187.dll F4463E1176D063B1C659A58CD63620B3955DEED269EB84DBA4C00FF5F0E93495"
        };
        if(Directory.GetFiles(Mods,"*.ini").Length!=approved.Length)throw new InvalidDataException("模块列表已变化");
        foreach(string entry in approved){
            var fields=entry.Split(' ');string name=fields[0];
            var cfg=File.ReadAllLines(Mods+name.Split('_')[0]+".ini");
            string actual=cfg.Single(s=>s.StartsWith("LibraryFileName=",StringComparison.OrdinalIgnoreCase)).Substring("LibraryFileName=".Length);
            if(Path.GetFileName(actual)!=actual || !actual.StartsWith(name.Split('_')[0]+"_",StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("模块版本已变化");
            Verify(Mods+@"64\"+actual,fields[1]);
        }
    }
    // Calls are serialized by the owning application thread.
    public static void Start(){
        if(Active)return;
        if(Standalone())throw new InvalidOperationException("Windhawk 独立版正在运行");
        Bind();
        session=GlobalHookSessionStart();
        if(!Active)throw new InvalidOperationException("任务栏引擎未启动");
        Tick();
    }
    public static void Tick(){if(Active)GlobalHookSessionHandleNewProcesses(session);}
    public static void Stop(){
        IntPtr old=session;session=IntPtr.Zero;
        if(old!=IntPtr.Zero)GlobalHookSessionEnd(old);
    }
}
#else
// The portable edition does not start a third-party engine.
static class DockEngine {
    public const string Root="";
    public static bool Active { get { return false; } }
    public static bool Standalone(){return false;}
    public static void Start(){throw new System.NotSupportedException("请参阅 DOCK.md");}
    public static void Stop(){}
    public static void Tick(){}
}
#endif


