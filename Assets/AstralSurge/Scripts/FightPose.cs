using System.Collections.Generic;
using UnityEngine;

// As poses são calculadas no espaço do modelo, então não dependem da orientação
// dos ossos de cada arquivo (GLB antigo ou FBX com dedos).
public sealed partial class FightPose
{
    readonly Transform model;
    readonly Vector3 origin;
    readonly float[] v=new float[19];
    readonly Dictionary<Transform,Quaternion> local=new(),bind=new(),align=new();
    readonly Transform hips,head;
    readonly List<Transform> spine=new();
    readonly Transform[] arm=new Transform[2],fore=new Transform[2],thigh=new Transform[2],shin=new Transform[2],foot=new Transform[2];
    readonly List<(Transform bone,Vector3 axis,float angle)> fingers=new();
    readonly List<(Transform bone,Vector3 side,Vector3 lift)> tail=new();
    float grip,clock;

    public FightPose(Transform root)
    {
        model=root;origin=root.localPosition;
        foreach(var a in root.GetComponentsInChildren<Animator>(true))a.enabled=false;
        foreach(var a in root.GetComponentsInChildren<Animation>(true))a.enabled=false;
        var map=new Dictionary<string,Transform>();
        foreach(var t in root.GetComponentsInChildren<Transform>(true)){
            // alguns importadores usam prefixo, como "mixamorig:Hips"
            map[t.name.Substring(t.name.LastIndexOf(':')+1)]=t;
            local[t]=t.localRotation;bind[t]=Quaternion.Inverse(model.rotation)*t.rotation;
        }
        Transform Get(string n)=>map.TryGetValue(n,out var t)?t:null;
        hips=Get("Hips");head=Get("Head");
        string[] sides={"Left","Right"};
        for(int s=0;s<2;s++){
            string p=sides[s];
            arm[s]=Get(p+"Arm");fore[s]=Get(p+"ForeArm");
            thigh[s]=Get(p+"UpLeg");shin[s]=Get(p+"Leg");foot[s]=Get(p+"Foot");
            Calibrate(arm[s],fore[s],Get(p+"Hand"));
            Calibrate(thigh[s],shin[s],foot[s]);
            Hand(p,Get);
        }
        // coluna: do quadril até o osso que sustenta os ombros
        if(arm[0]&&hips){
            var chest=arm[0].parent;
            if(chest&&chest.name.Contains("Shoulder"))chest=chest.parent;
            for(var t=chest;t&&t!=hips&&t!=model;t=t.parent)spine.Insert(0,t);
        }
        InitMotion(root,Get);
        for(int i=0;Get("Tail"+i);i++){
            var bone=Get("Tail"+i);
            var rest=Quaternion.Inverse(bind[bone]);
            tail.Add((bone,rest*Vector3.up,rest*Vector3.right));
        }
        InitContact();
    }
    Vector3 At(Transform t)=>model.InverseTransformPoint(t.position);
    void Calibrate(Transform upper,Transform lower,Transform end)
    {
        if(!upper||!lower)return;
        var a=Quaternion.FromToRotation((At(lower)-At(upper)).normalized,Vector3.down);
        align[upper]=a;
        align[lower]=end?Quaternion.FromToRotation(a*(At(end)-At(lower)).normalized,Vector3.down)*a:a;
    }
    void Hand(string side,System.Func<string,Transform> get)
    {
        var hand=get(side+"Hand");var index=get(side+"HandIndex1");
        var pinky=get(side+"HandPinky1");var thumb=get(side+"HandThumb3");
        if(!hand||!index||!pinky||!thumb)return;
        var palm=Vector3.Cross(At(index)-At(hand),At(pinky)-At(hand)).normalized;
        if(Vector3.Dot(palm,At(thumb)-At(hand))<0)palm=-palm;
        foreach(var name in new[]{"Thumb","Index","Middle","Ring","Pinky"}){
            var dir=Vector3.zero;
            for(int j=1;j<=3;j++){
                var bone=get(side+"Hand"+name+j);
                if(!bone)continue;
                var next=get(side+"Hand"+name+(j+1));
                if(next)dir=(At(next)-At(bone)).normalized;
                else if(j>1)dir=(At(bone)-At(bone.parent)).normalized;
                if(dir!=Vector3.zero)fingers.Add((bone,Vector3.Cross(dir,palm).normalized,name=="Thumb"?30:75));
            }
        }
    }
    // os ângulos vêm da versão web (eixo X espelhado), por isso Y e Z são invertidos
    static Quaternion R(float x,float y=0,float z=0)=>Quaternion.Euler(new Vector3(x,-y,-z)*Mathf.Rad2Deg);
    void Set(Transform bone,Quaternion frame)
    {
        if(!bone)return;
        var c=align.TryGetValue(bone,out var a)?a:Quaternion.identity;
        bone.rotation=model.rotation*frame*c*bind[bone];
    }
    public void Apply(string id,float seconds,float dt)
    {
        var clip=MotionData.Clips[id];
        float u=seconds/clip.duration;u=clip.loop?u-Mathf.Floor(u):Mathf.Clamp01(u);
        int j=0;
        while(j<clip.keys.Length-2&&clip.keys[j+1][0]<=u)j++;
        var a=clip.keys[j];var b=clip.keys[Mathf.Min(j+1,clip.keys.Length-1)];
        float t=Mathf.InverseLerp(a[0],b[0],u),mix=1-Mathf.Exp(-45*dt);
        for(int i=0;i<v.Length;i++)v[i]=Mathf.Lerp(v[i],Mathf.Lerp(a[i+1],b[i+1],t),mix);

        if(!SampleKael(id,u,seconds,mix)) {
            var body=R(v[0],0,v[1]);
            var twist=R(v[3],v[2]);
            var chest=body*twist;
            Set(hips,body);
            for(int i=0;i<spine.Count;i++)Set(spine[i],body*Quaternion.Slerp(Quaternion.identity,twist,(i+1f)/spine.Count));
            Set(head,chest*R(v[4],v[5]));
            for(int s=0;s<2;s++){
                int ai=s==0?6:9,li=s==0?12:15;
                var upper=chest*R(v[ai],0,v[ai+1]);
                Set(arm[s],upper);Set(fore[s],upper*R(v[ai+2]));
                var leg=body*R(v[li],0,v[li+1]);
                var low=leg*R(v[li+2]);
                Set(thigh[s],leg);Set(shin[s],low);
                bool air=id=="fly"||id=="hover"||id=="air"||id=="dash"||id.StartsWith("air");
                Set(foot[s],air?low:Quaternion.Slerp(low,Quaternion.identity,.8f));
            }
            model.localPosition=origin+Vector3.up*v[18];
        }
        bool open=id=="blast"||id=="special"||id=="teleport";
        grip=Mathf.Lerp(grip,open?.1f:1,mix);
        foreach(var f in fingers)
            f.bone.localRotation=local[f.bone]*Quaternion.Inverse(bind[f.bone])*Quaternion.AngleAxis(f.angle*grip,f.axis)*bind[f.bone];
        UpdateTail(id,dt);
    }
    void UpdateTail(string id,float dt)
    {
        clock+=dt;
        if(tail.Count==0)return;
        float amp,freq;
        switch(id){
            case "idle": amp=3.5f;freq=2.1f;break;
            case "walk": amp=5;freq=4.4f;break;
            case "run": amp=7;freq=6.8f;break;
            case "fly": amp=6;freq=3.2f;break;
            case "hover": amp=4;freq=2.6f;break;
            case "air": case "land": amp=8;freq=5;break;
            case "block": case "charge": amp=2;freq=1.7f;break;
            case "dead": amp=1;freq=1.5f;break;
            case "hurt": amp=2;freq=4f;break;
            case "transform": amp=7;freq=5.2f;break;
            default: amp=4.5f;freq=5.4f;break;
        }
        for(int i=0;i<tail.Count;i++){
            float fall=1f-.06f*i;
            var t=tail[i];
            float sway=amp*fall*Mathf.Sin(clock*freq-i*.62f);
            float nod=amp*fall*.35f*Mathf.Sin(clock*freq*.5f-i*.4f+.8f);
            t.bone.localRotation=local[t.bone]*Quaternion.AngleAxis(sway,t.side)*Quaternion.AngleAxis(nod,t.lift);
        }
    }
    public void Reset()
    {
        primed=started=onFloor=lockedFoot[0]=lockedFoot[1]=false;
        grip=blendLeft=stepPhase=clock=0;
        System.Array.Clear(v,0,v.Length);
        priorFacing=model.forward;
        model.localPosition=origin;
        foreach(var pair in local)if(pair.Key&&pair.Key!=model)pair.Key.localRotation=pair.Value;
    }
}
