using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Automation;
using System.Windows.Forms;
using Microsoft.Win32;
[assembly:System.Reflection.AssemblyVersion("1.1.0.0")]
[assembly:System.Reflection.AssemblyInformationalVersion("1.10-rc3")]

// Handle the native context request on READ before the form can show Reset/Exit.
sealed class ReadButton : Button {
    readonly Action stop;
    public ReadButton(Action stopReading){stop=stopReading;}
    internal void CheckMenu(ref Message msg){WndProc(ref msg);}
    protected override void WndProc(ref Message m){
        if(m.Msg==0x007B){ // WM_CONTEXTMENU (mouse or keyboard)
            m.Result=IntPtr.Zero;
            stop();
            return;
        }
        base.WndProc(ref m);
    }
}

sealed class Bar : Form {
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
    protected override void WndProc(ref Message m) { if(m.Msg==0x21) { m.Result=(IntPtr)3; return; } base.WndProc(ref m); }
    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams {
        get { var p=base.CreateParams; p.ExStyle |= 0x08000000; return p; }
    }
    readonly Label info = new Label();
    readonly Button[] buttons = new Button[3];
    readonly System.Windows.Forms.Timer clock = new System.Windows.Forms.Timer();
    bool busy;
    IntPtr last;
    DateTime messageUntil;
    static readonly string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"HermesAccessibilityToolbar");
    static readonly string installed=Path.Combine(folder,"Toolbar.exe");
    const string runKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
    const string name="HermesAccessibilityToolbar";
    [STAThread] static int Main(string[] args) {
        if(args.Length==0 && Path.GetFileName(Application.ExecutablePath).Equals("Install-Toolbar.exe",StringComparison.OrdinalIgnoreCase))args=new[]{"--install"};
        if(args.Length==1 && args[0]=="--talk-probe")return TalkProbe.Run();
        if(args.Length==2 && args[0]=="--lease")return Audio.Lease(args[1]);
        if(args.Length==1 && args[0]=="--speak")return Audio.Speak();
        if(args.Length==2 && args[0]=="--probe")return Audio.Probe(args[1]);
        if(args.Length>0 && args[0]=="--test") { ControlsPolicy.Test(); Audio.Test();
            Package.Test();
            if(SharedState.Classify(true,true,true)!="talk"||SharedState.Classify(true,false,true)!="recording"||SharedState.Classify(false,false,false)!="unknown")return 8;
            var longText=new string('x',25000);
            if(JoinRanges(new[]{longText,"middle","last"})!=longText+Environment.NewLine+"middle"+Environment.NewLine+"last" || JoinRanges(new[]{"a\r\n","b"})!="a\r\nb" || JoinRanges(new[]{" "})!=null)return 8;
            if(External(true,true) || !External(true,false) || External(false,false)) throw new InvalidOperationException("Visibility regression");
            if(!IsHermesProcess("Hermes") || !IsHermesProcess("Hermes Agent") || !IsHermesProcess("hermes agent") || IsHermesProcess("Hermes Agent Helper") || IsHermesProcess("OtherHermes")) throw new InvalidOperationException("Hermes process detection failed");
            return 0; }
        SetProcessDPIAware();
        Application.EnableVisualStyles();
        bool first;
        using(var mutex=new Mutex(true,@"Local\HermesAccessibilityToolbar",out first)) {
            if(!first) return 2;
            if(args.Length>0 && args[0]=="--install") {
                Directory.CreateDirectory(folder);
                Package.Install();
                if(!String.Equals(Application.ExecutablePath,installed,StringComparison.OrdinalIgnoreCase))
                    File.Copy(Application.ExecutablePath,installed,true);
                using(var key=Registry.CurrentUser.CreateSubKey(runKey)) key.SetValue(name,"\""+installed+"\"");
                mutex.ReleaseMutex();mutex.Close();
                Process.Start(installed);
                return 0;
            }
            if(args.Length>0 && args[0]=="--uninstall") {
                using(var key=Registry.CurrentUser.CreateSubKey(runKey)) key.DeleteValue(name,false);
                Package.Remove();
                if(File.Exists(installed)) File.Delete(installed);
                if(Directory.Exists(folder) && Directory.GetFileSystemEntries(folder).Length==0) Directory.Delete(folder);
                return 0;
            }
            if(args.Length==0 || args[0]=="--parent")return Package.Listen(args);
            using(var bar=new Bar()) {
                if(args.Length>0 && args[0]=="--smoke") {
                    int before=bar.readEpoch;
                    var msg=Message.Create(bar.buttons[0].Handle,0x007B,bar.buttons[0].Handle,new IntPtr(-1));
                    ((ReadButton)bar.buttons[0]).CheckMenu(ref msg);
                    if(bar.readEpoch!=before+1 || bar.ContextMenuStrip.Visible || bar.IsDisposed)return 1;
                    bar.Show(); Application.DoEvents();
                    return bar.Visible && bar.buttons[2].Right<=bar.ClientSize.Width ? 0 : 1;
                }
                bar.FormClosed+=delegate { Application.ExitThread(); };
                if(args.Length==2 && args[0]=="--parent"){
                    int ownerId;if(!Int32.TryParse(args[1],out ownerId))return 3;
                    Process owner;
                    try{owner=Process.GetProcessById(ownerId);}catch(ArgumentException){return 3;}
                    bar.clock.Tick+=delegate { if(owner.HasExited)bar.Close(); };
                    bar.FormClosed+=delegate {owner.Dispose();};
                }
                bar.Scan(null); Application.Run();
            }
        }
        return 0;
    }
    Bar() {
        Text="Hermes Accessibility Toolbar 1.10 RC3 - External";
        AutoScaleMode=AutoScaleMode.None;
        FormBorderStyle=FormBorderStyle.None; StartPosition=FormStartPosition.Manual;
        TopMost=true; BackColor=Color.FromArgb(18,22,30);
        string[] actions={"READ","MIC","DESKTOP"};
        for(int i=0;i<3;i++) {
            string action=actions[i];
            var b=buttons[i]=action=="READ" ? new ReadButton(StopReading) : new Button();
            b.Text=action; b.AccessibleName=action; b.ForeColor=Color.White;
            b.FlatStyle=FlatStyle.Flat; b.FlatAppearance.BorderSize=2;
            b.BackColor=new[]{Color.Black,Color.Black,Color.Black}[i];
            b.Font=new Font("Segoe UI",18,FontStyle.Bold);
            b.Click+=delegate { Scan(action); };
            Controls.Add(b);
        }
        info.Text="Windows toolbar"; info.ForeColor=Color.White;
        info.Font=new Font("Segoe UI",12,FontStyle.Bold);
        info.TextAlign=ContentAlignment.MiddleCenter;
        Controls.Add(info);
        var menu=new ContextMenuStrip();
        menu.Items.Add("Reset (keep draft)",null,delegate { ResetBar(); });
        menu.Items.Add("Exit toolbar",null,delegate { Close(); });
        ContextMenuStrip=menu;
        reader.SpeakCompleted+=delegate(object sender,System.Speech.Synthesis.SpeakCompletedEventArgs e){
            try{BeginInvoke((Action)delegate{
                if(IsDisposed || e.Prompt!=active)return;
                active=null;audio.Leave(Audio.Mode.Speaker);
                if(e.Error!=null)Notice("Speech failed - check Windows voice");
            });}catch(InvalidOperationException){}
        };
        info.Click+=delegate { ResetBar(); };
        info.AccessibleName="Reset toolbar and keep draft";
        PositionBar(Screen.PrimaryScreen);
        clock.Interval=150; clock.Tick+=delegate { Scan(null); }; clock.Start();
        FormClosed+=delegate { clock.Dispose();reader.Dispose();audio.Dispose(); menu.Dispose(); };
    }
    void PositionBar(Screen screen) {
        var r=screen.WorkingArea;
        int w=Math.Min(WidthForDpi(),r.Width-12)/3, h=Math.Max(48,w/4);
        Bounds=new Rectangle(r.Right-w*3-6,r.Bottom-h-48,w*3,h+42);
        info.SetBounds(0,0,w*3,40);
        for(int i=0;i<3;i++) buttons[i].SetBounds(i*w+2,40,w-4,h);
    }
    int WidthForDpi() { using(var g=CreateGraphics()) return (int)(570*g.DpiX/96); }
    static bool IsHermesProcess(string processName) {
        return String.Equals(processName,"Hermes",StringComparison.OrdinalIgnoreCase) ||
               String.Equals(processName,"Hermes Agent",StringComparison.OrdinalIgnoreCase);
    }
    static bool External(bool valid,bool hermes) { return valid && !hermes; }
    delegate bool Visit(IntPtr h, IntPtr arg);
    [DllImport("user32.dll")] static extern bool EnumWindows(Visit callback,IntPtr arg);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr h,System.Text.StringBuilder text,int size);
    static IntPtr ChatWindow() {
        IntPtr found=IntPtr.Zero; int count=0;
        EnumWindows(delegate(IntPtr w,IntPtr unused){
            if(!IsWindowVisible(w))return true;
            var name=new System.Text.StringBuilder(128);GetClassName(w,name,128);
            if(name.ToString()=="Chrome_WidgetWin_1" && IsHermes(w)){found=w;count++;}
            return count<2;
        },IntPtr.Zero);
        return count==1?found:IntPtr.Zero;
    }
    static bool IsHermes(IntPtr h) {
        if(h==IntPtr.Zero) return false;
        uint pid; GetWindowThreadProcessId(h,out pid);
        try { using(var p=Process.GetProcessById((int)pid)) return IsHermesProcess(p.ProcessName); }
        catch { return false; }
    }
    void Notice(string s) { info.Text=s; messageUntil=DateTime.UtcNow.AddSeconds(3); }
    readonly Take take=new Take();
    readonly System.Speech.Synthesis.SpeechSynthesizer reader=new System.Speech.Synthesis.SpeechSynthesizer();
    readonly Audio audio=new Audio("v1");
    System.Speech.Synthesis.Prompt active;
    static readonly bool integrated=Array.IndexOf(Environment.GetCommandLineArgs(),"--integrated")>=0;
    IntPtr micWindow;
    bool sawRecording;
    void TrackMic(IntPtr h,bool recording,bool transcribing,bool idle){
        if(integrated)return;
        if(recording && audio.Owner==Audio.Mode.Idle && audio.Enter(Audio.Mode.Microphone,0))micWindow=h;
        if(audio.Owner!=Audio.Mode.Microphone || micWindow!=h)return;
        if(recording)sawRecording=true;
        else if(transcribing || (sawRecording && idle)){
            audio.Leave(Audio.Mode.Microphone);micWindow=IntPtr.Zero;sawRecording=false;
        }
    }
    int epoch;
    int readEpoch;
    void StopReading(){
        // A late selection lookup must not restart speech. Leave MIC and draft alone.
        readEpoch++;
        try{
            if(active!=null){
                bool paused=reader.State==System.Speech.Synthesis.SynthesizerState.Paused;
                reader.SpeakAsyncCancelAll();
                if(paused && reader.State==System.Speech.Synthesis.SynthesizerState.Paused)reader.Resume();
                // SpeakCompleted owns release of the audio mutex.
            }else if(buttons[0].Text=="STOP")Audio.HermesSpeech(true);
            buttons[0].AccessibleName=buttons[0].Text="READ";
            Notice("Ready");
        }catch(InvalidOperationException){Notice("Unable to stop reading");}
    }
    void ResetBar(){epoch++;take.Reset();reader.SpeakAsyncCancelAll();
        if(audio.Owner==Audio.Mode.Microphone && !sawRecording){
            audio.Leave(Audio.Mode.Microphone);micWindow=IntPtr.Zero;
        }
        Notice("Reset - draft retained. Check microphone.");}
    static string JoinRanges(IEnumerable<string> ranges){
        var text=new System.Text.StringBuilder();
        foreach(string part in ranges){
            if(String.IsNullOrEmpty(part))continue;
            if(text.Length>0 && !Char.IsWhiteSpace(text[text.Length-1]) && !Char.IsWhiteSpace(part[0]))text.AppendLine();
            text.Append(part);
        }
        string passage=text.ToString();return String.IsNullOrWhiteSpace(passage)?null:passage;
    }
    static string Selected(AutomationElement root){
        var elements=root.FindAll(TreeScope.Descendants,new PropertyCondition(AutomationElement.IsTextPatternAvailableProperty,true));
        foreach(AutomationElement e in elements){
            if(e.Current.IsOffscreen || e.Current.IsPassword)continue;
            object p;if(!e.TryGetCurrentPattern(TextPattern.Pattern,out p))continue;
            var tp=(TextPattern)p;
            if(tp.SupportedTextSelection==SupportedTextSelection.None)continue;
            // All selected ranges of one provider, not every control on the desktop.
            var ranges=tp.GetSelection();
            Array.Sort(ranges,(a,b)=>a.CompareEndpoints(System.Windows.Automation.Text.TextPatternRangeEndpoint.Start,b,System.Windows.Automation.Text.TextPatternRangeEndpoint.Start));
            var parts=new List<string>();
            foreach(var range in ranges)parts.Add(range.GetText(-1));
            var selected=JoinRanges(parts);
            if(selected!=null)return selected;
        }
        return null;
    }
    static string Draft(AutomationElement e){
        if(e==null || e.Current.IsPassword)return null;
        object p;
        if(e.TryGetCurrentPattern(ValuePattern.Pattern,out p))return ((ValuePattern)p).Current.Value;
        if(e.TryGetCurrentPattern(TextPattern.Pattern,out p))return ((TextPattern)p).DocumentRange.GetText(-1);
        return null;
    }
    DateTime nextCheck;
    void Scan(string action) {
        var foreground=GetForegroundWindow();
        if(foreground==Handle || (ContextMenuStrip!=null && ContextMenuStrip.Visible))return;
        bool inChat=IsHermes(foreground);
        bool external=External(foreground!=IntPtr.Zero,inChat);
        if(!external){if(Visible)Hide();last=IntPtr.Zero;if(action!=null || !inChat)return;}
        else if(last!=foreground || !Visible){PositionBar(Screen.FromHandle(foreground));last=foreground;if(!Visible)Show();}
        if(action==null && DateTime.UtcNow<nextCheck)return;
        nextCheck=DateTime.UtcNow.AddMilliseconds(500);
        if(action=="READ" && (buttons[0].Text=="STOP" || Audio.HermesSpeech(false))){
            Notice(Audio.HermesSpeech(true)?"Stopping Hermes":"Hermes stopped");return;
        }

        if(action=="DESKTOP"){
            try{Type shell=Type.GetTypeFromProgID("Shell.Application");
                object obj=Activator.CreateInstance(shell);
                try{shell.InvokeMember("MinimizeAll",System.Reflection.BindingFlags.InvokeMethod,null,obj,null);}
                finally{Marshal.ReleaseComObject(obj);}
            }catch{Notice("Desktop unavailable");}return;
        }
        if(action=="READ" && reader.State==System.Speech.Synthesis.SynthesizerState.Speaking){
            reader.Pause();Notice("Paused");return;
        }
        if(busy){if(action!=null)Notice("Checking Hermes - please press again");return;}
        IntPtr h=inChat?foreground:ChatWindow();
        if(h==IntPtr.Zero){take.Reset();if(action!=null)Notice("Open one Hermes window first");return;}
        busy=true;
        int token=epoch, readToken=readEpoch;
        ThreadPool.QueueUserWorkItem(delegate {
            string status=null,selection=null,id=null,draft=null;
            bool recording=false,wait=false;
            var names=new List<string>();
            var els=new List<AutomationElement>();
            AutomationElement editor=null;
            try{
                var root=AutomationElement.FromHandle(h);
                var condition=new AndCondition(new PropertyCondition(AutomationElement.IsOffscreenProperty,false),
                    new OrCondition(new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button),
                    new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Edit)));
                var cache=new CacheRequest();
                cache.Add(AutomationElement.NameProperty);cache.Add(AutomationElement.ControlTypeProperty);
                cache.Add(AutomationElement.IsEnabledProperty);
                int edits=0;
                AutomationElementCollection all;
                using(cache.Activate())all=root.FindAll(TreeScope.Descendants,condition);
                foreach(AutomationElement el in all){
                    if(el.Cached.ControlType==ControlType.Edit){
                        if(el.Cached.IsEnabled && !el.Current.IsPassword){editor=el;edits++;}
                        continue;
                    }
                    string name=el.Cached.Name;
                    if(name=="Transcribing dictation" || name=="Transcribing" || name=="Transcribing...")wait=true;
                    if(el.Cached.IsEnabled){els.Add(el);names.Add(name);}
                }
                recording=ControlsPolicy.Stop(names)!=-1;
                if(edits==1){
                    draft=Draft(editor);
                    id=h.ToString()+"|"+root.Current.Name+"|"+String.Join(".",editor.GetRuntimeId());
                }
                if(action=="READ" && !recording && !wait)selection=Selected(AutomationElement.FromHandle(foreground));
            }catch{status="Cannot read Hermes controls";}
            try{BeginInvoke((Action)delegate {
                busy=false;
                if(token!=epoch || (action=="READ" && readToken!=readEpoch))return;
                if(GetForegroundWindow()!=foreground || !IsHermes(h) || (action!=null && ChatWindow()!=h))return;
                if(status!=null){take.Reset();Notice(status);return;}
                try{
                    int endTalk=ControlsPolicy.Unique(names,"End voice conversation");
                    if(endTalk>=0){
                        take.Reset();TrackMic(h,false,false,true);
                        buttons[1].AccessibleName=buttons[1].Text="TALK";
                        buttons[1].BackColor=Color.DarkBlue;
                        if(action=="MIC"){
                            object endPattern;
                            if(els[endTalk].Current.IsEnabled && els[endTalk].Current.Name=="End voice conversation" &&
                               els[endTalk].TryGetCurrentPattern(InvokePattern.Pattern,out endPattern))
                                ((InvokePattern)endPattern).Invoke();
                        }else if(action=="READ")Notice("End conversation first");
                        return;
                    }
                    TrackMic(h,recording,wait,ControlsPolicy.Start(names)>=0);
                    take.Update(id,draft,recording,wait);
                    if(recording && reader.State!=System.Speech.Synthesis.SynthesizerState.Ready)reader.SpeakAsyncCancelAll();
                    if(action=="READ"){
                        if(recording || wait || take.Waiting)Notice("Finish dictation first");
                        else if(reader.State==System.Speech.Synthesis.SynthesizerState.Paused)reader.Resume();
                        else if(selection==null)Notice("Highlight text in Hermes first");
                        else if(!audio.Enter(Audio.Mode.Speaker,0))Notice("Audio busy - wait");
                        else {
                            try{active=reader.SpeakAsync(selection);}
                            catch{audio.Leave(Audio.Mode.Speaker);throw;}
                        }
                    }
                    if(action=="MIC"){
                        bool send=take.Ready && !wait && !recording;
                        int i=recording?ControlsPolicy.Stop(names):send?ControlsPolicy.Send(names):ControlsPolicy.Start(names);
                        object pattern;
                        if(wait || take.Waiting)Notice("Waiting for dictation - click status to reset");
                        else if(!recording && reader.State!=System.Speech.Synthesis.SynthesizerState.Ready)Notice("Reset or finish reading first");
                        else if(i<0 || !els[i].TryGetCurrentPattern(InvokePattern.Pattern,out pattern))Notice("No unique control - check Hermes");
                        else if(!recording && (id==null || draft==null))Notice("Cannot identify the chat editor");
                        else if(els[i].Current.Name!=names[i] || !els[i].Current.IsEnabled ||
                            (send && (Draft(editor)!=draft || id!=h.ToString()+"|"+AutomationElement.FromHandle(h).Current.Name+"|"+String.Join(".",editor.GetRuntimeId()))) ||
                            GetForegroundWindow()!=foreground || ChatWindow()!=h){take.Reset();Notice("Chat changed - review again");}
                        else{
                            if(send)take.Reset();
                            else if(!recording){
                                if(!integrated && !audio.Enter(Audio.Mode.Microphone,0)){Notice("Audio busy - wait");return;}
                                micWindow=h;sawRecording=false;take.Begin(id,draft);
                            }
                            ((InvokePattern)pattern).Invoke();
                            Notice(send?"Send requested - check Hermes":recording?"Stopping microphone":"Starting microphone");
                        }
                    }
                    bool playing=reader.State==System.Speech.Synthesis.SynthesizerState.Speaking;
                    bool paused=reader.State==System.Speech.Synthesis.SynthesizerState.Paused;
                    buttons[0].Text=Audio.HermesSpeech(false)?"STOP":playing?"PAUSE":paused?"RESUME":"READ";
                    buttons[1].Text=recording?"MIC ON":wait||take.Waiting?"WAIT":take.Ready?"SEND":"MIC";
                    buttons[1].BackColor=recording?Color.DarkRed:(wait||take.Ready||(take.Waiting&&sawRecording))?Color.DarkGreen:Color.Black;
                    foreach(var b in buttons)b.AccessibleName=b.Text;
                    if(DateTime.UtcNow>=messageUntil)info.Text=(recording?"Recording":take.Ready?"Review draft":playing?"Reading":paused?"Paused":"Windows")+"  |  Click here to reset";
                }catch{take.Reset();Notice("Action failed - check Hermes");}
            });}catch(InvalidOperationException){}
        });
    }
}
