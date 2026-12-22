using System;
using System.Threading;
using System.Diagnostics;
using System.Speech.Synthesis;
using System.Windows.Forms;

// All calls for one instance run on its owning thread. No recursive acquisition.
sealed class Audio : IDisposable {
    internal enum Mode { Idle, Microphone, Speaker }
    readonly Mutex gate;
    public Mode Owner {get; private set;}
    public Audio(string name){gate=new Mutex(false,@"Local\HermesToolbar.Audio."+name);}
    public bool Enter(Mode m,int timeout){
        if(m==Mode.Idle || Owner!=Mode.Idle)return false;
        try {if(!gate.WaitOne(timeout))return false;}
        catch(AbandonedMutexException){} // WaitOne transferred ownership.
        Owner=m;return true;
    }
    public void Leave(Mode m){
        if(m!=Owner || m==Mode.Idle)return;
        gate.ReleaseMutex();Owner=Mode.Idle;
    }
    public void Dispose(){Leave(Owner);gate.Dispose();}
    public static int Speak(){
        try{
            string text=new System.IO.StreamReader(Console.OpenStandardInput(),System.Text.Encoding.UTF8).ReadToEnd();
            if(String.IsNullOrWhiteSpace(text))return 3;
            using(var a=new Audio("v1")){
                if(!a.Enter(Mode.Speaker,Timeout.Infinite))return 4;
                using(var s=new SpeechSynthesizer()){s.Speak(text);}
            }
            return 0;
        }catch{return 5;}
    }
    public static int Probe(string key){
        Guid id;
        if(!Guid.TryParse(key,out id))return 9;
        using(var a=new Audio(id.ToString())){
            return a.Enter(Mode.Speaker,0)?0:6;
        }
    }
    static void Expect(string key,int code){
        using(var p=Process.Start(Application.ExecutablePath,"--probe "+key)){
            if(!p.WaitForExit(5000)||p.ExitCode!=code)throw new Exception("Audio contention test");
        }
    }
    public static void Test(){
        string key=Guid.NewGuid().ToString();
        using(var a=new Audio(key)){
            if(!a.Enter(Mode.Microphone,0)||a.Enter(Mode.Speaker,0))throw new Exception();
            a.Leave(Mode.Speaker);Expect(key,6);
            a.Leave(Mode.Microphone);Expect(key,0);
            if(!a.Enter(Mode.Speaker,0)||a.Enter(Mode.Microphone,0))throw new Exception();
            Expect(key,6);
            a.Leave(Mode.Speaker);Expect(key,0);
        }
    }
}