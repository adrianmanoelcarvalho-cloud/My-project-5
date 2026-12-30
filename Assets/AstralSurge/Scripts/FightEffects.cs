using UnityEngine;
using UnityEngine.InputSystem;

public partial class Fighter
{
    sealed class Shot
    {
        public Combatant owner;
        public Vector3 pos,dir;
        public float life;
        public LineRenderer trail;
    }
    sealed class Ring
    {
        public LineRenderer line;
        public float life,size;
        public Vector3 pos;
        public string label;
    }
    readonly Shot[] shots=new Shot[24];
    readonly Ring[] sparks=new Ring[18];
    readonly AuraFx[] auras=new AuraFx[4];
    int spark;
    float volume,intensity,pressure,duelTime;
    Combatant rival;
    Material ink;
    MaterialPropertyBlock props;
    AudioSource audioFx;
    AudioClip hit;
    public enum Cue { Transform, Warp, Dash, Swing, Parry, Guard, Burst, Blast, Heavy, Punch }
    readonly AudioClip[] cues=new AudioClip[System.Enum.GetNames(typeof(Cue)).Length];
    public void Sfx(Cue cue,float gain=1f)
    {
        var clip=cues[(int)cue];
        if(!clip){Sound(1);return;}
        audioFx.pitch=1;
        audioFx.PlayOneShot(clip,volume*gain);
    }
    static readonly int TintId=Shader.PropertyToID("_BaseColor");
    static readonly int Emission=Shader.PropertyToID("_EmissionColor");
    void InitFx()
    {
        var shader=Shader.Find("Universal Render Pipeline/Lit");
        ink=new Material(shader);ink.EnableKeyword("_EMISSION");
        props=new MaterialPropertyBlock();
        for(int i=0;i<4;i++)auras[i]=AuraFx.Create(transform);
        InitKamehameha();
        for(int i=0;i<shots.Length;i++)shots[i]=new Shot{trail=Line(2,.32f)};
        for(int i=0;i<sparks.Length;i++)sparks[i]=new Ring{line=Line(30,.065f)};
        for(int i=0;i<cues.Length;i++)cues[i]=Resources.Load<AudioClip>("GFZCombat/"+(Cue)i);
        audioFx=gameObject.AddComponent<AudioSource>();audioFx.playOnAwake=false;
        var data=new float[4800];var rng=new System.Random(74);
        for(int i=0;i<data.Length;i++){
            float t=i/24000f;
            data[i]=(.65f*Mathf.Sin(780*t-1450*t*t)+.32f*((float)rng.NextDouble()*2-1))*Mathf.Exp(-27*t);
        }
        hit=AudioClip.Create("Impact",data.Length,1,24000,false);hit.SetData(data,0);
    }
    void OnDestroy(){ReleaseFinals();DestroyKamehameha();if(ink)Destroy(ink);if(hit)Destroy(hit);}
    void Sound(float pitch){audioFx.pitch=pitch;audioFx.PlayOneShot(hit,volume);}
    LineRenderer Line(int count,float width)
    {
        var go=new GameObject("FX");go.transform.SetParent(transform,false);
        var l=go.AddComponent<LineRenderer>();l.sharedMaterial=ink;l.useWorldSpace=true;
        l.positionCount=count;l.loop=count>2;l.widthMultiplier=width;l.enabled=false;
        l.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;l.receiveShadows=false;
        return l;
    }
    void Paint(LineRenderer l,Color c)
    {
        props.SetColor(TintId,c);props.SetColor(Emission,c*1.7f);l.SetPropertyBlock(props);l.enabled=true;
    }
    static void Circle(LineRenderer l,Vector3 pos,Vector3 x,Vector3 y)
    {
        int n=l.positionCount;
        for(int i=0;i<n;i++){
            float a=2*Mathf.PI*i/n;
            l.SetPosition(i,pos+x*Mathf.Cos(a)+y*Mathf.Sin(a));
        }
    }
    public void Pulse(Vector3 pos,Color color,float size)
    {
        var r=sparks[spark++%sparks.Length];r.life=.28f;r.pos=pos;r.size=size;
        r.label=null;Paint(r.line,color);
    }
    void ShowDamage(Vector3 pos,float dmg){sparks[(spark-1)%sparks.Length].label=Mathf.CeilToInt(dmg).ToString();}
    public void Fire(Combatant a,Vector3 dir)
    {
        foreach(var p in shots)if(p.life<=0){
            p.life=1.75f;p.owner=a;p.pos=a.Pos;p.dir=dir;
            Paint(p.trail,a.Tint);Sound(1.85f);return;
        }
    }
    public bool Clashing(Combatant a)=>rival!=null&&(a==rival||a==Hero);
    public void Beam(Combatant a)
    {
        if(Clashing(a))return;
        foreach(var v in team){
            if(v==null||!v.Alive||v.Player==a.Player||Wall(a.Pos,v.Pos))continue;
            var d=v.Pos-a.Pos;float t=Vector3.Dot(d,a.Aim);
            if(t<0||t>160||(d-t*a.Aim).sqrMagnitude>2.56f)continue;
            if(v.Beaming&&v.target==a&&a.target==v&&rival==null){
                rival=a.Player?v:a;pressure=.5f;duelTime=0;Notice("Choque de feixes! Aperte G repetidamente");return;
            }
            v.Receive(a,Strike.special,a.Aim);
        }
    }
    void SimulateShots(float dt)
    {
        if(rival!=null){
            if(!rival.Alive||!Hero.Alive||!Hero.Beaming||!rival.Beaming)rival=null;
            else{
                duelTime+=dt;
                float a=Hero.stats.ki*(1+save.skills[1]*.1f)*(Hero.form>0?1.2f:1);
                float b=rival.stats.ki*(rival.form>0?1.2f:1);
                pressure+=(a-b)/(a+b)*.14f*dt;
                if(pressure>.94f||pressure<.06f||duelTime>7){
                    var winner=pressure>=.5f?Hero:rival;var loser=winner==Hero?rival:Hero;
                    winner.StopBeam();loser.StopBeam();rival=null;
                    loser.Receive(winner,Strike.special,(loser.Pos-winner.Pos).normalized,7);
                }
            }
        }
        foreach(var p in shots){
            if(p.life<=0)continue;
            p.life-=dt;Vector3 next=p.pos+p.dir*95*dt;
            if(Wall(p.pos,next))p.life=0;
            else foreach(var v in team){
                if(v==null||!v.Alive||p.owner.Player==v.Player)continue;
                float t=Mathf.Clamp(Vector3.Dot(v.Pos-p.pos,p.dir),0,95*dt);
                if((v.Pos-p.pos-p.dir*t).sqrMagnitude>.94f)continue;
                v.Receive(p.owner,Strike.blast,p.dir);p.life=0;break;
            }
            p.pos=next;p.trail.enabled=p.life>0;
            p.trail.SetPosition(0,next-p.dir*1.4f);p.trail.SetPosition(1,next);
        }
    }
    void UpdateFx(float dt)
    {
        for(int i=0;i<4;i++){
            var a=team[i];var aura=auras[i];
            if(a==null||!a.Alive){aura.Hide();HideKamehameha(i);continue;}
            if(a.Beaming){
                Vector3 end=a.Pos+a.Aim*160;
                if(Clashing(a))end=Vector3.Lerp(Hero.Pos,rival.Pos,pressure);
                else if(ground&&ground.Raycast(new Ray(a.Pos,a.Aim),out var h,160))end=h.point;
                ShowBeam(i,a,a.Pos+a.Aim*.55f,end,dt);
            }
            else HideBeam(i);
            ShowCharge(i,a,dt);
            if(a.isKael) aura.UpdateKael(a.Pos,a.Aura,a.charging?1:a.form>0?.55f:1.35f,dt);
            else if(a.Aura)aura.Show(a.Pos,a.Tint,a.charging?1:a.form>0?.55f:1.35f);
            else aura.Hide();
        }
        foreach(var r in sparks)if(r.life>0){
            r.life-=dt;r.line.enabled=r.life>0;
            float radius=r.size*(1-r.life/.28f);
            Circle(r.line,r.pos,cam.right*radius,cam.up*radius);
        }
    }
    void ResetFx()
    {
        rival=null;
        foreach(var p in shots){p.life=0;p.trail.enabled=false;p.owner=null;}
        foreach(var r in sparks){r.life=0;r.line.enabled=false;}
        ResetKamehameha();
        foreach(var l in auras)l.Hide(true);
    }
}
