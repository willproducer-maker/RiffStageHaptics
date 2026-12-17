using System;
using System.Drawing;
using System.Drawing.Imaging;
class ScoreReaderTest {
    static int[] masks={0x3f,0x06,0x5b,0x4f,0x66,0x6d,0x7d,0x07,0x7f,0x6f};
    static Rectangle[] segments={new Rectangle(3,0,14,3),new Rectangle(17,3,3,12),new Rectangle(17,17,3,12),new Rectangle(3,29,14,3),new Rectangle(0,17,3,12),new Rectangle(0,3,3,12),new Rectangle(3,15,14,3)};
    static int Main() {
        int failures=0;
        foreach(string s in new string[]{"0","1","2","3","4","5","6","7","8","9","670","12345","888888"}) {
            using(Bitmap b=new Bitmap(172,50,PixelFormat.Format32bppArgb)) {
                using(Graphics g=Graphics.FromImage(b)) {
                    g.Clear(Color.FromArgb(20,25,30));
                    for(int i=0;i<s.Length;i++) {
                        int d=s[i]-'0',x=166-(s.Length-i)*24;
                        for(int j=0;j<7;j++) if((masks[d]&(1<<j))!=0) {
                            Rectangle r=segments[j]; r.Offset(x,8); g.FillRectangle(Brushes.White,r);
                        }
                    }
                }
                int read=ScoreReader.Decode(b), expected=Int32.Parse(s);
                Console.WriteLine(s+" -> "+read);
                if(read!=expected) failures++;
            }
        }
        return failures==0?0:1;
    }
}
