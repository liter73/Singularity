namespace Singularity.Race;
public sealed class Draft {
    public string Layout {get;set;}=CellGraph.Standard;
    public int Layers {get;set;}=24;
    public int Width {get;set;}=1024;
    public int Tokens {get;set;}=22;
    public int Context {get;set;}=1024;
    public TextMix Corpus {get;set;}=Science.Mix[0];
    public int Field {get;set;}
    public int Node {get;set;}
    public int Budget {get;set;}=6000;
    public int Target {get;set;}
    public float[] X {get;set;}={100,265,448,265,448,667};
    public float[] Y {get;set;}={311,265,265,365,365,311};
}
