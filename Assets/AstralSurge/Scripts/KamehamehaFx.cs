using UnityEngine;
using UnityEngine.Rendering;

// Malhas e texturas do Kamehameha (Resources/Kamehameha) com shader aditivo.
public sealed class KameFx
{
    sealed class Slot
    {
        public Transform beam,orbStart,orbEnd,charge,spin;
        public Renderer core,coil,bolt,glow,orbA,orbB,chargeCore,chargeRays;
        public float beamWidth=1f;
        public bool hasBeam,beamOn,chargeOn;
        public float beamTime,chargeTime;
    }
    readonly Slot[] slots=new Slot[4];
    readonly Transform root;
    Material coreMat,coilMat,boltMat,glowMat,orbMat,chargeMat,raysMat;
    readonly MaterialPropertyBlock props=new MaterialPropertyBlock();
    static readonly int ColorId=Shader.PropertyToID("_Color");
    static readonly int PowerId=Shader.PropertyToID("_Power");
    static readonly int ScrollId=Shader.PropertyToID("_Scroll");

    public bool Ready{get;private set;}

    public KameFx(Transform parent)
    {
        root=parent;
        var shader=Resources.Load<Shader>("AstralFlux");
        if(!shader)return;
        coreMat=FluxMat(shader,"KamehamehaLines");
        coilMat=FluxMat(shader,"KamehamehaFlame");
        boltMat=FluxMat(shader,"KamehamehaBolt");
        glowMat=FluxMat(shader,"KamehamehaGlow");
        orbMat=FluxMat(shader,"KamehamehaLines");
        chargeMat=FluxMat(shader,"KamehamehaLines");
        raysMat=FluxMat(shader,"KamehamehaLines");
        var beam=Resources.Load<GameObject>("Kamehameha/KamehamehaBeam");
        var orb=Resources.Load<GameObject>("Kamehameha/KamehamehaOrb");
        var charge=Resources.Load<GameObject>("Kamehameha/KamehamehaCharge");
        for(int i=0;i<slots.Length;i++){
            var k=new Slot();
            k.beam=new GameObject("KamehamehaBeam").transform;
            k.beam.SetParent(root,false);
            if(beam)BuildBeam(k,beam);
            k.beam.gameObject.SetActive(false);
            k.orbStart=new GameObject("KamehamehaOrbStart").transform;
            k.orbStart.SetParent(root,false);
            if(orb)k.orbA=BuildOrb(k.orbStart,orb);
            k.orbStart.gameObject.SetActive(false);
            k.orbEnd=new GameObject("KamehamehaOrbEnd").transform;
            k.orbEnd.SetParent(root,false);
            if(orb)k.orbB=BuildOrb(k.orbEnd,orb);
            k.orbEnd.gameObject.SetActive(false);
            k.charge=new GameObject("KamehamehaCharge").transform;
            k.charge.SetParent(root,false);
            if(charge)BuildCharge(k,charge);
            k.charge.gameObject.SetActive(false);
            slots[i]=k;
        }
        Ready=true;
    }

    Material FluxMat(Shader shader,string texture)
    {
        var m=new Material(shader);
        var tex=Resources.Load<Texture2D>("Kamehameha/"+texture);
        if(tex)m.SetTexture("_MainTex",tex);
        m.SetColor(ColorId,Color.white);
        return m;
    }

    static MeshFilter FindMesh(GameObject prefab,string name)
    {
        foreach(var f in prefab.GetComponentsInChildren<MeshFilter>(true))if(f.name==name)return f;
        return null;
    }

    static Matrix4x4 Relative(Transform root,Transform t)
    {
        var m=Matrix4x4.identity;
        while(t!=null&&t!=root){
            m=Matrix4x4.TRS(t.localPosition,t.localRotation,t.localScale)*m;
            t=t.parent;
        }
        return m;
    }

