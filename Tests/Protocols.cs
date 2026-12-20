using Singularity.Race;
// Published test columns, kept separate from the fictional commercial estimates.
static class Protocols {
    record Pair(string Label,double First,double Second);
    public static void Check(){
        // Dong & Yang, NAS-Bench-201, table 5. REA is the mean over search runs.
        var vision=new[]{new Pair("ResNet",93.97,70.86),new Pair("REA mean",93.92,71.84)};
        if(vision.MaxBy(p=>p.First)==vision.MaxBy(p=>p.Second))throw new Exception("CIFAR protocols collapsed");
        // Devlin et al., table 1: QNLI and SST-2 accuracy.
        var text=new[]{new Pair("GPT",87.4,91.3),new Pair("BERT base",90.5,93.5)};
        foreach(var p in vision.Concat(text)){
            double loss(double accuracy)=>1000*(100-accuracy);
            if(Math.Abs(loss(p.First)-loss(p.Second))<1)throw new Exception();
            Console.WriteLine($"{p.Label}: per 100k examples, one dollar per error: {loss(p.First):F0} vs {loss(p.Second):F0}");
        }
    }
}
