using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

static class RiffInput {
    [StructLayout(LayoutKind.Sequential)] struct InterfaceData { public int Size; public Guid Guid; public int Flags; public IntPtr Reserved; }
    [StructLayout(LayoutKind.Explicit,Size=64)] struct Caps {
        [FieldOffset(0)] public ushort Usage;
        [FieldOffset(2)] public ushort Page;
        [FieldOffset(4)] public ushort InputLength;
    }
    [DllImport("hid.dll")] static extern void HidD_GetHidGuid(out Guid g);
    [DllImport("hid.dll",SetLastError=true)] static extern bool HidD_GetPreparsedData(SafeFileHandle h,out IntPtr p);
    [DllImport("hid.dll")] static extern bool HidD_FreePreparsedData(IntPtr p);
    [DllImport("hid.dll")] static extern int HidP_GetCaps(IntPtr p,out Caps caps);
    [DllImport("setupapi.dll",CharSet=CharSet.Unicode,SetLastError=true)] static extern IntPtr SetupDiGetClassDevs(ref Guid g,IntPtr e,IntPtr w,int flags);
    [DllImport("setupapi.dll",SetLastError=true)] static extern bool SetupDiEnumDeviceInterfaces(IntPtr s,IntPtr d,ref Guid g,uint i,ref InterfaceData data);
    [DllImport("setupapi.dll",CharSet=CharSet.Unicode,SetLastError=true)] static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr s,ref InterfaceData d,IntPtr p,int size,out int needed,IntPtr dev);
    [DllImport("setupapi.dll")] static extern bool SetupDiDestroyDeviceInfoList(IntPtr s);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)] static extern SafeFileHandle CreateFile(string path,uint access,uint share,IntPtr sec,uint disposition,uint flags,IntPtr template);
    [DllImport("kernel32.dll",SetLastError=true)] internal static extern bool ReadFile(SafeFileHandle h,byte[] b,int n,out int read,IntPtr overlapped);
    [DllImport("kernel32.dll",SetLastError=true)] internal static extern bool CancelIoEx(SafeFileHandle h,IntPtr overlapped);
    internal static SafeFileHandle Open(out int length) {
        length=0; Guid g; HidD_GetHidGuid(out g);
        IntPtr set=SetupDiGetClassDevs(ref g,IntPtr.Zero,IntPtr.Zero,0x12);
        if(set==new IntPtr(-1)) throw new Win32Exception();
        try {
            for(uint i=0;i<4096;i++) {
                InterfaceData d=new InterfaceData(); d.Size=Marshal.SizeOf(typeof(InterfaceData));
                if(!SetupDiEnumDeviceInterfaces(set,IntPtr.Zero,ref g,i,ref d)) break;
                int n; SetupDiGetDeviceInterfaceDetail(set,ref d,IntPtr.Zero,0,out n,IntPtr.Zero);
                if(n<8) continue; IntPtr p=Marshal.AllocHGlobal(n);
                try {
                    Marshal.WriteInt32(p,IntPtr.Size==8?8:6);
                    if(!SetupDiGetDeviceInterfaceDetail(set,ref d,p,n,out n,IntPtr.Zero)) continue;
                    string path=Marshal.PtrToStringUni(IntPtr.Add(p,4));
                    if(path==null || path.IndexOf("vid_0e6f&pid_024a",StringComparison.OrdinalIgnoreCase)<0) continue;
                    using(SafeFileHandle meta=CreateFile(path,0,3,IntPtr.Zero,3,0,IntPtr.Zero)) {
                        if(meta.IsInvalid) continue; IntPtr pp; Caps caps;
                        if(!HidD_GetPreparsedData(meta,out pp)) continue;
                        try { if(HidP_GetCaps(pp,out caps)!=0x110000 || caps.Page!=1 || caps.Usage!=5 || caps.InputLength<6) continue; }
                        finally { HidD_FreePreparsedData(pp); }
                        SafeFileHandle h=CreateFile(path,0x80000000,3,IntPtr.Zero,3,0,IntPtr.Zero);
                        if(h.IsInvalid) { int error=Marshal.GetLastWin32Error(); h.Dispose(); throw new Win32Exception(error,"No se pudo leer la guitarra"); }
                        length=caps.InputLength; return h;
                    }
                } finally { Marshal.FreeHGlobal(p); }
            }
        } finally { SetupDiDestroyDeviceInfoList(set); }
        throw new Exception("RiffMaster PS4 USB no encontrada.");
    }
    internal static int Strum(byte[] data,int count,int previous) {
        if(count<6 || data[0]!=1) return -2;
        int hat=data[5]&15;
        return (hat==0 || hat==4) && hat!=previous ? hat : -1;
    }
    internal static int Frets(byte[] data,int count) {
        return count>=48 && data[0]==1 ? (data[46] | data[47]) & 31 : 0;
    }
}
