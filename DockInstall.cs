#if LOCAL_DOCK
using System;
using System.IO;
using System.IO.Compression;

using System.Net.Http;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Threading;


// Only process the pinned upstream archive. It is data, never a child process.
static class DockInstall {
    const string Url="https://github.com/ramensoftware/windhawk/releases/download/v1.7.3/windhawk_setup.exe";
    const string Digest="5116CC1703384AAC88B8D7A3B57F172AEA5DA32B6DF7355FB2F8247D23813C8F";
    const int Size=11570480;
    static Stream Resource(string name){
        return Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
    }
    static string Hash(byte[] bytes,int offset,int count){
        using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(bytes,offset,count)).Replace("-","");
    }
    static string[] Manifest(){
        using(var reader=new StreamReader(Resource("RuntimeFiles")))
            return reader.ReadToEnd().Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries);
    }
    internal static void VerifyRuntime(string folder){
        foreach(string row in Manifest()){
            var f=row.Split(' ');
            var bytes=File.ReadAllBytes(Path.Combine(folder,f[0]));
            if(bytes.Length!=int.Parse(f[2])||Hash(bytes,0,bytes.Length)!=f[3])
                throw new InvalidDataException("组件校验失败 "+Path.GetFileName(f[0]));
        }
    }
    internal static byte[] GetArchive(string folder,Action<string> status,CancellationToken cancel){
        var local=Path.Combine(folder,"windhawk_setup.exe");
        if(File.Exists(local)){
            status("正在核对离线包");
            if(new FileInfo(local).Length!=Size)throw new InvalidDataException("请移走同目录下版本不匹配的 windhawk_setup.exe");
            return File.ReadAllBytes(local);
        }
        status("正在连接 GitHub");
        System.Net.ServicePointManager.SecurityProtocol=System.Net.SecurityProtocolType.Tls12;
        using(var client=new HttpClient()){
            client.DefaultRequestHeaders.UserAgent.ParseAdd("LumaDesk/0.2.0");
            using(var r=client.GetAsync(Url,HttpCompletionOption.ResponseHeadersRead,cancel).GetAwaiter().GetResult()){
                r.EnsureSuccessStatusCode();
                if(r.RequestMessage.RequestUri.Scheme!="https")throw new InvalidDataException("下载地址无效");
                using(var s=r.Content.ReadAsStreamAsync().GetAwaiter().GetResult())
                using(cancel.Register(s.Dispose)){
                    byte[] bytes=new byte[Size];
                    int used=0,last=-1;
                    while(used<Size){
                        cancel.ThrowIfCancellationRequested();
                        int n=s.Read(bytes,used,Math.Min(65536,Size-used));
                        if(n==0)throw new EndOfStreamException("下载中断");
                        used+=n;
                        int pc=used*100/Size;
                        if(pc!=last){status("下载 Windhawk 1.7.3    "+pc+"%");last=pc;}
                    }
                    return bytes;
                }
            }
        }
    }
    static string Target(string folder,string name){
        var path=Path.GetFullPath(Path.Combine(folder,name));
        if(!path.StartsWith(folder+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("无效的组件路径");
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        return path;
    }
    internal static void Prepare(string target,byte[] archive,Action<string> status,CancellationToken cancel){
        if(archive.Length!=Size||Hash(archive,0,archive.Length)!=Digest)
            throw new InvalidDataException("安装包与官方 SHA-256 不符，请重新下载");
        cancel.ThrowIfCancellationRequested();
        status("正在校验并解压组件");
        string dest=target.TrimEnd('\\'), stage=dest+".part-"+Guid.NewGuid().ToString("N");
        Directory.CreateDirectory(stage);
        try{
            // NSIS solid LZMA block of this exact signed release. File positions and
            // lengths correspond to the decoded stream, verified independently.
            using(var input=new MemoryStream(archive))
            using(var output=new MemoryStream(56491975)){
                input.Position=91648+28;
                var decoder=new SevenZip.Compression.LZMA.Decoder();
                var properties=new byte[5];input.Read(properties,0,5);
                decoder.SetDecoderProperties(properties);
                decoder.Code(input,output,-1,56491975,null);
                if(output.Length!=56491975)throw new InvalidDataException("数据不完整");
                foreach(string row in Manifest()){
                    cancel.ThrowIfCancellationRequested();
                    var f=row.Split(' ');
                    using(var file=File.Create(Target(stage,f[0])))
                        file.Write(output.GetBuffer(),int.Parse(f[1]),int.Parse(f[2]));
                }
            }
            VerifyRuntime(stage);
            status("正在准备五个模块和玻璃样式");
            using(var pack=new ZipArchive(Resource("DockModules"),ZipArchiveMode.Read,false,Encoding.UTF8)){
                foreach(var entry in pack.Entries){
                    if(entry.Name.Length==0)continue;
                    using(var from=entry.Open())using(var to=File.Create(Target(stage,entry.FullName)))from.CopyTo(to);
                }
            }
            foreach(string sub in new[]{@"ModsWritable\mod-task",@"ModsWritable\mod-status","Symbols"})
                Directory.CreateDirectory(Path.Combine(stage,@"AppData\Engine",sub));
            cancel.ThrowIfCancellationRequested();
            if(Directory.Exists(dest))Directory.Move(dest,dest+".backup-"+Guid.NewGuid().ToString("N"));
            Directory.Move(stage,dest);
        }finally{
            if(Directory.Exists(stage))Directory.Delete(stage,true);
        }
    }
}
#endif
