using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;
using Windows.Devices.Enumeration;
using Windows.Devices.Bluetooth;
using Windows.Devices.Bluetooth.Advertisement;
using Windows.Storage.Streams;

// Query connected endpoints, then join their separate audio/HID battery nodes by container.
static class BluetoothPower {
    const string Connected="System.Devices.Aep.IsConnected",Container="System.Devices.Aep.ContainerId";
    const string Product="{2BD67D8B-8BEB-48D5-87E0-6CDA3428040A} 8",Vendor="{2BD67D8B-8BEB-48D5-87E0-6CDA3428040A} 7";
    const string Battery="{104EA319-6EE2-4701-BD47-8DDBF425BBE5} 2",Stamp="{104EA319-6EE2-4701-BD47-8DDBF425BBE5} 7";
    public sealed class Device {
        public string Id,Name,Link="蓝牙";
        public int Level=-1,MaxModel;
        public bool Estimate;
        public DateTime Seen;
    }
    static DeviceInformationCollection Find(string query,DeviceInformationKind kind,params string[] fields){
        var op=DeviceInformation.FindAllAsync(query,fields,kind);
        var done=new TaskCompletionSource<bool>();
        op.Completed=(a,s)=>done.TrySetResult(true);
        if(!done.Task.Wait(3500)){op.Cancel();throw new TimeoutException();}
        return op.GetResults();
    }
    static object Get(DeviceInformation d,string name){
        object value;return d.Properties.TryGetValue(name,out value)?value:null;
    }
    static int Number(DeviceInformation d,string field){
        var v=Get(d,field);return v==null?-1:Convert.ToInt32(v);
    }
    // A paired AEP may keep IsConnected=true after the audio link has gone.
    const string Outputs="System.Devices.InterfaceClassGuid:=\"{E6327CAD-DCEC-4949-AE8A-991E976A79D2}\" AND System.Devices.InterfaceEnabled:=System.StructuredQueryType.Boolean#True";
    const string NodeContainer="System.Devices.ContainerId";
    static DeviceWatcher outputs;
    static int revision;
    public static int Revision{get{return Volatile.Read(ref revision);}}
    public static void Watch(){
        if(outputs!=null)return;
        try{
            var watcher=DeviceInformation.CreateWatcher(Outputs);
            watcher.Added+=(s,d)=>Interlocked.Increment(ref revision);
            watcher.Removed+=(s,d)=>Interlocked.Increment(ref revision);
            watcher.Start();outputs=watcher;
        }catch(Exception e){Data.Log("Audio watcher "+e.GetType().Name);}
    }
    public static void Stop(){
        if(outputs==null)return;
        Interlocked.Increment(ref revision);
        try{outputs.Stop();}catch(Exception){}
        outputs=null;
    }
    static bool IsPods(Device d){
        return d.MaxModel!=0||d.Name.IndexOf("AirPods",StringComparison.OrdinalIgnoreCase)>=0;
    }
    internal static bool Online(Device d,HashSet<Guid> live,HashSet<Guid> audio){
        Guid id;
        if(!Guid.TryParse(d.Id,out id))return !IsPods(d);
        return IsPods(d)?audio.Contains(id):live.Contains(id);
    }
    static List<Device> ConnectedDevices(){
        var items=new Dictionary<string,Device>();
        foreach(var query in new[]{
            BluetoothDevice.GetDeviceSelectorFromConnectionStatus(BluetoothConnectionStatus.Connected),
            BluetoothLEDevice.GetDeviceSelectorFromConnectionStatus(BluetoothConnectionStatus.Connected)}){
            foreach(var d in Find(query,DeviceInformationKind.AssociationEndpoint,Connected,Container,Vendor,Product,Battery)){
                if(!true.Equals(Get(d,Connected))||String.IsNullOrWhiteSpace(d.Name))continue;
                Guid container;
                string id=Guid.TryParse(Convert.ToString(Get(d,Container)),out container)&&container!=Guid.Empty?
                    container.ToString("B"):d.Id;
                Device item;
                if(!items.TryGetValue(id,out item))items[id]=item=new Device{Id=id,Name=d.Name};
                int pid=Number(d,Product);
                if(Number(d,Vendor)==76&&(pid==0x200A||pid==0x201F||pid==0x202D)){
                    item.MaxModel=pid;item.Name="AirPods Max";
                }
                int n=Number(d,Battery);
                if(n>=0&&n<=100)item.Level=n;
            }
        }
        var live=new HashSet<Guid>();var audio=new HashSet<Guid>();
        Guid key;
        if(items.Values.Any(IsPods)){
            foreach(var d in Find(Outputs,DeviceInformationKind.DeviceInterface,NodeContainer))
                if(Guid.TryParse(Convert.ToString(Get(d,NodeContainer)),out key))audio.Add(key);
        }
        if(items.Values.Any(x=>!IsPods(x))){
            foreach(var d in Find("System.Devices.Connected:=System.StructuredQueryType.Boolean#True",DeviceInformationKind.DeviceContainer))
                if(Guid.TryParse(d.Id,out key))live.Add(key);
        }
        return items.Values.Where(d=>Online(d,live,audio)).OrderBy(a=>a.Name).ThenBy(a=>a.Id).ToList();
    }
    static void WindowsLevel(Device item){
        Guid container;
        if(!Guid.TryParse(item.Id,out container))return;
        DateTime latest=DateTime.MinValue;
        foreach(var node in Find("System.Devices.ContainerId:=\""+container.ToString("B")+"\"",DeviceInformationKind.Device,Battery,Stamp)){
            int n=Number(node,Battery);
            if(n<0||n>100)continue;
            object raw=Get(node,Stamp);
            var time=raw is DateTimeOffset?((DateTimeOffset)raw).UtcDateTime:DateTime.MinValue;
            if(time>=latest){latest=time;item.Level=n;}
        }
    }

