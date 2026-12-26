using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;
using System.Diagnostics;

static class ReceiverPower {
 const string RegistryPath=@"SYSTEM\CurrentControlSet\Control\DeviceClasses\{4d1e55b2-f16f-11cf-88cb-001111000030}";
 [DllImport("kernel32.dll",SetLastError=true,CharSet=CharSet.Unicode)]static extern SafeFileHandle CreateFile(string path,uint access,uint share,IntPtr sa,uint creation,uint flags,IntPtr tpl);
 [DllImport("hid.dll")]static extern bool HidD_GetPreparsedData(SafeFileHandle h,out IntPtr p);
 [DllImport("hid.dll")]static extern bool HidD_FreePreparsedData(IntPtr p);
 [DllImport("hid.dll")]static extern int HidP_GetCaps(IntPtr p,[Out]ushort[] caps);
 [DllImport("kernel32.dll",SetLastError=true)] static extern bool CancelIoEx(SafeFileHandle file,IntPtr op);
 static ushort[] Cap(SafeFileHandle h){
    IntPtr p;var c=new ushort[32];
    if(HidD_GetPreparsedData(h,out p)){
      try{if(HidP_GetCaps(p,c)!=0x110000)throw new IOException();}
      finally{HidD_FreePreparsedData(p);}
    }
    return c;
 }
 static byte[] Ask(FileStream f,int length,byte[] request,int echo){
    var block=new byte[length];request.CopyTo(block,0);
    var wr=f.BeginWrite(block,0,length,null,null);
    using(var signal=wr.AsyncWaitHandle){
       if(!signal.WaitOne(350)){CancelIoEx(f.SafeFileHandle,IntPtr.Zero);return null;}
       f.EndWrite(wr);
    }
    var timer=Stopwatch.StartNew();
    while(timer.ElapsedMilliseconds<450){
        var buf=new byte[length];
        var read=f.BeginRead(buf,0,length,null,null);
        using(var signal=read.AsyncWaitHandle){
          if(!signal.WaitOne(450)){CancelIoEx(f.SafeFileHandle,IntPtr.Zero);return null;}
          int size=f.EndRead(read);if(size!=length)continue;
          if(buf.Take(echo).SequenceEqual(request.Take(echo)))return buf;
        }
    }
    return null;
 }


 // Only open the known vendor collections. Do not touch input collections or configure the devices.
 static byte[] Query(string[] paths,string target,int page,int usage,int size,Func<FileStream,byte[]> query){
    string prefix="##?#HID#VID_"+target+"#";
    foreach(string entry in paths){
        if(!entry.StartsWith(prefix,StringComparison.OrdinalIgnoreCase))continue;
        try{
            using(var h=CreateFile(@"\\?\"+entry.Substring(4),0xc0000000,3,IntPtr.Zero,3,0x40000000,IntPtr.Zero)){
                if(h.IsInvalid)continue;
                var c=Cap(h);
                if(c[1]!=page||c[0]!=usage||c[2]!=size||c[3]!=size)continue;
                using(var fs=new FileStream(h,FileAccess.ReadWrite,1,true)){
                    var reply=query(fs);if(reply!=null)return reply;
                }
            }
        }catch(IOException){}catch(UnauthorizedAccessException){}
    }
    return null;
 }
 static byte[] Keyboard(string[] paths,bool wired){
    // Azoth X power page. On the shared Omni receiver check the paired model first.
    if(wired)return Query(paths,"0B05&PID_1C24&MI_01",0xFF00,1,65,f=>Ask(f,65,new byte[]{0,0x12,1},3));
    var paired=Query(paths,"0B05&PID_1ACE&MI_02&Col01",0xFF02,1,64,f=>Ask(f,64,new byte[]{1,0xA0},2));
    if(paired==null)return null;
    for(int j=5;j+3<paired.Length;j+=4){
        int product=paired[j]+(paired[j+1]<<8);
        if(product==0)break;
        if(product==0x1C25)return Query(paths,"0B05&PID_1ACE&MI_02&Col02",0xFF00,1,64,f=>Ask(f,64,new byte[]{2,0x12,1},3));
    }
    return null;
 }
 static byte[] Mouse(string[] paths,bool wired){
    // HID++ 2.0: look up Unified Battery on this device, then read GetStatus.
    string model=wired?"C0A8":"C54D";
    byte index=(byte)(wired?255:1);
    return Query(paths,"046D&PID_"+model+"&MI_02&Col02",0xFF00,2,20,f=>{
        var map=Ask(f,20,new byte[]{0x11,index,0,0x0D,0x10,4},4);
        if(map==null||map[4]==0||map[4]>=0xFE)return null;
        return Ask(f,20,new byte[]{0x11,index,map[4],0x1D},4);
    });
 }
 internal static BluetoothPower.Device[] Slots(){
    return new[]{
        new BluetoothPower.Device{Id="azoth",Name="夜魔 X",Link="未读到电量"},
        new BluetoothPower.Device{Id="superstrike",Name="罗技 GPW6",Link="未读到电量"}
    };
 }
 public static BluetoothPower.Device[] Read(){
    var result=Slots();
    string[] paths;
    using(var reg=Registry.LocalMachine.OpenSubKey(RegistryPath))paths=reg.GetSubKeyNames();
    for(int i=0;i<2;i++){
        bool keyboard=i==0;
        foreach(bool wired in new[]{true,false}){
            byte[] b=keyboard?Keyboard(paths,wired):Mouse(paths,wired);
            if(b==null)continue;
            int level=keyboard?b[6]:b[4];
            if(level>100||keyboard&&b[3]!=0||!keyboard&&level==0&&b[5]==0)continue;
            result[i].Level=level;
            result[i].Link=wired?"USB":keyboard?"ROG OMNI":"LIGHTSPEED";
            break;
        }
    }
    return result.Where(d=>d.Level>=0).ToArray();
 }
}

