using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;

// Absolute model-space rotations; no translation is taken from the external rigs.
#if UNITY_6000_7_OR_NEWER
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
public sealed partial class FightPose
{
    const int JointCount=14;
    static readonly Lazy<Dictionary<string,Quaternion[]>> Bank=new(()=>LoadBank("KaelMoves"));
    static readonly Lazy<Dictionary<string,Quaternion[]>> ViBank=new(()=>LoadBank("LyraVi"));
    Dictionary<string,Quaternion[]> overrides;
    bool TryMotion(string id,out Quaternion[] clip)
    {
        if(overrides!=null&&overrides.TryGetValue(id,out clip))return true;
        return Bank.Value.TryGetValue(id,out clip);
    }
    static Dictionary<string,Quaternion[]> LoadBank(string resource)
    {
        var result=new Dictionary<string,Quaternion[]>();
        var asset=Resources.Load<TextAsset>(resource);
        if(!asset)return result;
        using var r=new BinaryReader(new MemoryStream(asset.bytes));
        if(r.ReadUInt32()!=0x314c4d4b)throw new InvalidDataException("KaelMoves format");
        int total=r.ReadInt32();
        if(total<1||total>128)throw new InvalidDataException("Clip count");
        for(int i=0;i<total;i++){
            string key=r.ReadString();int length=r.ReadInt32();
            if(length<2||length>10000)throw new InvalidDataException(key);
            var samples=new Quaternion[length*JointCount];
            for(int j=0;j<samples.Length;j++){
                const float unit=1f/32767;
                samples[j]=new Quaternion(r.ReadInt16()*unit,r.ReadInt16()*unit,r.ReadInt16()*unit,r.ReadInt16()*unit).normalized;
            }
            result.Add(key,samples);
        }
        if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Unexpected animation data");
        return result;
    }

    readonly Transform[] wrists=new Transform[2];
    public bool HasHands=>wrists[0]&&wrists[1];
    public Vector3 HandMid=>(wrists[0].position+wrists[1].position)*.5f;
    readonly Quaternion[] pose=new Quaternion[JointCount];
    bool banked,primed;
    float restFeet;
    Quaternion idleHeadOffset=Quaternion.identity;
    void InitMotion(Transform root,Func<string,Transform> get)
    {
        wrists[0]=get("LeftHand");wrists[1]=get("RightHand");
        banked=root.name.StartsWith("Screl",StringComparison.OrdinalIgnoreCase)||
            root.name.StartsWith("Kael",StringComparison.OrdinalIgnoreCase)||
            root.name.StartsWith("Lyra",StringComparison.OrdinalIgnoreCase)||
            (get("Spine02")&&get("RightHandIndex1"));
        banked=banked&&hips&&head&&foot[0]&&foot[1]&&spine.Count>0;
        for(int i=0;i<2;i++)banked=banked&&arm[i]&&fore[i]&&wrists[i]&&shin[i]&&thigh[i];
        if(banked)restFeet=FeetHeight();
        // Follow Lyra's model across player selection, training and enemy clones.
        if(banked&&root.name.StartsWith("Lyra",StringComparison.OrdinalIgnoreCase))
            overrides=ViBank.Value;
        // The new hero rigs have a high collar. Cancel the idle clip's downward
        // bias in head space before blending so the correction fades into attacks.
        if(banked && root.TryGetComponent<SkinnedMeshRenderer>(out var skin) && skin.sharedMesh){
            var meshName=skin.sharedMesh.name;
            if(meshName=="AzulBody"||meshName=="VinhoBody"||meshName=="Azul"||meshName=="Vinho")
                idleHeadOffset=Quaternion.AngleAxis(overrides!=null && overrides.ContainsKey("idle") ? -24f : -26.5f,Vector3.right);
        }
    }
    float FeetHeight()=>Mathf.Min(foot[0].position.y,foot[1].position.y)-model.position.y;

    // Align both palms to the energy axis during the release, compensating for
    // the different upper-arm lengths and shoulder widths of the two Kael rigs.
    void AimHands(float seconds)
    {
        float fire=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.52f,.70f,seconds));
        float w=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.04f,.30f,seconds))*
            (1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.85f,2.24f,seconds)));
        if(w<=0)return;
        Vector3 mid=(arm[0].position+arm[1].position)*.5f;
        for(int i=0;i<2;i++){
            Transform upper=arm[i],elbow=fore[i],hand=wrists[i];
            float a=Vector3.Distance(upper.position,elbow.position),b=Vector3.Distance(elbow.position,hand.position);
            if(Mathf.Min(a,b)<.001f)continue;
            var outward=model.right*(i==0?-1:1);
            var release=model.forward*.90f+outward*.095f-Vector3.up*.09f;
            var charge=model.right*.45f+model.forward*.16f+outward*.12f-Vector3.up*(i==0?.32f:.51f);
            var goal=mid+Vector3.Lerp(charge,release,fire)*(a+b);
            var axis=(goal-upper.position).normalized;
            float dist=Mathf.Clamp(Vector3.Distance(upper.position,goal),Mathf.Abs(a-b)+.0001f,(a+b)*.99f);
            float along=(dist*dist+a*a-b*b)/(2*dist);
            var bend=Vector3.ProjectOnPlane(outward-Vector3.up,axis).normalized;
            var wanted=axis*along+bend*Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
            var upperGoal=Quaternion.FromToRotation(elbow.position-upper.position,wanted)*upper.rotation;
            upper.rotation=Quaternion.Slerp(upper.rotation,upperGoal,w);
            var lowerGoal=Quaternion.FromToRotation(hand.position-elbow.position,goal-elbow.position)*elbow.rotation;
            elbow.rotation=Quaternion.Slerp(elbow.rotation,lowerGoal,w);
        }
    }
    bool SampleKael(string id,float u,float seconds,float mix)
    {
        if(!banked||!TryMotion(id,out var a)){primed=false;return false;}
        int last=a.Length/JointCount-1;
        float f=Mathf.Clamp01(u)*last;
        int lo=Mathf.Min(last-1,(int)f);
        for(int i=0;i<JointCount;i++){
            int k=lo*JointCount+i;
            Quaternion q=Quaternion.Slerp(a[k],a[k+JointCount],f-lo);
            if(i==3&&id=="idle")q=q*idleHeadOffset;
            pose[i]=primed?Quaternion.Slerp(pose[i],q,mix):q;
        }
        primed=true;
        Set(hips,pose[0]);
        for(int j=0;j<spine.Count;j++){
            float x=2f*(j+1)/spine.Count;
            Set(spine[j],x<=1?Quaternion.Slerp(pose[0],pose[1],x):Quaternion.Slerp(pose[1],pose[2],x-1));
        }
        Set(head,pose[3]);
        bool aerial=id=="air1"||id=="air2"||id=="air3"||id=="fly"||id=="dash";
        for(int s=0;s<2;s++){
            int k=4+2*s,l=8+3*s;
            var side=Quaternion.AngleAxis(s==0?-90:90,Vector3.forward);
            Set(arm[s],pose[k]*side);Set(fore[s],pose[k+1]*side);
            Set(thigh[s],pose[l]);Set(shin[s],pose[l+1]);
            Set(foot[s],pose[l+2]);
        }
        if(id=="special")AimHands(seconds);
        var lift=aerial?v[18]:Mathf.Clamp(restFeet-FeetHeight(),-.47f,.18f);
        model.localPosition=origin+(model.parent?model.parent.InverseTransformVector(Vector3.up*lift):Vector3.up*lift);
        return true;
    }
}
