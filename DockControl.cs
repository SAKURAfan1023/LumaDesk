using System;
using System.IO;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using Forms=System.Windows.Forms;

// An optional Dock. The desktop can start with the entire Dock folder absent.
static class DockControl {
    static readonly string dirty=Path.Combine(Data.Home,"dock-starting.flag");
    static readonly string disabled=Path.Combine(Data.Home,"dock-disabled.flag");
    static readonly string[] requests={"--dock-on","--dock-off","--dock-settings"};
    static readonly EventWaitHandle[] signals=new EventWaitHandle[requests.Length];
    static int ticks;
    static bool setupFailed;
    static Forms.ToolStripMenuItem menu;
    static string request;
    public static bool Connect(string[] args,bool fresh){
        if(String.IsNullOrEmpty(DockEngine.Root))return false;
        request=requests.FirstOrDefault(args.Contains);
        for(int i=0;i<signals.Length;i++)
            signals[i]=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\LumaDesk_"+requests[i].Substring(2));
        if(!fresh&&request!=null){signals[Array.IndexOf(requests,request)].Set();return true;}
        return false;
    }
    static void Launch(){
        if(DockEngine.Active)return;
        try{
            if(DockEngine.Standalone()){Data.Log("Dock standalone detected");Desk.Notify("已由独立版管理任务栏。");return;}
            File.WriteAllText(dirty,"Startup check");
            DockEngine.Start();ticks=0;setupFailed=false;
            Data.Log("Dock embedded 1.7.3 ready");
        }catch(Exception ex){
            Close();
            setupFailed=ex is IOException||ex is InvalidDataException;
            Data.Log("Dock disabled "+ex.Message);
            Desk.Notify("任务栏外观未加载，桌面继续运行。"+ex.Message);
        }
    }
    // The portable engine releases styles when the owning process exits.
    // Hand off once, with a plain desktop and no extra resident helper.
    public static void WaitForPrevious(string[] args){
        int pid;
        if(args.Length!=3||args[0]!="--dock-off"||args[1]!="--after"||!int.TryParse(args[2],out pid))return;
        try{
            using(var p=Process.GetProcessById(pid)){
                using(var me=Process.GetCurrentProcess()) if(p.ProcessName==me.ProcessName)p.WaitForExit(6000);
            }
        }catch(ArgumentException){}
    }
    static void Pause(bool persist){
        if(persist)File.WriteAllText(disabled,"Off");
        if(!DockEngine.Active||Desk.Ending)return;
        using(var me=Process.GetCurrentProcess())
        using(var next=Process.Start(new ProcessStartInfo(Data.Exe,"--dock-off --after "+me.Id){
            WorkingDirectory=Data.Folder,UseShellExecute=false,CreateNoWindow=true
        })){
            if(next==null)return;
        }
        Desk.Stop(false);
    }
    static void Resume(){
#if LOCAL_DOCK
        if(Desk.Ending||DockEngine.Active)return;
        if(DockEngine.Standalone()){Desk.Notify("请先退出已运行的 Windhawk，再从托盘启用 Dock。");return;}
        if(setupFailed||!Directory.Exists(DockEngine.Root)){
            DockWelcome.Show(()=>{setupFailed=false;Resume();},()=>File.WriteAllText(disabled,"Off"));
            return;
        }
#endif
        File.Delete(disabled);
        Launch();
    }
    public static void Tick(){
        if(!DockEngine.Active)return;
        try{
            if(++ticks%5==0&&DockEngine.Standalone()){
                Data.Log("Dock handoff to standalone");Pause(false);return;
            }
            DockEngine.Tick();
            if(ticks==15){File.Delete(dirty);Data.Log("Dock startup stable");}
        }catch(Exception e){Data.Log("Dock tick "+e.Message);Pause(false);}
    }
    public static void Close(){
        try{if(!DockEngine.Active)return;DockEngine.Stop();File.Delete(dirty);}catch(Exception e){Data.Log("Dock stop "+e.Message);}
    }
    static void ShowMenu(){
        var popup=new Forms.ContextMenuStrip();Build(popup.Items);
        popup.Closed+=(o,e)=>Desk.Later(()=>popup.Dispose());
        popup.Show(Forms.Cursor.Position);
    }
    static void Build(Forms.ToolStripItemCollection items){
        items.Clear();
        if(DockEngine.Active){
            items.Add("恢复原任务栏（本次）",null,(s,e)=>Desk.Later(()=>Pause(false)));
            items.Add("关闭任务栏美化",null,(s,e)=>Desk.Later(()=>Pause(true)));
            items.Add(new Forms.ToolStripSeparator());
            foreach(int h in new[]{60,68,72,80,88,96}){
                int n=h;
                items.Add("高度 "+n+"   ·   图标 "+DockProfile.Icon(n),null,(s,e)=>Desk.Later(()=>{
                    try{if(DockEngine.Active)DockProfile.Set(n);}catch(Exception ex){Desk.Notify(ex.Message);}
                }));
            }
        }else items.Add(setupFailed?"修复并启用 Dock":"启用磨砂任务栏",null,(s,e)=>Desk.Later(Resume));
    }
    static void Command(string cmd){
        if(cmd=="--dock-off")Pause(false);
        else if(cmd=="--dock-on")Resume();
        else if(cmd=="--dock-settings")ShowMenu();
    }
    public static void Attach(Forms.ContextMenuStrip tray){
        if(String.IsNullOrEmpty(DockEngine.Root))return;
        menu=new Forms.ToolStripMenuItem("任务栏外观");menu.DropDownItems.Add("设置");
        menu.DropDownOpening+=(s,e)=>Build(menu.DropDownItems);tray.Items.Add(menu);
        for(int i=0;i<signals.Length;i++){
            string cmd=requests[i];
            ThreadPool.RegisterWaitForSingleObject(signals[i],(o,t)=>Desk.Later(()=>Command(cmd)),null,-1,false);
        }
        if(request=="--dock-off"){Data.Log("Dock off for session");return;}
        if(request=="--dock-on"){Resume();return;}
        if(!File.Exists(disabled)){
            if(File.Exists(dirty))Desk.Notify("上次任务栏初始化未完成，已暂停。可从任务栏外观菜单重新启用。");
            else if(Directory.Exists(DockEngine.Root))Launch();
            else Desk.Later(Resume);
        }
        if(request=="--dock-settings")Desk.Later(ShowMenu);
    }
}
