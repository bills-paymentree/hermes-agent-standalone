using System;
using System.IO;
using System.Reflection;
using System.Text;
using System.Diagnostics;
using System.Threading;
internal static class Package {
    static string Target {get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"hermes","desktop-plugins","toolbar-permissions","plugin.js");}}
    static byte[] Plugin(){using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("toolbar.plugin.js"))using(var buffer=new MemoryStream()){stream.CopyTo(buffer);return buffer.ToArray();}}
    static bool Same(string path,byte[] bytes){return File.Exists(path)&&System.Linq.Enumerable.SequenceEqual(File.ReadAllBytes(path),bytes);}
    public static void Test(){string js=Encoding.UTF8.GetString(Plugin());foreach(string item in new[]{"toolbarMic","toolbar-permissions","data-approval-run","data-approval-deny"})if(!js.Contains(item))throw new Exception(item);}
    public static void Install(){
        Test();var path=Target;var bytes=Plugin();if(Same(path,bytes))return;
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        string tmp=path+"."+Guid.NewGuid().ToString("N");
        try{
            File.WriteAllBytes(tmp,bytes);
            if(File.Exists(path)){
                if(!File.ReadAllText(path).StartsWith("// Shared toolbar: presentation only."))throw new IOException("Unrecognized extension");
                File.Replace(tmp,path,Path.Combine(SharedState.Home,"previous-"+Guid.NewGuid().ToString("N")+".js"));
            }else File.Move(tmp,path);
        }finally{if(File.Exists(tmp))File.Delete(tmp);}
        if(!Same(path,bytes))throw new IOException("Extension mismatch");
    }
    public static void Remove(){if(Same(Target,Plugin()))File.Delete(Target);}
    public static int Listen(string[] args){
        Process owner=null;
        if(args.Length==2 && args[0]=="--parent"){
            int pid;if(!int.TryParse(args[1],out pid))return 3;
            try{owner=Process.GetProcessById(pid);}catch(ArgumentException){return 3;}
        }
        using(owner){while(owner==null||!owner.HasExited){SharedState.Tick();Thread.Sleep(350);}}
        return 0;
    }
}
