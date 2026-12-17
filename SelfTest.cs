using System;

class SelfTest {
    static int checks;
    static void Check(bool ok,string name) {
        if(!ok) throw new Exception("Falló: "+name);
        checks++;
    }
    static int Main() {
        try {
            ScoreTracker t=new ScoreTracker();
            Check(!t.Observe(0) && !t.Observe(0) && !t.Observe(0) && t.Baseline==0,"base cero");
            Check(!t.Observe(100) && !t.Observe(-1) && !t.Observe(100) && t.Observe(100),"aumento con lectura perdida");
            Check(!t.Observe(100) && !t.Observe(100),"sin duplicados");
            Check(!t.Observe(9999) && !t.Observe(100),"ruido aislado");
            Check(!t.Observe(0) && !t.Observe(0) && !t.Observe(0) && !t.Observe(0) && !t.Observe(0) && t.Baseline==0,"reinicio de ronda");
            Check(!t.Observe(50) && !t.Observe(50) && t.Observe(50),"nueva ronda");
            t.Reset(); Check(t.Baseline==-1,"reinicio completo");
            byte[] b={1,0,0,0,0,0};
            Check(RiffInput.Strum(b,6,-1)==0,"arriba");
            Check(RiffInput.Strum(b,6,0)==-1,"sin repetición");
            b[5]=4; Check(RiffInput.Strum(b,6,0)==4,"abajo");
            b[5]=8; Check(RiffInput.Strum(b,6,4)==-1,"reposo");
            Check(RiffInput.Strum(b,4,0)==-2,"informe corto");
            Console.WriteLine(checks+" comprobaciones superadas."); return 0;
        } catch(Exception e) { Console.WriteLine(e.Message); return 1; }
    }
}
