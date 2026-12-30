using UnityEngine;

// Local port of the project's existing AudioFx.startMusic sequence.
// PCM generation is independent of render timing and touches no Unity objects.
public sealed class ArenaMusic
{
    static readonly float[] roots={220f,174.6f,261.6f,196f};
    static readonly float[] scale={0f,3f,7f,10f,12f,15f,19f};
    const int Rate=24000;
    const double Step=60.0/116/2;
    long samples;
    int noise=71;
    float hi;
    public volatile float intensity;
    public AudioClip Clip {get;}
    public ArenaMusic()
    {
        Clip=AudioClip.Create("Astral Surge",Rate*60,1,Rate,true,Read);
    }
    static double Env(double age,double length,double gain)
    {
        if(age>=length)return 0;
        return gain*System.Math.Pow(.0001/gain,age/length);
    }
    void Read(float[] pcm)
    {
        double power=intensity;
        for(int i=0;i<pcm.Length;i++,samples++){
            double time=samples/(double)Rate;
            long step=(long)(time/Step);
            int bar=(int)(step/8%4);
            double root=roots[bar],t=time-step*Step;
            double bassAge=t+(step%2)*Step;
            double saw=root*.5*bassAge;
            double sum=(2*(saw-System.Math.Floor(saw+.5)))*Env(bassAge,Step*1.6,.16+power*.1);
            double pitch=root*2*System.Math.Pow(2,scale[(int)((step*3+bar*2)%scale.Length)]/12.0);
            double wave=pitch*t;
            sum+=(1-4*System.Math.Abs(wave-System.Math.Floor(wave+.5)))*Env(t,Step*.9,.1+power*.06);
            if(step%4==0&&t<.12){
                double decay=System.Math.Log(40.0/110)/.12;
                double phase=110*(System.Math.Exp(decay*t)-1)/decay;
                sum+=System.Math.Sin(2*System.Math.PI*phase)*Env(t,.12,.35);
            }
            if(power>.4&&step%2==1&&t<.05){
                noise=unchecked(1664525*noise+1013904223);
                float n=noise/2147483648f;
                sum+=(n-hi)*Env(t,.05,.045);hi=n;
            }
            pcm[i]=(float)sum;
        }
    }
}
