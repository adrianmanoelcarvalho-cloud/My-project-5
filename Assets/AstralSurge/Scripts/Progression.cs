using System;

[Serializable]
public sealed class Progression
{
    public int level=1, points, skillPoints;
    public float xp;
    public int[] attrs={11,10,12,10,9,9}, skills=new int[6];
    public float[] progress=new float[8];
    public bool[] done=new bool[8];
    public static Progression New(bool lyra) => lyra ? new Progression { attrs=new[]{9,11,9,9,13,12} } : new Progression();
    public int Next => (int)Math.Floor(80*Math.Pow(level,1.6)+.5);
    public void Gain(float amount)
    {
        if(level>=50||float.IsNaN(amount)||float.IsInfinity(amount))return;
        xp+=Math.Max(0,amount);
        while(level<50 && xp>=Next){xp-=Next; level++; points+=3; skillPoints++;}
        if(level==50)xp=0;
    }
    // Protect the integer part of Player stats, including future level ups.
    static bool SafeAttribute(int index,int value) => value>0 && index switch {
        0=>300L+28L*value+10L*50<=int.MaxValue,
        1=>70L+3L*value+50<=int.MaxValue,
        _=>true
    };
    public bool Spend(int i,bool skill)
    {
        if(i<0||i>=6)return false;
        if(skill){
            if(skillPoints<=0||skills[i]>=Moves.Caps[i])return false;
            skills[i]++;skillPoints--;
        }else{
            if(points<=0||attrs[i]==int.MaxValue||!SafeAttribute(i,attrs[i]+1))return false;
            attrs[i]++;points--;
        }
        return true;
    }
    public bool IsValid()
    {
        if(level<1||level>50||points<0||points>int.MaxValue-3*(50-level)||
           skillPoints<0||skillPoints>int.MaxValue-(50-level)||!(xp>=0&&xp<Next))return false;
        if(attrs?.Length!=6||skills?.Length!=Moves.Caps.Length||
           progress?.Length!=Moves.Goals.Length||done?.Length!=Moves.Goals.Length)return false;
        for(int i=0;i<skills.Length;i++)
            if(!SafeAttribute(i,attrs[i])||skills[i]<0||skills[i]>Moves.Caps[i])return false;
        foreach(float n in progress)if(!(n>=0)||float.IsInfinity(n))return false;
        return true;
    }
    public int Check()
    {
        int last=-1;
        for(int i=0;i<done.Length;i++){
            if(done[i]||progress[i]<Moves.Goals[i])continue;
            done[i]=true; Gain(Moves.Rewards[i]);last=i;
        }
        return last;
    }
    public Stats Player => new Stats(300+28*attrs[0]+10*level,70+3*attrs[1]+level,
        (5+attrs[1]*.15f)*(1+.1f*skills[5]),attrs[2]+level*.6f,attrs[3]+level*.5f,
        1+(attrs[4]-10)*.012f+(level-1)*.003f,attrs[5]+level*.6f);
}
public readonly struct Stats
{
    public readonly float hp,energy,regen,str,def,speed,ki;
    public Stats(float h,float e,float r,float a,float d,float s,float k)
    {hp=h;energy=e;regen=r;str=a;def=d;speed=s;ki=k;}
    public Stats Form(int i)=>new(hp,energy*Moves.Form[i,4],regen*Moves.Form[i,3],
        str*Moves.Form[i,0],def*Moves.Form[i,1],speed*Moves.Form[i,2],ki*Moves.Form[i,0]);
    public static float Damage(float power,float attack,float defense)=>power*attack*100/(100+3*Math.Max(0,defense));
    public static int Count(int wave)=>wave%4==0?1:Math.Min(3,1+(wave-1)/2);
    public static int Role(int wave,int i)=>wave%4==0?3:wave<=2?wave-1:(wave+i*2+wave/4)%3;
    public static float Tier(int wave)=>1+.22f*(wave-1);
    static readonly float[,] EnemyTable={{1,1.15f,1,.85f,.6f},{.85f,1,.9f,1.1f,.9f},
        {.7f,.7f,.7f,1,1.4f},{3,1.3f,1.3f,1.05f,1.4f},{12,.1f,.5f,.5f,.1f}};
    public static Stats Enemy(int i,float t)=>new(320*EnemyTable[i,0]*t,100,6,9*EnemyTable[i,1]*t,
        8*EnemyTable[i,2]*t,EnemyTable[i,3],8*EnemyTable[i,4]*t);
}

public enum Command { None, Light, Heavy, Blast, Special, Dash, Teleport, Transform }
public static class Rules
{
    public static bool Allowed(Strike current,float t,Command next)
    {
        if(current==Strike.None)return true;
        if(!Moves.Get(current).Cancel(t))return false;
        return next switch {
            Command.Light=>Moves.Get(current).Next!=Strike.None,
            Command.Heavy=>current==Strike.light4,
            Command.Dash or Command.Teleport=>true,
            Command.None=>current!=Strike.special,
            _=>false
        };
    }
    public static float Guard(float damage,int rank)=>damage*.2f*(1-.1f*rank);
    public static bool Parry(float time,Strike hit)=>time<.2f && hit<Strike.blast;
    public static int NextForm(int level,int current,float energy)
    {
        int max=level>=6?2:1;
        if(current>=max||energy<Moves.Form[current+1,6])return 0;
        return current+1;
    }
}
