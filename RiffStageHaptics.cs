using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32.SafeHandles;

class RiffStageHaptics {
    bool autoStart;
    [StructLayout(LayoutKind.Sequential)] struct RECT { public int Left,Top,Right,Bottom; }
    [StructLayout(LayoutKind.Sequential)] struct POINT { public int X,Y; }
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
    [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h,out RECT r);
    [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr h,ref POINT p);
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h,int id,uint mod,uint key);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h,int id);
    class MainForm : Form {
        internal Action Hot;
        protected override void WndProc(ref Message m) {
            if(m.Msg==0x0312 && m.WParam.ToInt32()==9 && Hot!=null) Hot();
            base.WndProc(ref m);
        }
    }
    MainForm form;
    ComboBox mode; NumericUpDown intensity; Button start,stop,test;
    Label state,stats; TextBox report;
    volatile bool running,testing;
    volatile byte level;
    SafeFileHandle pad,guitar;
    int padLength,guitarLength,selected,pulses,strums,changes,reads,lastScore=-1;
    string failure;
    Thread coordinator,reader,writer,tester;
    readonly AutoResetEvent signal=new AutoResetEvent(false);
    readonly HapticEnvelope envelope=new HapticEnvelope();
    readonly Stopwatch clock=Stopwatch.StartNew();
    long lastSignal;
    void Ui(Action a) {
        try { if(!form.IsDisposed && form.IsHandleCreated) form.BeginInvoke(a); }
        catch(InvalidOperationException) {}
    }
    static bool ScoreArea(out Rectangle area) {
        area=Rectangle.Empty;
        IntPtr w=GetForegroundWindow(); uint pid;
        if(w==IntPtr.Zero) return false;
        GetWindowThreadProcessId(w,out pid);
        try {
            using(Process p=Process.GetProcessById((int)pid))
                if(!String.Equals(p.ProcessName,"StageTour",StringComparison.OrdinalIgnoreCase)) return false;
        } catch { return false; }
        RECT r; POINT point=new POINT();
        if(!GetClientRect(w,out r) || !ClientToScreen(w,ref point)) return false;
        int cw=r.Right-r.Left,ch=r.Bottom-r.Top;
        if(cw<640 || ch<360) return false;
        area=new Rectangle(point.X+(int)Math.Round(cw*.320),point.Y+(int)Math.Round(ch*.575),
            (int)Math.Round(cw*.067),(int)Math.Round(ch*.035));
        return SystemInformation.VirtualScreen.Contains(area);
    }
    static int ReadScore(Rectangle r) {
        using(Bitmap b=new Bitmap(r.Width,r.Height,PixelFormat.Format32bppArgb)) {
            using(Graphics g=Graphics.FromImage(b)) g.CopyFromScreen(r.Location,Point.Empty,r.Size,CopyPixelOperation.SourceCopy);
            return ScoreReader.Decode(b);
        }
    }
    void Pulse() {
        long now=Stopwatch.GetTimestamp();
        lock(signal) {
            if(lastSignal!=0 && (now-lastSignal)*1000/Stopwatch.Frequency<120) return;
            lastSignal=now;
            envelope.ShortPulse(clock.ElapsedMilliseconds);
            signal.Set();
        }
    }
    void End() {
        running=false; signal.Set();
        SafeFileHandle h=guitar;
        if(h!=null && !h.IsClosed) { try { RiffInput.CancelIoEx(h,IntPtr.Zero); } catch {} }
    }
    void WriteLoop() {
        try {
            bool on=false;
            long refresh=0;
            while(running) {
                long now=clock.ElapsedMilliseconds;
                bool active=envelope.Active(now);
                if(active && (!on || now>=refresh)) {
                    PruebaDualSenseUSB.Send(pad,padLength,level);
                    Interlocked.Increment(ref pulses);
                    on=true; refresh=now+250;
                } else if(!active && on) {
                    PruebaDualSenseUSB.Send(pad,padLength,0); on=false;
                }
                signal.WaitOne(on?10:50);
            }
        } catch(Exception e) { failure="Salida USB: "+e.Message; End(); }
        finally { try { PruebaDualSenseUSB.Send(pad,padLength,0); } catch {} }
    }
    void ReadGuitar() {
        byte[] data=new byte[guitarLength]; int last=-1;
        try {
            while(running) {
                int count;
                if(!RiffInput.ReadFile(guitar,data,data.Length,out count,IntPtr.Zero)) {
                    if(running) throw new Exception("Se interrumpió la lectura HID.");
                    break;
                }
                if(count<6 || data[0]!=1) continue;
                int hat=data[5]&15;
                bool strum=RiffInput.Strum(data,count,last)>=0;
                if(strum) Interlocked.Increment(ref strums);
                if(envelope.Guitar(RiffInput.Frets(data,count),strum,clock.ElapsedMilliseconds)) signal.Set();
                last=hat;
            }
        } catch(Exception e) { if(running) { failure="Guitarra: "+e.Message; End(); } }
    }
    void Session() {
        ScoreTracker tracker=new ScoreTracker();
        long absentSince=0,uiTime=0;
        try {
            writer=new Thread(WriteLoop); writer.IsBackground=true; writer.Start();
            if(selected==1) {
                reader=new Thread(ReadGuitar); reader.IsBackground=true; reader.Start();
            }
            while(running) {
                if(selected==0) {
                    Rectangle area,check;
                    long now=Stopwatch.GetTimestamp();
                    if(!ScoreArea(out area)) {
                        if(absentSince==0) absentSince=now;
                        if((now-absentSince)*1000/Stopwatch.Frequency>2500) tracker.Reset();
                        Thread.Sleep(180); continue;
                    }
                    absentSince=0;
                    int value=ReadScore(area);
                    if(ScoreArea(out check) && check==area) {
                        if(value>=0) { reads++; lastScore=value; }
                        if(tracker.Observe(value)) { changes++; Pulse(); }
                    }
                    Thread.Sleep(25);
                } else Thread.Sleep(100);
                long tick=Stopwatch.GetTimestamp();
                if(uiTime==0 || (tick-uiTime)*1000/Stopwatch.Frequency>500) {
                    int p=pulses,s=strums,c=changes,r=reads,v=lastScore;
                    Ui(delegate { stats.Text="Pulsos USB "+p+"  ·  Rasgueos "+s+"  ·  Cambios "+c+"  ·  Puntuación "+(v<0?"—":v.ToString()); });
                    uiTime=tick;
                }
            }
        } catch(Exception e) { failure="Lectura: "+e.Message; }
        finally {
            End();
            if(reader!=null && reader.IsAlive) reader.Join(1000);
            if(writer!=null && writer.IsAlive) writer.Join(1500);
            if(guitar!=null) { guitar.Dispose(); guitar=null; }
            if(pad!=null) { pad.Dispose(); pad=null; }
            int p=pulses,s=strums,c=changes,r=reads,v=lastScore; string err=failure;
            Ui(delegate {
                SetControls(false); state.Text=err??"Detenido. Salida USB apagada.";
                stats.Text="Pulsos USB "+p+"  ·  Rasgueos "+s+"  ·  Cambios "+c;
                report.Text="Lecturas válidas: "+r+"\r\nÚltima puntuación leída: "+(v<0?"sin lectura":v.ToString())+
                    "\r\nPulsos enviados a Windows: "+p+"\r\n"+(err??"");
            });
        }
    }
    void SetControls(bool active) {
        start.Enabled=!active && !testing; stop.Enabled=active;
        test.Enabled=!active && !testing; mode.Enabled=!active && !testing; intensity.Enabled=!active && !testing;
    }
    void Start() {
        if(running || testing) return;
        try {
            selected=mode.SelectedIndex;
            level=(byte)(intensity.Value*255/100);
            pad=PruebaDualSenseUSB.Find(out padLength);
            if(selected==1) guitar=RiffInput.Open(out guitarLength);
            pulses=strums=changes=reads=0; lastScore=-1; lastSignal=0; failure=null;
            envelope.Reset();
            while(signal.WaitOne(0)) {}
            reader=null; writer=null; running=true;
            SetControls(true); state.Text="Activo. Vuelve a Stage Tour.";
            coordinator=new Thread(Session); coordinator.IsBackground=true; coordinator.Start();
            form.WindowState=FormWindowState.Minimized;
        } catch(Exception e) {
            running=false;
            if(guitar!=null) { guitar.Dispose(); guitar=null; }
            if(pad!=null) { pad.Dispose(); pad=null; }
            SetControls(false); state.Text="Error: "+e.Message;
        }
    }
    void Test() {
        if(running || testing) return;
        byte strength=(byte)(intensity.Value*255/100);
        testing=true; SetControls(false); state.Text="Enviando pulso USB de 800 ms…";
        tester=new Thread(delegate() {
            string result;
            try {
                int len; using(SafeFileHandle h=PruebaDualSenseUSB.Find(out len)) {
                    try { PruebaDualSenseUSB.Send(h,len,strength); Thread.Sleep(800); }
                    finally { PruebaDualSenseUSB.Send(h,len,0); }
                }
                result="Windows aceptó el pulso de prueba y la parada.";
            } catch(Exception e) { result="Error USB: "+e.Message; }
            testing=false;
            Ui(delegate { SetControls(false); state.Text=result; });
        });
        tester.IsBackground=true; tester.Start();
    }
    void Run() {
        SetProcessDPIAware(); Application.EnableVisualStyles();
        form=new MainForm(); form.Text="Riff Stage Haptics · USB"; form.ClientSize=new Size(640,385);
        form.StartPosition=FormStartPosition.CenterScreen;
        form.Hot=delegate { if(running) { End(); form.WindowState=FormWindowState.Normal; } };
        Label title=new Label(); title.SetBounds(20,12,590,26); title.Text="Stage Tour  ·  DualSense Edge USB";
        Label explanation=new Label(); explanation.SetBounds(20,42,600,43);
        explanation.Text="Rasgueo inmediato mantiene la vibración mientras sostienes el mismo traste. Aciertos estimados usa la puntuación visible.";
        mode=new ComboBox(); mode.SetBounds(20,92,330,27); mode.DropDownStyle=ComboBoxStyle.DropDownList;
        mode.Items.Add("Aciertos estimados · puntuación visible"); mode.Items.Add("Rasgueo inmediato · todas las notas"); mode.SelectedIndex=1;
        Label il=new Label(); il.SetBounds(365,95,82,25); il.Text="Intensidad %";
        intensity=new NumericUpDown(); intensity.SetBounds(454,92,68,26); intensity.Minimum=1; intensity.Maximum=100; intensity.Value=100;
        start=new Button(); start.SetBounds(20,132,140,34); start.Text="Iniciar"; start.Click+=delegate { Start(); };
        stop=new Button(); stop.SetBounds(171,132,115,34); stop.Text="Detener"; stop.Enabled=false; stop.Click+=delegate { End(); };
        test=new Button(); test.SetBounds(298,132,166,34); test.Text="Probar pulso USB"; test.Click+=delegate { Test(); };
        state=new Label(); state.SetBounds(20,177,600,40); state.Text="Conecta el DualSense por USB. Cierra otros puentes antes de iniciar.";
        stats=new Label(); stats.SetBounds(20,217,600,27); stats.Text="Pulsos USB 0  ·  Rasgueos 0  ·  Cambios 0";
        report=new TextBox(); report.SetBounds(20,249,598,100); report.Multiline=true; report.ReadOnly=true; report.ScrollBars=ScrollBars.Vertical;
        report.Text="Ctrl+Shift+F10 detiene la sesión y abre este panel. La lectura visual necesita Stage Tour en primer plano.";
        form.Controls.AddRange(new Control[]{title,explanation,mode,il,intensity,start,stop,test,state,stats,report});
        form.Shown+=delegate {
            if(!RegisterHotKey(form.Handle,9,0x0002|0x0004|0x4000,0x79)) report.Text="Atajo ocupado. Usa Detener en el panel.";
            if(autoStart) form.BeginInvoke((Action)delegate { Start(); });
        };
        form.FormClosing+=delegate {
            End();
            if(coordinator!=null && coordinator.IsAlive) coordinator.Join(2500);
            if(tester!=null && tester.IsAlive) tester.Join(1200);
            UnregisterHotKey(form.Handle,9);
        };
        Application.Run(form);
    }
    [STAThread] static void Main(string[] args) {
        using(Mutex single=new Mutex(false,@"Local\RiffStageHapticsBridge")) {
            bool acquired=false;
            try {
                try { acquired=single.WaitOne(0); } catch(AbandonedMutexException) { acquired=true; }
                if(!acquired) { MessageBox.Show("El puente ya está abierto.","Riff Stage Haptics"); return; }
                RiffStageHaptics app=new RiffStageHaptics();
                app.autoStart=Array.Exists(args,delegate(string a) { return String.Equals(a,"--auto",StringComparison.OrdinalIgnoreCase); });
                app.Run();
            } finally { if(acquired) single.ReleaseMutex(); }
        }
    }
}
