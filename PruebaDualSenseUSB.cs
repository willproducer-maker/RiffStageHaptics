using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32.SafeHandles;

class PruebaDualSenseUSB {
    [StructLayout(LayoutKind.Sequential)] struct InterfaceData {
        public int Size; public Guid Guid; public int Flags; public IntPtr Reserved;
    }
    [StructLayout(LayoutKind.Explicit, Size=64)] struct Caps {
        [FieldOffset(0)] public ushort Usage;
        [FieldOffset(2)] public ushort UsagePage;
        [FieldOffset(6)] public ushort OutputLength;
    }
    [DllImport("hid.dll")] static extern void HidD_GetHidGuid(out Guid guid);
    [DllImport("hid.dll", SetLastError=true)] static extern bool HidD_GetPreparsedData(SafeFileHandle h, out IntPtr p);
    [DllImport("hid.dll")] static extern bool HidD_FreePreparsedData(IntPtr p);
    [DllImport("hid.dll")] static extern int HidP_GetCaps(IntPtr p, out Caps caps);
    [DllImport("setupapi.dll", CharSet=CharSet.Unicode, SetLastError=true)] static extern IntPtr SetupDiGetClassDevs(ref Guid guid, IntPtr e, IntPtr hwnd, int flags);
    [DllImport("setupapi.dll", SetLastError=true)] static extern bool SetupDiEnumDeviceInterfaces(IntPtr set, IntPtr dev, ref Guid guid, uint i, ref InterfaceData data);
    [DllImport("setupapi.dll", CharSet=CharSet.Unicode, SetLastError=true)] static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr set, ref InterfaceData data, IntPtr detail, int size, out int needed, IntPtr dev);
    [DllImport("setupapi.dll")] static extern bool SetupDiDestroyDeviceInfoList(IntPtr set);
    [DllImport("kernel32.dll", CharSet=CharSet.Unicode, SetLastError=true)] static extern SafeFileHandle CreateFile(string path, uint access, uint share, IntPtr security, uint disposition, uint flags, IntPtr template);
    [DllImport("kernel32.dll", SetLastError=true)] static extern bool WriteFile(SafeFileHandle h, byte[] bytes, int count, out int written, IntPtr overlapped);

    internal static SafeFileHandle Find(out int length) {
        length=0; Guid guid; HidD_GetHidGuid(out guid);
        IntPtr set=SetupDiGetClassDevs(ref guid,IntPtr.Zero,IntPtr.Zero,0x12);
        if(set==new IntPtr(-1)) throw new Win32Exception();
        try {
            for(uint i=0;i<4096;i++) {
                InterfaceData d=new InterfaceData(); d.Size=Marshal.SizeOf(typeof(InterfaceData));
                if(!SetupDiEnumDeviceInterfaces(set,IntPtr.Zero,ref guid,i,ref d)) break;
                int n; SetupDiGetDeviceInterfaceDetail(set,ref d,IntPtr.Zero,0,out n,IntPtr.Zero);
                if(n<8) continue;
                IntPtr buf=Marshal.AllocHGlobal(n);
                try {
                    Marshal.WriteInt32(buf,IntPtr.Size==8?8:6);
                    if(!SetupDiGetDeviceInterfaceDetail(set,ref d,buf,n,out n,IntPtr.Zero)) continue;
                    string path=Marshal.PtrToStringUni(IntPtr.Add(buf,4));
                    if(path==null || path.IndexOf("vid_054c&pid_0df2",StringComparison.OrdinalIgnoreCase)<0) continue;
                    using(SafeFileHandle meta=CreateFile(path,0,3,IntPtr.Zero,3,0,IntPtr.Zero)) {
                        if(meta.IsInvalid) continue;
                        IntPtr p; Caps caps;
                        if(!HidD_GetPreparsedData(meta,out p)) continue;
                        try { if(HidP_GetCaps(p,out caps)!=0x110000 || caps.UsagePage!=1 || caps.Usage!=5 || caps.OutputLength<48) continue; }
                        finally { HidD_FreePreparsedData(p); }
                        SafeFileHandle h=CreateFile(path,0x40000000,3,IntPtr.Zero,3,0,IntPtr.Zero);
                        if(h.IsInvalid) { int error=Marshal.GetLastWin32Error(); h.Dispose(); throw new Win32Exception(error,"Windows denegó la escritura HID"); }
                        length=caps.OutputLength; return h;
                    }
                } finally { Marshal.FreeHGlobal(buf); }
            }
        } finally { SetupDiDestroyDeviceInfoList(set); }
        throw new Exception("No se encontró un DualSense Edge USB accesible. Comprueba el cable y cierra otras aplicaciones que usen el mando.");
    }
    internal static void Send(SafeFileHandle h,int length,byte strength) {
        byte[] b=new byte[length]; b[0]=2; b[1]=2; b[3]=strength; b[4]=strength; b[39]=4;
        int written;
        if(!WriteFile(h,b,b.Length,out written,IntPtr.Zero)) throw new Win32Exception();
        if(written!=b.Length) throw new Exception("Informe HID incompleto.");
    }
    [STAThread] static void Main() {
        Application.EnableVisualStyles();
        Form f=new Form(); f.Text="Prueba DualSense Edge USB"; f.Width=470; f.Height=235;
        f.StartPosition=FormStartPosition.CenterScreen; f.FormBorderStyle=FormBorderStyle.FixedDialog;
        f.MaximizeBox=false;
        Label label=new Label(); label.SetBounds(20,18,415,76); label.Text="Envía un pulso USB de 800 ms al 40 %. No instala controladores ni cambia ajustes.";
        Button button=new Button(); button.SetBounds(20,100,160,36); button.Text="Probar vibración";
        Label status=new Label(); status.SetBounds(20,145,415,50); status.Text="Esperando prueba.";
        button.Click+=delegate {
            button.Enabled=false;
            try {
                int length; using(SafeFileHandle h=Find(out length)) {
                    try { Send(h,length,102); Thread.Sleep(800); }
                    finally { Send(h,length,0); }
                }
                status.Text="Windows aceptó el pulso y la parada. Confirma si lo sentiste.";
            } catch(Exception e) { status.Text="Error: "+e.Message; }
            finally { button.Enabled=true; }
        };
        f.Controls.Add(label); f.Controls.Add(button); f.Controls.Add(status); Application.Run(f);
    }
}
