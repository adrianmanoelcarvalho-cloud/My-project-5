using UnityEngine;
using UnityEngine.Rendering;

// Aura em 3D: duas cascas em forma de chama, faíscas subindo e uma luz pulsante.
public sealed class AuraFx : MonoBehaviour
{
    Material flame,spark;
    Mesh mesh;
    MeshRenderer outer,inner;
    ParticleSystem sparks;
    Light glow;

    public static AuraFx Create(Transform parent)
    {
        var go=new GameObject("Aura");
        go.transform.SetParent(parent,false);
        var fx=go.AddComponent<AuraFx>();
        fx.Build();
        return fx;
    }
    void Build()
    {
        var shader=Resources.Load<Shader>("AstralAura");
        flame=new Material(shader);spark=new Material(shader);
        spark.SetFloat("_Flame",0);
        mesh=Shell(48,20);
        outer=Layer("Casca externa",Vector3.one);
        inner=Layer("Casca interna",new Vector3(.72f,.86f,.72f));

        var go=new GameObject("Faíscas");go.transform.SetParent(transform,false);
        go.transform.localPosition=Vector3.down*.95f;
        sparks=go.AddComponent<ParticleSystem>();
        var main=sparks.main;
        main.startLifetime=new ParticleSystem.MinMaxCurve(.3f,.65f);
        main.startSpeed=0;
        main.startSize=new ParticleSystem.MinMaxCurve(.05f,.14f);
        main.simulationSpace=ParticleSystemSimulationSpace.World;
        main.maxParticles=200;
        var shape=sparks.shape;
        shape.shapeType=ParticleSystemShapeType.Circle;
        shape.radius=.8f;shape.rotation=new Vector3(90,0,0);
        var vel=sparks.velocityOverLifetime;
        vel.enabled=true;vel.space=ParticleSystemSimulationSpace.World;
        vel.x=new ParticleSystem.MinMaxCurve(0f);
        vel.y=new ParticleSystem.MinMaxCurve(4.5f);
        vel.z=new ParticleSystem.MinMaxCurve(0f);
        var r=go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial=spark;
        r.renderMode=ParticleSystemRenderMode.Stretch;r.lengthScale=5;
        r.shadowCastingMode=ShadowCastingMode.Off;

        glow=new GameObject("Luz").AddComponent<Light>();
        glow.transform.SetParent(transform,false);
        glow.type=LightType.Point;glow.range=7;glow.shadows=LightShadows.None;
        BuildFlux();
        Hide(true);
    }
    MeshRenderer Layer(string name,Vector3 scale)
    {
        var go=new GameObject(name);go.transform.SetParent(transform,false);
        go.transform.localScale=scale;
        go.AddComponent<MeshFilter>().sharedMesh=mesh;
        var r=go.AddComponent<MeshRenderer>();
        r.sharedMaterial=flame;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
        return r;
    }
    static Mesh Shell(int sides,int rows)
    {
        int n=(sides+1)*(rows+1);
        var pos=new Vector3[n];var uv=new Vector2[n];var col=new Color[n];var tri=new int[sides*rows*6];
        for(int y=0,i=0;y<=rows;y++)
            for(int x=0;x<=sides;x++,i++){
                float u=(float)x/sides,h=(float)y/rows,a=u*Mathf.PI*2;
                float radius=Mathf.Sin(Mathf.PI*(.18f+.78f*h))*.95f;
                pos[i]=new Vector3(Mathf.Cos(a)*radius,-1+h*2.7f,Mathf.Sin(a)*radius);
                uv[i]=new Vector2(u,h);col[i]=Color.white;
            }
        for(int y=0,t=0;y<rows;y++)
            for(int x=0;x<sides;x++){
                int i=y*(sides+1)+x,up=i+sides+1;
                tri[t++]=i;tri[t++]=up;tri[t++]=i+1;
                tri[t++]=i+1;tri[t++]=up;tri[t++]=up+1;
            }
        var m=new Mesh{name="Chama",vertices=pos,uv=uv,colors=col,triangles=tri};
        m.RecalculateNormals();
        m.bounds=new Bounds(new Vector3(0,.8f,0),new Vector3(4,6,4));
        return m;
    }
    // power: 1 carregando, maior na transformação, menor enquanto transformado
    public void Show(Vector3 position,Color color,float power)
    {
        transform.SetPositionAndRotation(position,Quaternion.identity);
        float pulse=1+.07f*Mathf.Sin(Time.time*23);
        transform.localScale=Vector3.one*pulse*Mathf.Lerp(.8f,1.1f,power);
        flame.SetColor("_Color",color);spark.SetColor("_Color",color);
        flame.SetFloat("_Power",power);
        outer.enabled=inner.enabled=glow.enabled=true;
        glow.color=color;glow.intensity=4*power*pulse;
        var e=sparks.emission;e.enabled=true;e.rateOverTime=90*power;
        if(!sparks.isPlaying)sparks.Play();
    }
    public void Hide(bool clear=false)
    {
        if(energy) energy.enabled=false;
        age=strength=0;
        outer.enabled=inner.enabled=glow.enabled=false;
        var e=sparks.emission;e.enabled=false;
        if(clear)sparks.Clear();
    }
    Material flux;
    Mesh planes;
    MeshRenderer energy;
    float age,strength;
    static readonly int FrameID=Shader.PropertyToID("_Frame"), PowerID=Shader.PropertyToID("_Power");
    static readonly Color Ice=new Color(.12f,.54f,1);

    void BuildFlux()
    {
        flux=new Material(Resources.Load<Shader>("KaelFlux"));
        flux.mainTexture=Resources.Load<Texture2D>("KaelFluxFrames");
        planes=new Mesh{name="Kael - chama e vento"};
        planes.vertices=new Vector3[]{
            new(-.5f,-.5f,0),new(.5f,-.5f,0),new(.5f,.5f,0),new(-.5f,.5f,0),
            new(-.5f,-.5f,1),new(.5f,-.5f,1),new(.5f,.5f,1),new(-.5f,.5f,1)};
        planes.uv=new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up,
                        Vector2.zero,Vector2.right,Vector2.one,Vector2.up};
        planes.triangles=new[]{0,1,2,0,2,3,4,5,6,4,6,7};
        planes.bounds=new Bounds(Vector3.zero,Vector3.one*5);
        energy=Layer("Fluxo azul",Vector3.one);
        energy.GetComponent<MeshFilter>().sharedMesh=planes;
        energy.sharedMaterial=flux;
    }

    public void UpdateKael(Vector3 pos,bool active,float target,float dt)
    {
        strength=Mathf.MoveTowards(strength,active?target:0,dt*(active?10:6));
        if(strength<=0){Hide();return;}

        age+=dt;
        Show(pos,Ice,strength);
        transform.localScale=Vector3.one;
        outer.enabled=false;
        flame.SetFloat(PowerID,.095f*strength);
        glow.intensity=1.1f*strength;
        energy.enabled=true;
        flux.SetFloat(FrameID,age*30);
        flux.SetFloat(PowerID,strength);
    }
    void OnDestroy(){Destroy(flux);Destroy(planes);Destroy(flame);Destroy(spark);Destroy(mesh);}
}
