using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

// Reads the white seven-segment score in the lower HUD panel.
class ScoreReader {
    static readonly int[] Masks={0x3f,0x06,0x5b,0x4f,0x66,0x6d,0x7d,0x07,0x7f,0x6f};
    static readonly double[,] Seg={{.50,.04},{.94,.25},{.94,.75},{.50,.96},{.06,.75},{.06,.25},{.50,.50}};
    static double Sample(bool[,] pixels,int l,int t,int r,int b,double fx,double fy) {
        int w=r-l+1,h=b-t+1;
        int x=l+(int)Math.Round((w-1)*fx), y=t+(int)Math.Round((h-1)*fy);
        int rx=Math.Max(1,w/9), ry=Math.Max(1,h/14), count=0, total=0;
        for(int j=Math.Max(0,y-ry);j<=Math.Min(pixels.GetLength(0)-1,y+ry);j++)
            for(int i=Math.Max(0,x-rx);i<=Math.Min(pixels.GetLength(1)-1,x+rx);i++) {
                total++; if(pixels[j,i]) count++;
            }
        return total==0?0:Math.Min(1.0,(double)count/total*2.1);
    }
    internal static int Decode(Bitmap bmp) {
        string ignored; return Decode(bmp,out ignored);
    }
    internal static int Decode(Bitmap bmp,out string info) {
        info="Tamaño insuficiente";
        int w=bmp.Width,h=bmp.Height;
        if(w<20 || h<15) return -1;
        bool[,] px=new bool[h,w]; int[] columns=new int[w],rows=new int[h];
        BitmapData data=bmp.LockBits(new Rectangle(0,0,w,h),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
        try {
            byte[] row=new byte[w*4];
            for(int y=0;y<h;y++) {
                Marshal.Copy(IntPtr.Add(data.Scan0,y*data.Stride),row,0,row.Length);
                for(int x=0;x<w;x++) {
                    int lo=Math.Min(row[x*4],Math.Min(row[x*4+1],row[x*4+2]));
                    int hi=Math.Max(row[x*4],Math.Max(row[x*4+1],row[x*4+2]));
                    if(lo>=165 && hi-lo<65) { px[y,x]=true; columns[x]++; rows[y]++; }
                }
            }
        } finally { bmp.UnlockBits(data); }
        int top=0,bottom=h-1;
        while(top<h && rows[top]<2) top++;
        while(bottom>=top && rows[bottom]<2) bottom--;
        int gh=bottom-top+1;
        info="Altura "+gh+"/"+h;
        if(gh<h*.42 || gh>h*.94) return -1;
        List<int[]> runs=new List<int[]>(); int start=-1,last=-1;
        for(int x=0;x<w;x++) {
            if(columns[x]>=2) {
                if(start<0) start=x;
                else if(x-last>Math.Max(2,gh/10)) { runs.Add(new int[]{start,last}); start=x; }
                last=x;
            }
        }
        if(start>=0) runs.Add(new int[]{start,last});
        info="Altura "+gh+"/"+h+" · grupos "+runs.Count;
        if(runs.Count<1 || runs.Count>8) return -1;
        int value=0;
        foreach(int[] run in runs) {
            int l=run[0],r=run[1],gw=r-l+1;
            info="Altura "+gh+" · grupos "+runs.Count+" · ancho "+gw;
            if(gw>gh*.95 || gw<Math.Max(2,gh*.07)) return -1;
            int digit=-1;
            if(gw<gh*.27) digit=1;
            else {
                double[] observed=new double[7];
                for(int i=0;i<7;i++) observed[i]=Sample(px,l,top,r,bottom,Seg[i,0],Seg[i,1]);
                double best=100,second=100;
                for(int d=0;d<10;d++) {
                    double error=0;
                    for(int i=0;i<7;i++) { double expected=(Masks[d]>>i)&1; double delta=observed[i]-expected; error+=delta*delta; }
                    if(error<best) { second=best; best=error; digit=d; } else if(error<second) second=error;
                }
                if(best>2.1 || second-best<.28) {
                    info="Altura "+gh+" · grupos "+runs.Count+" · error "+best.ToString("F1")+" · margen "+(second-best).ToString("F1");
                    return -1;
                }
            }
            if(value>10000000) return -1;
            value=value*10+digit;
        }
        info="Lectura "+value; return value;
    }
}
