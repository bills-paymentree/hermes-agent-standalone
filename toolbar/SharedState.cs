using System;
using System.IO;
using System.Text;
using System.Diagnostics;
using System.Windows.Automation;
// Per-user heartbeat, never audio, selected text, agent identity or drafts.
internal static class SharedState {
    internal static string Home { get {return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"HermesAccessibilityToolbar");} }
    internal static string FileName {get{return Path.Combine(Home,"audio-state.json");}}
    internal static string Classify(bool mic,bool talk,bool idle){return talk?"talk":mic?"recording":idle?"idle":"unknown";}
    static string Scan(){
        bool mic=false,talk=false,idle=false,unknown=false;
        int session;using(var current=Process.GetCurrentProcess())session=current.SessionId;
        foreach(string app in new[]{"Hermes Agent","Hermes"})foreach(var p in Process.GetProcessesByName(app))using(p){
            if(p.SessionId!=session || p.MainWindowHandle==IntPtr.Zero)continue;
            var r=AutomationElement.FromHandle(p.MainWindowHandle);
            var filter=new AndCondition(new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button),new PropertyCondition(AutomationElement.IsOffscreenProperty,false));
            bool found=false;
            {var cache=new CacheRequest();
                cache.Add(AutomationElement.NameProperty);cache.Add(AutomationElement.IsEnabledProperty);
                using(cache.Activate())foreach(AutomationElement e in r.FindAll(TreeScope.Descendants,filter)){
                    switch(e.Cached.Name){
                    case "End voice conversation":talk=true;found=true;break;
                    case "Turn off dictation":case "Stop dictation":mic=true;found=true;break;
                    case "Dictate":if(e.Cached.IsEnabled){idle=true;found=true;}break;
                    }
                }
            }
            if(!found)unknown=true;
        }
        return Classify(mic,talk,idle&&!unknown);
    }
    static void Publish(string state){
        Directory.CreateDirectory(Home);string tmp=FileName+".tmp";
        File.WriteAllText(tmp,"{\"schema\":1,\"state\":\""+state+"\",\"utc\":\""+DateTime.UtcNow.ToString("o")+"\"}",new UTF8Encoding(false));
        if(File.Exists(FileName))File.Replace(tmp,FileName,null);else File.Move(tmp,FileName);
    }
    internal static void Tick(){
        try{Publish(Scan());}catch{try{Publish("unknown");}catch(IOException){ }catch(UnauthorizedAccessException){ }}
    }
    internal static bool AllowSpeech(){
        try{var age=DateTime.UtcNow-File.GetLastWriteTimeUtc(FileName);return age.TotalSeconds>=0 && age.TotalSeconds<2 && File.ReadAllText(FileName).Contains("\"state\":\"idle\"") && Scan()=="idle";}catch{return false;}
    }
}
