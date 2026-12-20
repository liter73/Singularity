using System;
public sealed class Run {
    public readonly Cell Graph;
    public readonly Estimate Prediction;
    public readonly bool Experimental;
    public readonly double Hours,Cost,Radius;
    public int Epoch {get;private set;}
    private readonly double final, pace;
    // Fixed campaign seed. Shared path effects survive retries and UI edits.
    static double Noise(string key){
        uint h=2166136261;
        foreach(char c in key) h=unchecked((h^c)*16777619);
        var rng=new Random((int)h);
        return Math.Sqrt(-2*Math.Log(1-rng.NextDouble()))*Math.Cos(2*Math.PI*rng.NextDouble());
    }
    public Run(Library lib,string code,int world=73){
        Graph=new Cell(code);
        if(Graph.F[0]==0)throw new InvalidOperationException("Выход не связан со входом");
        Prediction=lib.Predict(Graph);
        Experimental=code[6]!='0'||Prediction.Distance>3;
        Radius=lib.Radius;
        // Simplified compute envelope. Two M2050, fixed 24% utilization.
        Hours=6.0*Graph.Macs*25000*200/(2*1.03e12*.24*3600);
        Cost=Math.Ceiling(Hours)*2.10;
        double sigma=Experimental?Math.Max(3,Prediction.Spread):Radius/1.645;
        string key=world+"|"+Graph.Key;
        final=Math.Min(99.9,Math.Max(10,Prediction.Mean+sigma*Noise(key+"|quality")));
        pace=22+12*Math.Tanh(Noise(key+"|pace"));
    }
    public double Score {
        get {return 10+(final-10)*(1-Math.Exp(-Epoch/pace))/(1-Math.Exp(-200/pace));}
    }
    public double Paid {get{return Epoch==0?0:2.10*Math.Ceiling(Hours*Epoch/200);}}
    public void Advance(int epoch){
        if(epoch<Epoch||epoch>200)throw new ArgumentOutOfRangeException();
        Epoch=epoch;
    }
}