    // One short passive listen for a connected Max without a native battery reading.
    // Use the public battery bucket only. Ignore unrelated or ambiguous broadcasts.
    static int Listen(int product,int generation){
        var watch=new BluetoothLEAdvertisementWatcher{ScanningMode=BluetoothLEScanningMode.Passive};
        var seen=new Dictionary<ulong,int>();
        var first=new TaskCompletionSource<bool>();
        Windows.Foundation.TypedEventHandler<BluetoothLEAdvertisementWatcher,BluetoothLEAdvertisementReceivedEventArgs> handler=(s,e)=>{
            try{
                if(e.RawSignalStrengthInDBm < -66)return;
                foreach(var part in e.Advertisement.GetManufacturerDataByCompanyId(76)){
                    using(var reader=DataReader.FromBuffer(part.Data)){
                        if(reader.UnconsumedBufferLength<27||reader.ReadByte()!=7||reader.ReadByte()!=25)continue;
                        reader.ReadByte();
                        if((reader.ReadByte()|(reader.ReadByte()<<8))!=product)continue;
                        reader.ReadByte();
                        int battery=reader.ReadByte(),low=battery&15,high=battery>>4;
                        int bucket=high==15?low:low==15?high:-1;
                        if(bucket<0||bucket>10)continue;
                        lock(seen)seen[e.BluetoothAddress]=bucket*10;
                        first.TrySetResult(true);
                    }
                }
            }catch(Exception){}
        };
        watch.Received+=handler;
        try{
            watch.Start();
            for(int i=0;i<60;i++){
                if(Revision!=generation)return -1;
                if(first.Task.Wait(200)){Thread.Sleep(850);break;}
            }
            lock(seen)return seen.Count==1?seen.Values.First():-1;
        }finally{
            watch.Received-=handler;
            watch.Stop();
        }
    }
    public static Device[] Read(Device[] previous,Action<Device[]> preview=null){
        int generation=Revision;
        var items=ConnectedDevices();bool listened=false;
        foreach(var item in items){
            if(item.Level<0)WindowsLevel(item);
            if(item.Level>=0||item.MaxModel==0||items.Count(x=>x.MaxModel==item.MaxModel)!=1)continue;
            var old=previous.FirstOrDefault(x=>x.Id==item.Id&&x.Estimate);
            var age=old==null?Double.MaxValue:(DateTime.UtcNow-old.Seen).TotalSeconds;
            if(age<0)age=Double.MaxValue;
            if(age>=50){
                if(!listened&&preview!=null){
                    var snapshot=items.Select(d=>previous.FirstOrDefault(o=>o.Id==d.Id&&(!o.Estimate||(DateTime.UtcNow-o.Seen).TotalSeconds<120))
                        ??new Device{Id=d.Id,Name=d.Name,Level=d.Level}).ToArray();
                    preview(snapshot);
                }
                listened=true;
                try{item.Level=Listen(item.MaxModel,generation);}catch(Exception){item.Level=-1;}
                if(item.Level>=0){item.Estimate=true;item.Seen=DateTime.UtcNow;}
            }
            if(item.Level<0&&age<120){
                item.Estimate=true;item.Level=old.Level;item.Seen=old.Seen;
            }
        }
        if(listened){
            var connected=ConnectedDevices();
            items.RemoveAll(d=>!connected.Any(c=>c.Id==d.Id));
        }
        return items.ToArray();
    }
}



