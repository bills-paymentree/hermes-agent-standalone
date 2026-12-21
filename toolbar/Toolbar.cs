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
[assembly:System.Reflection.AssemblyVersion("1.0.0.0")]
[assembly:System.Reflection.AssemblyInformationalVersion("1.00-preview.1")]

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
        if(args.Length>0 && args[0]=="--test") { ControlsPolicy.Test(); return 0; }
        SetProcessDPIAware();
        Application.EnableVisualStyles();
        bool first;
        using(var mutex=new Mutex(true,@"Local\HermesAccessibilityToolbar",out first)) {
            if(!first) return 2;
            if(args.Length>0 && args[0]=="--install") {
                Directory.CreateDirectory(folder);
                if(!String.Equals(Application.ExecutablePath,installed,StringComparison.OrdinalIgnoreCase))
                    File.Copy(Application.ExecutablePath,installed,true);
                using(var key=Registry.CurrentUser.CreateSubKey(runKey)) key.SetValue(name,"\""+installed+"\"");
                mutex.ReleaseMutex();
                Process.Start(installed);
                return 0;
            }
            if(args.Length>0 && args[0]=="--uninstall") {
                using(var key=Registry.CurrentUser.CreateSubKey(runKey)) key.DeleteValue(name,false);
                if(File.Exists(installed)) File.Delete(installed);
                if(Directory.Exists(folder) && Directory.GetFileSystemEntries(folder).Length==0) Directory.Delete(folder);
                return 0;
            }
            using(var bar=new Bar()) {
                if(args.Length>0 && args[0]=="--smoke") {
                    bar.Show(); Application.DoEvents();
                    return bar.Visible && bar.buttons[2].Right<=bar.ClientSize.Width ? 0 : 1;
                }
                Application.Run(bar);
            }
        }
        return 0;
    }
    Bar() {
        Text="Hermes Accessibility Toolbar 1.00 preview";
        AutoScaleMode=AutoScaleMode.None;
        FormBorderStyle=FormBorderStyle.None; StartPosition=FormStartPosition.Manual;
        TopMost=true; BackColor=Color.FromArgb(18,22,30);
        string[] actions={"Mic","Send","Read"};
        for(int i=0;i<3;i++) {
            string action=actions[i];
            var b=buttons[i]=new Button();
            b.Text=action; b.AccessibleName=action; b.ForeColor=Color.White;
            b.FlatStyle=FlatStyle.Flat; b.FlatAppearance.BorderSize=2;
            b.BackColor=new[]{Color.DarkGreen,Color.MidnightBlue,Color.Indigo}[i];
            b.Font=new Font("Segoe UI",21,FontStyle.Bold);
            b.Click+=delegate { Scan(action); };
            Controls.Add(b);
        }
        info.Text="Open a Hermes chat"; info.ForeColor=Color.White;
        info.Font=new Font("Segoe UI",12,FontStyle.Bold);
        info.TextAlign=ContentAlignment.MiddleCenter;
        Controls.Add(info);
        var menu=new ContextMenuStrip();
        menu.Items.Add("Exit toolbar",null,delegate { Close(); });
        ContextMenuStrip=menu;
        PositionBar(Screen.PrimaryScreen);
        clock.Interval=900; clock.Tick+=delegate { Scan(null); }; clock.Start();
        FormClosed+=delegate { clock.Dispose(); menu.Dispose(); };
    }
    void PositionBar(Screen screen) {
        var r=screen.WorkingArea;
        int w=Math.Min(WidthForDpi(),r.Width-12)/3, h=w/2;
        Bounds=new Rectangle(r.Left+(r.Width-w*3)/2,r.Bottom-h-48,w*3,h+42);
        info.SetBounds(0,0,w*3,40);
        for(int i=0;i<3;i++) buttons[i].SetBounds(i*w+2,40,w-4,h);
    }
    int WidthForDpi() { using(var g=CreateGraphics()) return (int)(570*g.DpiX/96); }
    static bool IsHermes(IntPtr h) {
        if(h==IntPtr.Zero || IsIconic(h)) return false;
        uint pid; GetWindowThreadProcessId(h,out pid);
        try { using(var p=Process.GetProcessById((int)pid)) return p.ProcessName.Equals("Hermes",StringComparison.OrdinalIgnoreCase); }
        catch { return false; }
    }
    void Notice(string s) { info.Text=s; messageUntil=DateTime.UtcNow.AddSeconds(3); }
    void Scan(string action) {
        if(busy) { if(action!=null) Notice("Busy - press again"); return; }
        IntPtr h=GetForegroundWindow();
        if(!IsHermes(h)) {
            Hide(); last=IntPtr.Zero; return;
        }
        if(last!=h) { PositionBar(Screen.FromHandle(h)); last=h; Show(); }
        busy=true;
        ThreadPool.QueueUserWorkItem(delegate {
            string status=null; bool recording=false,reading=false;
            try {
                var root=AutomationElement.FromHandle(h);
                var condition=new AndCondition(
                    new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button),
                    new PropertyCondition(AutomationElement.IsEnabledProperty,true),
                    new PropertyCondition(AutomationElement.IsOffscreenProperty,false));
                var cache=new CacheRequest(); cache.Add(AutomationElement.NameProperty);
                AutomationElementCollection els;
                using(cache.Activate()) els=root.FindAll(TreeScope.Descendants,condition);
                var names=new List<string>();
                foreach(AutomationElement el in els) names.Add(el.Cached.Name);
                recording=names.Contains("Turn off dictation")||names.Contains("Stop dictation");
                reading=names.Contains("Stop reading");
                if(action!=null) {
                    int index=ControlsPolicy.Find(names,action);
                    object pattern;
                    if(index<0) status=action+" unavailable - check the chat";
                    else if(!els[index].TryGetCurrentPattern(InvokePattern.Pattern,out pattern)) status="Control unavailable";
                    else if(GetForegroundWindow()!=h || !IsHermes(h) || els[index].Current.Name!=names[index]) status="Chat changed - try again";
                    else { ((InvokePattern)pattern).Invoke(); status=names[index]+" requested"; }
                } else if(ControlsPolicy.Find(names,"Mic")<0 && !recording) status="Open chat or check voice settings";
            } catch { status="Cannot reach Hermes controls"; }
            try { BeginInvoke((Action)delegate {
                busy=false;
                if(GetForegroundWindow()!=h) { Hide(); last=IntPtr.Zero; return; }
                buttons[0].Text=recording?"Stop mic":"Mic";
                buttons[0].BackColor=recording?Color.DarkRed:Color.DarkGreen;
                buttons[2].Text=reading?"Stop read":"Read";
                foreach(var b in buttons) b.AccessibleName=b.Text;
                if(action!=null) Notice(status);
                else if(DateTime.UtcNow>=messageUntil) info.Text=status??(recording?"Recording":reading?"Reading":"Hermes");
            }); } catch(InvalidOperationException) {}
        });
    }
}