    static void RootBounds(Transform root,Transform child,Mesh mesh,ref Vector3 lo,ref Vector3 hi)
    {
        Matrix4x4 m=Relative(root,child);
        var b=mesh.bounds;
        for(int i=0;i<8;i++){
            var c=b.center+Vector3.Scale(b.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1));
            var p=m.MultiplyPoint3x4(c);
            lo=Vector3.Min(lo,p);hi=Vector3.Max(hi,p);
        }
    }

    // O FBX (kamehameha_meshes.py) ja chega com o eixo do feixe em +Z, z=0 na mao e
    // z=1 no impacto; so centralizamos x/y e giramos o eixo longo para +Z se preciso.
    static Matrix4x4 BeamSpace(Vector3 lo,Vector3 hi)
    {
        int k=0;
        for(int j=1;j<3;j++)if(hi[j]-lo[j]>hi[k]-lo[k])k=j;
        var dir=Vector3.zero;dir[k]=1;
        var m=Matrix4x4.TRS(Vector3.zero,Quaternion.FromToRotation(dir,Vector3.forward),Vector3.one);
        Vector3 a=m.MultiplyPoint3x4(lo),b=m.MultiplyPoint3x4(hi);
        m.m03=-(a.x+b.x)*.5f;m.m13=-(a.y+b.y)*.5f;
        return m;
    }

    static Matrix4x4 CenterSpace(Vector3 lo,Vector3 hi)
    {
        Vector3 size=hi-lo;
        float span=Mathf.Max(size.x,Mathf.Max(size.y,size.z),1e-4f);
        return Matrix4x4.TRS(-(lo+hi)*.5f/span,Quaternion.identity,Vector3.one/span);
    }

    static GameObject Piece(Transform parent,Transform prefabRoot,MeshFilter filter,Matrix4x4 norm,Material material)
    {
        var go=new GameObject(filter.name);
        go.transform.SetParent(parent,false);
        Matrix4x4 m=norm*Relative(prefabRoot,filter.transform);
        go.transform.localPosition=new Vector3(m.m03,m.m13,m.m23);
        go.transform.localRotation=m.rotation;
        go.transform.localScale=m.lossyScale;
        go.AddComponent<MeshFilter>().sharedMesh=filter.sharedMesh;
        var r=go.AddComponent<MeshRenderer>();
        r.sharedMaterial=material;
        r.shadowCastingMode=ShadowCastingMode.Off;
        r.receiveShadows=false;
        r.lightProbeUsage=LightProbeUsage.Off;
        r.reflectionProbeUsage=ReflectionProbeUsage.Off;
        return go;
    }

    static bool Valid(MeshFilter f)=>f&&f.sharedMesh;

    void BuildBeam(Slot k,GameObject prefab)
    {
        var core=FindMesh(prefab,"Core");var coil=FindMesh(prefab,"Coil");
        var bolt=FindMesh(prefab,"Bolt");var glow=FindMesh(prefab,"Glow");
        bool any=false;
        var lo=new Vector3(float.MaxValue,float.MaxValue,float.MaxValue);
        var hi=-lo;
        foreach(var f in new MeshFilter[4]{core,coil,bolt,glow})if(Valid(f)){
            RootBounds(prefab.transform,f.transform,f.sharedMesh,ref lo,ref hi);any=true;
        }
        if(!any)return;
        var glo=lo;var ghi=hi;
        if(Valid(glow)){
            glo=Vector3.one*float.MaxValue;ghi=-glo;
            RootBounds(prefab.transform,glow.transform,glow.sharedMesh,ref glo,ref ghi);
        }
        Matrix4x4 norm=BeamSpace(lo,hi);
        Vector3 ga=norm.MultiplyPoint3x4(glo),gb=norm.MultiplyPoint3x4(ghi);
        k.beamWidth=Mathf.Max(Mathf.Max(Mathf.Abs(ga.x-gb.x),Mathf.Abs(ga.y-gb.y)),.05f);
        if(Valid(core))k.core=Piece(k.beam,prefab.transform,core,norm,coreMat).GetComponent<Renderer>();
        if(Valid(coil))k.coil=Piece(k.beam,prefab.transform,coil,norm,coilMat).GetComponent<Renderer>();
        if(Valid(bolt)){
            // O raio (Tube 6) sobra atras do orbe inicial; comprime o z dele para 0..1.
            var blo=Vector3.one*float.MaxValue;var bhi=-blo;
            RootBounds(prefab.transform,bolt.transform,bolt.sharedMesh,ref blo,ref bhi);
            Vector3 ba=norm.MultiplyPoint3x4(blo),bb=norm.MultiplyPoint3x4(bhi);
            float dz=Mathf.Max(Mathf.Abs(bb.z-ba.z),1e-4f);
            var fit=Matrix4x4.TRS(new Vector3(0,0,-Mathf.Min(ba.z,bb.z)/dz),Quaternion.identity,new Vector3(1,1,1/dz));
            k.bolt=Piece(k.beam,prefab.transform,bolt,fit*norm,boltMat).GetComponent<Renderer>();
        }
        if(Valid(glow))k.glow=Piece(k.beam,prefab.transform,glow,norm,glowMat).GetComponent<Renderer>();
        k.hasBeam=k.core||k.coil||k.bolt||k.glow;
    }

    Renderer BuildOrb(Transform host,GameObject prefab)
    {
        var f=prefab.GetComponentInChildren<MeshFilter>(true);
        if(!Valid(f))return null;
        var lo=new Vector3(float.MaxValue,float.MaxValue,float.MaxValue);
        var hi=-lo;
        RootBounds(prefab.transform,f.transform,f.sharedMesh,ref lo,ref hi);
        return Piece(host,prefab.transform,f,CenterSpace(lo,hi),orbMat).GetComponent<Renderer>();
    }

    void BuildCharge(Slot k,GameObject prefab)
    {
        var core=FindMesh(prefab,"Core");var rays=FindMesh(prefab,"Rays");
        if(!Valid(core))return;
        var lo=new Vector3(float.MaxValue,float.MaxValue,float.MaxValue);
        var hi=-lo;
        RootBounds(prefab.transform,core.transform,core.sharedMesh,ref lo,ref hi);
        if(Valid(rays))RootBounds(prefab.transform,rays.transform,rays.sharedMesh,ref lo,ref hi);
        Matrix4x4 norm=CenterSpace(lo,hi);
        k.chargeCore=Piece(k.charge,prefab.transform,core,norm,chargeMat).GetComponent<Renderer>();
        // A esfera vem do GLB como um ponto no centro dos raios; cresce para virar orbe nas maos.
        k.chargeCore.transform.localScale*=.6f;
        if(Valid(rays)){
            k.spin=new GameObject("Spin").transform;
            k.spin.SetParent(k.charge,false);
            k.chargeRays=Piece(k.spin,prefab.transform,rays,norm,raysMat).GetComponent<Renderer>();
        }
    }

    static Quaternion Facing(Vector3 dir)
    {
        return Mathf.Abs(dir.y)>.985f?Quaternion.LookRotation(dir,Vector3.forward):Quaternion.LookRotation(dir,Vector3.up);
    }

    void Flux(Renderer r,Color color,float power,Vector2 scroll)
    {
        if(!r)return;
        props.Clear();
        props.SetColor(ColorId,color);
        props.SetFloat(PowerId,Mathf.Max(power,0));
        props.SetVector(ScrollId,new Vector4(scroll.x,scroll.y,0,0));
        r.SetPropertyBlock(props);
    }

    public void ShowBeam(int i,Color tint,Vector3 start,Vector3 end,float t,float active,float dt)
    {
        var k=slots[i];
        if(!Ready||!k.hasBeam){HideBeam(i);return;}
        Vector3 d=end-start;
        float len=d.magnitude;
        if(len<.08f){HideBeam(i);return;}
        Vector3 aim=d/len;
        if(!k.beamOn){
            k.beamOn=true;k.beamTime=0;
            k.beam.gameObject.SetActive(true);
            k.orbStart.gameObject.SetActive(true);
            k.orbEnd.gameObject.SetActive(true);
        }
        k.beamTime+=dt;
        float grow=Mathf.SmoothStep(0,1,Mathf.Clamp01(t/.08f));
        float fade=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(active-.16f,active,t));
        float shown=Mathf.Max(len*grow,.01f);
        float width=Mathf.Clamp(.55f+len*.07f,.7f,1.8f)*grow*fade;
        float s=width/k.beamWidth*(1+.07f*Mathf.Sin(k.beamTime*31f));
        Quaternion rot=Facing(aim);
        k.beam.SetPositionAndRotation(start,rot);
        k.beam.localScale=new Vector3(s,s,shown);
        float orbA=width*1.15f*(1+.05f*Mathf.Sin(k.beamTime*38f));
        k.orbStart.SetPositionAndRotation(start,rot*Quaternion.AngleAxis(k.beamTime*120f,Vector3.forward));
        k.orbStart.localScale=Vector3.one*orbA;
        float orbB=width*1.05f*(1+.06f*Mathf.Sin(k.beamTime*44f+1f));
        k.orbEnd.SetPositionAndRotation(start+aim*shown,rot*Quaternion.AngleAxis(-k.beamTime*90f,Vector3.forward));
        k.orbEnd.localScale=Vector3.one*orbB;
        Color hot=Color.Lerp(tint,Color.white,.25f);
        Flux(k.core,hot,1.5f*fade,new Vector2(0,2.4f));
        Flux(k.coil,tint,1.1f*fade,new Vector2(0,1.5f));
        Flux(k.bolt,Color.Lerp(tint,Color.white,.5f),(1.4f+.5f*Mathf.Sin(k.beamTime*47f)*Mathf.Sin(k.beamTime*13f))*fade,new Vector2(.15f,1.1f));
        Flux(k.glow,tint,.55f*fade,Vector2.zero);
        Flux(k.orbA,hot,1.4f*fade,new Vector2(0,.6f));
        Flux(k.orbB,hot,1.7f*fade,new Vector2(0,-.9f));
    }

    public void HideBeam(int i)
    {
        var k=slots[i];
        if(k==null||!k.beamOn)return;
        k.beamOn=false;k.beamTime=0;
        if(k.beam)k.beam.gameObject.SetActive(false);
        if(k.orbStart)k.orbStart.gameObject.SetActive(false);
        if(k.orbEnd)k.orbEnd.gameObject.SetActive(false);
    }

    public void ShowCharge(int i,Color tint,Vector3 pos,Vector3 aim,float u,float dt)
    {
        var k=slots[i];
        if(!Ready||!k.chargeCore){HideCharge(i);return;}
        float grow=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.02f,.8f,Mathf.Clamp01(u)));
        if(grow<=.01f){HideCharge(i);return;}
        if(!k.chargeOn){k.chargeOn=true;k.chargeTime=0;k.charge.gameObject.SetActive(true);}
        k.chargeTime+=dt;
        k.charge.SetPositionAndRotation(pos,Facing(aim));
        float size=(.12f+.42f*grow)*(1+.07f*Mathf.Sin(k.chargeTime*(16f+22f*u)));
        k.charge.localScale=Vector3.one*size;
        if(k.spin)k.spin.localRotation=Quaternion.AngleAxis(k.chargeTime*190f,Vector3.forward);
        float flick=.85f+.15f*Mathf.Sin(k.chargeTime*36f)+.25f*u;
        Flux(k.chargeCore,Color.Lerp(tint,Color.white,.25f),(1f+1.1f*u)*grow,new Vector2(.15f,.5f));
        Flux(k.chargeRays,Color.Lerp(tint,Color.white,.4f),1.5f*flick*grow,new Vector2(0,.9f));
    }

    public void HideCharge(int i)
    {
        var k=slots[i];
        if(k==null||!k.chargeOn)return;
        k.chargeOn=false;k.chargeTime=0;
        if(k.charge)k.charge.gameObject.SetActive(false);
    }

    public void Hide(int i){HideBeam(i);HideCharge(i);}

    public void Reset()
    {
        for(int i=0;i<slots.Length;i++)Hide(i);
    }

    public void Destroy()
    {
        if(coreMat)Object.Destroy(coreMat);
        if(coilMat)Object.Destroy(coilMat);
        if(boltMat)Object.Destroy(boltMat);
        if(glowMat)Object.Destroy(glowMat);
        if(orbMat)Object.Destroy(orbMat);
        if(chargeMat)Object.Destroy(chargeMat);
        if(raysMat)Object.Destroy(raysMat);
    }
}

public partial class Fighter
{
    KameFx kame;

    void InitKamehameha(){kame=new KameFx(transform);}
    void DestroyKamehameha(){kame?.Destroy();kame=null;}
    void ResetKamehameha(){kame?.Reset();}
    void HideKamehameha(int i){kame?.Hide(i);}
    void HideBeam(int i){kame?.HideBeam(i);}

    void ShowBeam(int i,Combatant a,Vector3 start,Vector3 end,float dt)
    {
        if(kame==null)return;
        var m=Moves.Get(a.strike);
        kame.ShowBeam(i,a.Tint,start,end,a.elapsed-m.Windup,m.Active,dt);
    }

    void ShowCharge(int i,Combatant a,float dt)
    {
        if(kame==null)return;
        var m=Moves.Get(Strike.special);
        if(a.strike!=Strike.special||a.elapsed>=m.Windup){kame.HideCharge(i);return;}
        Vector3 aim=a.Aim;
        Vector3 pos=a.pose!=null&&a.pose.HasHands?a.pose.HandMid:a.Pos+Vector3.up*1.15f+aim*.45f;
        kame.ShowCharge(i,a.Tint,pos,aim,a.elapsed/m.Windup,dt);
    }
}
