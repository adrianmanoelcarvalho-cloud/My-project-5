using UnityEngine;

// GLB bones are diagonal in the bind pose. Align each upper limb to the
// vertical frame used by the web clips before applying its rotations.
public sealed class FightPose
{
    static readonly string[] Names={"Hips","Chest","Head","LeftArm","LeftForeArm","RightArm","RightForeArm","LeftUpLeg","LeftLeg","RightUpLeg","RightLeg"};
    readonly Transform[] bones=new Transform[11];
    readonly Quaternion[] bind=new Quaternion[11],offset=new Quaternion[11];
    readonly float[] v=new float[19];
    readonly Transform model;
    readonly Vector3 origin;
    public FightPose(Transform root)
    {
        model=root;origin=root.localPosition;
        foreach(var anim in root.GetComponentsInChildren<Animator>(true))anim.enabled=false;
        foreach(var anim in root.GetComponentsInChildren<Animation>(true))anim.enabled=false;
        foreach(var bone in root.GetComponentsInChildren<Transform>(true)){
            int i=System.Array.IndexOf(Names,bone.name);
            if(i<0)continue;
            bones[i]=bone;bind[i]=bone.localRotation;offset[i]=Quaternion.identity;
        }
        for(int i=3;i<11;i+=2){
            if(!bones[i]||!bones[i+1])continue;
            offset[i]=Quaternion.FromToRotation(bones[i+1].localPosition.normalized,Vector3.down);
        }
    }
    void Rotate(int i,float x,float y=0,float z=0)
    {
        if(!bones[i])return;
        var r=Quaternion.Euler(new Vector3(x,y,z)*Mathf.Rad2Deg);
        if(i>=4&&i%2==0)r=Quaternion.Inverse(offset[i-1])*r*offset[i-1];
        bones[i].localRotation=bind[i]*r*offset[i];
    }
    public void Apply(string id,float seconds,float dt)
    {
        var c=MotionData.Clips[id];
        float u=seconds/c.duration;u=c.loop?u-Mathf.Floor(u):Mathf.Clamp01(u);
        int j=0;
        while(j<c.keys.Length-2&&c.keys[j+1][0]<=u)j++;
        var a=c.keys[j];var b=c.keys[Mathf.Min(j+1,c.keys.Length-1)];
        float t=Mathf.InverseLerp(a[0],b[0],u),mix=1-Mathf.Exp(-32*dt);
        for(int i=0;i<v.Length;i++)v[i]=Mathf.Lerp(v[i],Mathf.Lerp(a[i+1],b[i+1],t),mix);
        Rotate(0,v[0],0,v[1]);Rotate(1,v[3],v[2]);Rotate(2,v[4],v[5]);
        Rotate(3,v[6],0,v[7]);Rotate(4,v[8]);Rotate(5,v[9],0,v[10]);Rotate(6,v[11]);
        Rotate(7,v[12],0,v[13]);Rotate(8,v[14]);Rotate(9,v[15],0,v[16]);Rotate(10,v[17]);
        model.localPosition=origin+Vector3.up*v[18];
    }
    public void Reset()
    {
        model.localPosition=origin;
        for(int i=0;i<bones.Length;i++)if(bones[i])bones[i].localRotation=bind[i];
    }
}
