using System.Collections.Generic;

// Ignore isolated OCR errors. Retain the last stable score through short read gaps.
class ScoreTracker {
    readonly Queue<int> recent=new Queue<int>();
    int baseline=-1, lower=-1, lowerCount;
    internal int Baseline { get { return baseline; } }
    internal void Reset() { recent.Clear(); baseline=-1; lower=-1; lowerCount=0; }
    internal bool Observe(int value) {
        if(value<0) return false;
        recent.Enqueue(value);
        if(recent.Count>5) recent.Dequeue();
        int matches=0; foreach(int v in recent) if(v==value) matches++;
        if(matches<3) return false;
        if(baseline<0) { baseline=value; return false; }
        if(value<baseline) {
            if(lower==value) lowerCount++; else { lower=value; lowerCount=1; }
            if(lowerCount>=3) { baseline=value; recent.Clear(); lower=-1; lowerCount=0; }
            return false;
        }
        lower=-1; lowerCount=0;
        if(value==baseline) return false;
        int delta=value-baseline; baseline=value;
        return delta>0 && delta<=10000;
    }
}
