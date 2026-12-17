// A strum with frets held sustains until that chord changes.
// Open strums and score events use a short pulse.
class HapticEnvelope {
    readonly object gate=new object();
    bool held;
    int chord;
    long until;
    const int PulseMs=110;
    internal void Reset() {
        lock(gate) { held=false; chord=0; until=0; }
    }
    internal bool Guitar(int frets,bool strum,long now) {
        lock(gate) {
            frets &= 31;
            bool changed=false;
            if(held && frets!=chord) {
                held=false; chord=0; until=0; changed=true;
            }
            if(strum) {
                held=frets!=0; chord=frets;
                until=held?0:now+PulseMs;
                changed=true;
            }
            return changed;
        }
    }
    internal void ShortPulse(long now) {
        lock(gate) { until=now+PulseMs; }
    }
    internal bool Active(long now) {
        lock(gate) { return held || now<until; }
    }
}
