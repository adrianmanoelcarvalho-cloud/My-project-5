using UnityEngine;

public sealed partial class FightPose
{
    readonly Vector3[] anchors=new Vector3[2];
    readonly bool[] lockedFoot=new bool[2];
    readonly float[] sole=new float[2];
    readonly float[] stride=new float[2];
    readonly RaycastHit[] support=new RaycastHit[2];
    readonly bool[] supported=new bool[2];
    Transform[] joints;
    Quaternion[] previousPose;
    Vector3 priorOffset,priorFacing=Vector3.forward;
    float blendLeft,groundOffset,stepPhase;
    bool onFloor,started;
    string previousClip;
    // Metros que o corpo percorre num ciclo inteiro (dois passos) dos clipes de
    // locomoção. Medidos em Tools/anim/measure_stride.py sobre KaelMoves.bytes.
    const float CycleWalk=1.2f,CycleRun=2.1f;

    void InitContact()
    {
        joints=new Transform[local.Count];
        local.Keys.CopyTo(joints,0);
        previousPose=new Quaternion[joints.Length];
        for(int i=0;i<2;i++)
            if(foot[i])sole[i]=Mathf.Clamp(foot[i].position.y-model.position.y,.065f,.105f);
        for(int i=0;i<2;i++)
            stride[i]=thigh[i]&&shin[i]&&foot[i]?
                .75f*(Vector3.Distance(thigh[i].position,shin[i].position)+Vector3.Distance(shin[i].position,foot[i].position)):.55f;
        priorFacing=model.forward;
    }

    public void ApplyContact(string id,float seconds,float dt,CharacterController body,Collider arena,bool landable,float speed)
    {
        if(id=="walk"||id=="run"){
            // Um ciclo por zancada real, guiado pela distancia realmente percorrida.
            float cycle=id=="walk"?CycleWalk:CycleRun;
            float direction=speed<0?-1:1;
            stepPhase=Mathf.Repeat(stepPhase+direction*dt*Mathf.Clamp(Mathf.Abs(speed)/cycle,.2f,3.4f),1);
            seconds=stepPhase*MotionData.Clips[id].duration;
        }
        bool grounded=landable&&body.enabled&&body.isGrounded&&arena&&foot[0]&&foot[1]
            &&thigh[0]&&thigh[1]&&shin[0]&&shin[1]&&id!="teleport"&&id!="fly"&&id!="air"&&id!="air1"&&id!="air2"&&id!="air3";
        if(started&&previousClip!=id){
            bool bank=banked&&TryMotion(id,out _);
            if(bank!=primed){
                blendLeft=.075f;
                priorOffset=model.localPosition-origin;
                for(int j=0;j<joints.Length;j++)previousPose[j]=joints[j].localRotation;
            }
            lockedFoot[0]=lockedFoot[1]=false;
        }
        previousClip=id;started=true;
        Apply(id,seconds,dt);
        if(blendLeft>0){
            blendLeft=Mathf.Max(0,blendLeft-dt);
            float alpha=Mathf.SmoothStep(0,1,blendLeft/.075f);
            for(int j=0;j<joints.Length;j++)
                if(joints[j]!=model)joints[j].localRotation=Quaternion.Slerp(joints[j].localRotation,previousPose[j],alpha);
            model.localPosition=Vector3.Lerp(model.localPosition,origin+priorOffset,alpha);
        }
        // Virou de uma vez? Solta os pes antes de torcer a perna atras do corpo.
        var facing=model.forward;
        if(started&&Vector3.Dot(facing,priorFacing)<.94f)lockedFoot[0]=lockedFoot[1]=false;
        priorFacing=facing;
        if(grounded)PlaceFeet(body,arena,dt,speed,id);
        else{onFloor=false;lockedFoot[0]=lockedFoot[1]=false;}
        if(arena&&body.enabled&&id!="teleport"){
            for(int i=0;i<2;i++){
                AvoidWall(arena,arm[i],fore[i],wrists[i]);
                if(!grounded||!lockedFoot[i])AvoidWall(arena,thigh[i],shin[i],foot[i]);
            }
        }
    }

