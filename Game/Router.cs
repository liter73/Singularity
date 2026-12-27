using Godot;
using System;
using System.Threading;
using System.Threading.Tasks;

// The way from the internet to this computer. Nobody but the own router is asked: it opens the door while a match needs it and tells the address that the world sees.
public sealed class Router {
    // Nested: the router is open, but there is one more router of the provider before the internet.
    public enum State{Idle,Asking,Open,Nested,Silent,Refused}
    volatile State now;volatile string outside="";int opened;Task work=Task.CompletedTask;
    public State Now=>now;
    public string Outside=>outside;
    public void Open(int port){
        if(now==State.Asking||now is State.Open or State.Nested&&opened==port)return;
        now=State.Asking;outside="";work=work.ContinueWith(_=>{try{Ask(port);}catch(Exception){now=State.Silent;}},TaskScheduler.Default);
    }
    void Ask(int port){
        using var u=new Upnp();
        if(u.Discover(2500,2,"InternetGatewayDevice")!=(int)Upnp.UpnpResult.Success||u.GetGateway() is not {} way||!way.IsValidGateway()){now=State.Silent;return;}
        string seen=u.QueryExternalAddress()??"";
        // Some routers refuse a door for a limited time, others refuse one for ever.
        bool done=u.AddPortMapping(port,port,"Singularity","TCP",0)==(int)Upnp.UpnpResult.Success||u.AddPortMapping(port,port,"Singularity","TCP",6*3600)==(int)Upnp.UpnpResult.Success;
        if(!done){outside=seen;now=State.Refused;return;}
        if(opened!=0&&opened!=port)u.DeletePortMapping(opened,"TCP");
        opened=port;outside=seen;
        now=System.Net.IPAddress.TryParse(seen,out var a)&&Singularity.Addresses.Of(a)==Singularity.Addresses.Kind.World?State.Open:State.Nested;
    }
    // The door is closed again. Before the program ends it waits for that a little.
    public void Close(bool wait=false){
        if(now==State.Idle)return;
        work=work.ContinueWith(_=>{try{
            int port=opened;opened=0;now=State.Idle;outside="";if(port==0)return;
            using var u=new Upnp();if(u.Discover(1500,2,"InternetGatewayDevice")==(int)Upnp.UpnpResult.Success)u.DeletePortMapping(port,"TCP");
        }catch(Exception){now=State.Idle;}},TaskScheduler.Default);
        if(wait)try{work.Wait(2500);}catch(AggregateException){}
    }
}
