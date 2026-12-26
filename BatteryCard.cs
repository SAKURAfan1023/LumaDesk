using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Device=BluetoothPower.Device;

sealed partial class BatteryCard {
    static Device[] devices=new Device[0];
    static bool ready,busy,failed;
    static DateTime next;
    static int lastRevision;
    readonly Canvas row=new Canvas();
    int page;
    string layout;
    Activity.Gauge[] rings;
    static string ChargeColor(int level){
        return level<0?"#8090A9":level<=20?"#EF4453":level<=50?"#EF991B":"#17AA79";
    }
    public BatteryCard(Pane w,double y){
        w.Put(row,0,y,w.W,w.H-y);
        if(!Data.QA)BluetoothPower.Watch();
        if(!Data.QA && DateTime.UtcNow>next.AddSeconds(20)){
            ready=false;devices=new Device[0];usbDue=DateTime.MinValue;
        }
    }
    static DateTime usbDue;
    static Device[] Read(Device[] previous,out bool error){
        error=false;
        Device[] receivers,bluetooth;
        try{
            if(DateTime.UtcNow>=usbDue){
                receivers=ReceiverPower.Read();
                usbDue=DateTime.UtcNow.AddSeconds(30);
            }else receivers=previous.Where(d=>d.Link!="蓝牙").ToArray();
        }catch(Exception ex){
            error=true;receivers=new Device[0];
            if(!failed)Data.Log("Receiver query: "+ex.GetType().Name);
        }
        if(!Data.QA && previous.Length==0 && receivers.Length>0 && !Desk.Ending){
            Desk.Later(()=>{devices=receivers;ready=true;});
        }
        int revision=BluetoothPower.Revision;
        try{bluetooth=BluetoothPower.Read(previous,partial=>{
            if(Data.QA||Desk.Ending)return;
            Desk.Later(()=>{
                if(revision==BluetoothPower.Revision){devices=receivers.Concat(partial).ToArray();ready=true;}
            });
        });}
        catch(Exception ex){
            error=true;bluetooth=new Device[0];
            if(!failed)Data.Log("Bluetooth query: "+ex.GetType().Name);
        }
        return receivers.Concat(bluetooth).ToArray();
    }
    public static void Prime(){
        devices=Task.Run(()=>Read(devices,out failed)).GetAwaiter().GetResult();
        ready=true;
    }
    static void Poll(){
        int revision=BluetoothPower.Revision;
        if(busy||(revision==lastRevision&&DateTime.UtcNow<next)||Data.QA&&!Desk.Lab)return;
        busy=true;
        var previous=devices;
        ThreadPool.QueueUserWorkItem(_=>{
            bool error;
            var fresh=Read(previous,out error);
            if(Desk.Ending)return;
            Desk.Later(()=>{
                busy=false;
                if(revision!=BluetoothPower.Revision){next=DateTime.MinValue;return;}
                lastRevision=revision;ready=true;failed=error;
                devices=fresh;
                next=DateTime.UtcNow.AddSeconds(10);
                if(!previous.Select(d=>d.Id+(d.Level>=0)).SequenceEqual(devices.Select(d=>d.Id+(d.Level>=0))))
                    Data.Log("Battery devices="+devices.Length+" reporting="+devices.Count(x=>x.Level>=0)+" receivers="+devices.Count(x=>x.Link!="蓝牙"&&x.Level>=0));
            });
        });
    }
    void Text(string text,double x,double y,double width,double size,bool strong){
        var t=U.Text(text,size,strong?U.Ink:U.Muted,strong);
        U.Add(row,t,x,y,width,28);
    }
    void Status(string message,double x,double y){
        U.Add(row,U.Glyph(message.StartsWith("蓝牙")?"\uE702":"\uE73E",16,"#226AD5"),x,y,18,22);
        Text(message,x+24,y+1,200,13,false);
    }
    Device[] rendered;
    void Render(){
        if(rendered==devices&&layout!=null)return;
        rendered=devices;
        int pages=Math.Max(1,(devices.Length+2)/3);
        if(page>=pages)page=0;
        var visible=devices.Skip(page*3).Take(3).ToArray();
        string key=ready+"/"+failed+"/"+page+"/"+pages+"/"+String.Join("|",visible.Select(d=>d.Id+d.Name+d.Link+(d.Level<0)));
        if(layout!=key){
            layout=key;row.Children.Clear();
            rings=new Activity.Gauge[visible.Length];
            if(visible.Length==0){
                U.Add(row,U.Glyph("\uE83F",30,"#226AD5"),39,27,42,46);
                Text("设备电量",100,25,228,17,true);
                Text(!ready?"正在读取设备…":failed?"暂时无法读取，稍后重试":"暂无可显示的设备",100,54,230,13,false);
            }else if(visible.Length==1&&pages==1){
                var d=visible[0];
                rings[0]=new Activity.Gauge(row,33,12,ChargeColor(d.Level));
                Text(d.Name,134,22,203,17,true);
                Status(d.Level<0?"已连接 · 暂无电量数据":d.Link+" 已连接",132,53);
            }else{
                int n=visible.Length;
                double step=n==2?148:109,top=pages>1?-4:0;
                for(int i=0;i<n;i++){
                    double mid=178+step*(i-(n-1)/2d);
                    rings[i]=new Activity.Gauge(row,mid-38,top,ChargeColor(visible[i].Level));
                    var label=U.Text(visible[i].Name,13,U.Muted,true);
                    label.TextAlignment=TextAlignment.Center;
                    label.ToolTip=visible[i].Name+" · "+visible[i].Link+(visible[i].Level<0&&visible[i].Link=="蓝牙"?" · 暂无电量数据":"");
                    U.Add(row,label,mid-step/2+2,top+83,step-4,23);
                }
                if(pages>1){
                    U.Add(row,U.Btn("\uE76B",()=>{page=(page+pages-1)%pages;layout=null;Render();},"上一页","#00FFFFFF",11),111,99,28,23);
                    var num=U.Center(U.Text((page+1)+" / "+pages,12,U.Muted));
                    U.Add(row,new Grid{Children={num}},141,99,74,23);
                    U.Add(row,U.Btn("\uE76C",()=>{page=(page+1)%pages;layout=null;Render();},"下一页","#00FFFFFF",11),217,99,28,23);
                }
            }
        }
        for(int i=0;i<rings.Length;i++)rings[i].Set(visible[i].Level,visible[i].Estimate,ChargeColor(visible[i].Level));
    }
    public void Update(){Poll();Render();}
}