    void PlaceFeet(CharacterController body,Collider arena,float dt,float speed,string id)
    {
        float floor=body.transform.position.y+body.center.y-body.height*.5f;
        float high=float.NegativeInfinity;
        for(int i=0;i<2;i++){
            var p=foot[i].position;p.y=floor+.48f;
            supported[i]=arena.Raycast(new Ray(p,Vector3.down),out support[i],.88f)
                &&support[i].normal.y>=.65f;
            if(supported[i])high=Mathf.Max(high,support[i].point.y+sole[i]-foot[i].position.y);
        }
        if(float.IsNegativeInfinity(high)){onFloor=false;lockedFoot[0]=lockedFoot[1]=false;return;}
        // Recompute from the uncorrected pose each frame, never accumulating root motion.
        float offset=model.position.y-body.transform.position.y;
        float goal=offset+Mathf.Clamp(high,-.32f,.32f);
        groundOffset=onFloor?Mathf.Lerp(groundOffset,goal,1-Mathf.Exp(-32*dt)):goal;
        groundOffset=Mathf.Clamp(groundOffset,goal-.055f,goal+.05f);
        model.position+=Vector3.up*(groundOffset-offset);
        onFloor=true;
        for(int i=0;i<2;i++){
            if(!supported[i]){lockedFoot[i]=false;continue;}
            var ankle=foot[i];
            var target=ankle.position;
            target.y=support[i].point.y+sole[i];
            float gap=ankle.position.y-target.y;
            float weight=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.05f,.15f,gap));
            if(weight<=0){lockedFoot[i]=false;continue;}
            bool plant;
            if(id=="walk"||id=="run"){
                // Chumba o pe no toque e so libera quando a pose levanta o tornozelo.
                bool down=gap<(lockedFoot[i]?.11f:.05f);
                if(down){
                    var drift=Vector2.Distance(new Vector2(anchors[i].x,anchors[i].z),
                        new Vector2(ankle.position.x,ankle.position.z));
                    if(!lockedFoot[i]||drift>stride[i])anchors[i]=ankle.position;
                    target.x=anchors[i].x;target.z=anchors[i].z;
                }
                plant=down;
            }else{
                plant=Mathf.Abs(speed)<.5f&&(id=="idle"||id=="block"||id=="charge"||id=="special");
                if(plant){
                    if(!lockedFoot[i]||(anchors[i]-target).sqrMagnitude>.0121f)anchors[i]=target;
                    target.x=anchors[i].x;target.z=anchors[i].z;
                }
            }
            lockedFoot[i]=plant;
            var old=ankle.rotation;
            SolveLimb(thigh[i],shin[i],ankle,Vector3.Lerp(ankle.position,target,weight),model.forward);
            var aligned=Quaternion.FromToRotation(Vector3.up,support[i].normal)*model.rotation*bind[ankle];
            ankle.rotation=Quaternion.Slerp(old,aligned,weight*.9f);
        }
    }

    static void AvoidWall(Collider arena,Transform start,Transform middle,Transform end)
    {
        if(!start||!middle||!end)return;
        var ray=end.position-start.position;
        if(ray.sqrMagnitude<.001f)return;
        if(!arena.Raycast(new Ray(start.position,ray),out var hit,ray.magnitude+.065f)||hit.normal.y>.6f)return;
        var desired=hit.point+hit.normal*.075f;
        if((desired-start.position).sqrMagnitude<.01f)return;
        SolveLimb(start,middle,end,desired,Vector3.down);
    }

    static void SolveLimb(Transform start,Transform middle,Transform end,Vector3 target,Vector3 pole)
    {
        var upper=middle.position-start.position;
        float a=upper.magnitude,b=Vector3.Distance(middle.position,end.position);
        var delta=target-start.position;
        if(a<.001f||b<.001f||delta.sqrMagnitude<.0001f)return;
        var axis=delta.normalized;
        float d=Mathf.Clamp(delta.magnitude,Mathf.Abs(a-b)+.0001f,a+b-.0001f);
        float x=(d*d+a*a-b*b)/(2*d);
        var bend=Vector3.ProjectOnPlane(upper,axis);
        if(bend.sqrMagnitude<.0004f)bend=Vector3.ProjectOnPlane(pole,axis);
        var wanted=axis*x+bend.normalized*Mathf.Sqrt(Mathf.Max(0,a*a-x*x));
        start.rotation=Quaternion.FromToRotation(upper,wanted)*start.rotation;
        middle.rotation=Quaternion.FromToRotation(end.position-middle.position,target-middle.position)*middle.rotation;
    }
}
