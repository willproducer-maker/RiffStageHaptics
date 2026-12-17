using System;
class HapticEnvelopeTest {
    static int tests;
    static void Check(bool ok,string name) {
        if(!ok) throw new Exception(name);
        tests++;
    }
    static void Main() {
        HapticEnvelope e=new HapticEnvelope();
        Check(!e.Active(0),"initial off");
        e.Guitar(1,false,0);
        Check(!e.Active(1),"fret alone does not start");
        e.Guitar(1,true,10);
        Check(e.Active(11) && e.Active(5000),"sustain while held");
        e.Guitar(1,false,5001);
        Check(e.Active(6000),"unchanged chord");
        e.Guitar(0,false,6001);
        Check(!e.Active(6001),"release stops");
        e.Guitar(3,true,7000);
        e.Guitar(1,false,7100);
        Check(!e.Active(7100),"chord change stops");
        e.Guitar(0,true,8000);
        Check(e.Active(8109) && !e.Active(8110),"open strum pulse");
        e.ShortPulse(9000);
        Check(e.Active(9109) && !e.Active(9110),"score pulse");
        e.Guitar(4,true,10000);
        e.Reset();
        Check(!e.Active(10001),"reset");
        byte[] report=new byte[64]; report[0]=1; report[46]=1; report[47]=16;
        Check(RiffInput.Frets(report,64)==17 && RiffInput.Frets(report,6)==0,"fret report");
        Console.WriteLine(tests+" pruebas superadas.");
    }
}
