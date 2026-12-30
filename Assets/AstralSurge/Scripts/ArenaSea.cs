using UnityEngine;

// Mar em volta da arena e parede invisível na borda. É criado sozinho ao dar Play.
#if UNITY_6000_7_OR_NEWER
[Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
#endif
public sealed partial class ArenaSea : MonoBehaviour
{
    // raio jogável usado também no nascimento e no teleporte dos lutadores
    public static float Radius { get; private set; } = 64;
    const float MaxRadius=64, Size=1600;
    const int Cells=200, Sides=64;

    Mesh seaMesh;
    Material seaMaterial;

    // Rebuild on each scene load, including script reloads in Play Mode.
    public static void Create(ArenaOne arena)
    {
        var scene=arena.gameObject.scene;
        foreach(var root in scene.GetRootGameObjects())
            if(root.TryGetComponent<ArenaSea>(out _))return;
        Radius=MaxRadius;
        RenderSettings.skybox=Resources.Load<Material>("AstralSky");
        var host=new GameObject("Mar e limites");
        if(host.scene!=scene)UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(host,scene);
        host.AddComponent<ArenaSea>().Build(arena);
    }

    void OnDestroy()
    {
        if(seaMesh)Destroy(seaMesh);
        if(seaMaterial)Destroy(seaMaterial);
    }
    void Build(ArenaOne arena)
    {
        var bounds=arena.GetComponent<Renderer>().bounds;
        var ground=arena.GetComponent<MeshCollider>();
        var center=new Vector3(bounds.center.x,0,bounds.center.z);
        Radius=Mathf.Min(MaxRadius,Mathf.Min(bounds.extents.x,bounds.extents.z)*.95f);

        // o mar fica abaixo do ponto mais baixo em que dá para pisar
        float lowest=float.MaxValue;
        for(float x=-Radius;x<=Radius;x+=4)
            for(float z=-Radius;z<=Radius;z+=4){
                var ray=new Ray(center+new Vector3(x,bounds.max.y+5,z),Vector3.down);
                if(x*x+z*z<Radius*Radius&&ground.Raycast(ray,out var hit,bounds.size.y+10)&&hit.normal.y>.55f)
                    lowest=Mathf.Min(lowest,hit.point.y);
            }
        if(lowest==float.MaxValue)lowest=0;

        Sea(new Vector3(center.x,lowest-2,center.z));
        Walls(center);
    }
    void Walls(Vector3 center)
    {
        float width=2*Mathf.PI*Radius/Sides+.6f;
        for(int i=0;i<Sides;i++){
            var dir=Quaternion.Euler(0,360f*i/Sides,0)*Vector3.forward;
            var wall=new GameObject("Parede invisível"){layer=2}; // Ignore Raycast: não atrapalha a câmera
            wall.transform.SetParent(transform,false);
            wall.transform.SetPositionAndRotation(center+dir*(Radius+1),Quaternion.LookRotation(dir));
            wall.AddComponent<BoxCollider>().size=new Vector3(width,260,1);
        }
    }
    void Sea(Vector3 position)
    {
        int row=Cells+1;
        var pos=new Vector3[row*row];
        var tri=new int[Cells*Cells*6];
        for(int z=0,i=0;z<row;z++)
            for(int x=0;x<row;x++,i++)
                pos[i]=new Vector3((float)x/Cells-.5f,0,(float)z/Cells-.5f)*Size;
        for(int z=0,t=0;z<Cells;z++)
            for(int x=0;x<Cells;x++){
                int i=z*row+x;
                tri[t++]=i;tri[t++]=i+row;tri[t++]=i+1;
                tri[t++]=i+1;tri[t++]=i+row;tri[t++]=i+row+1;
            }
        var mesh=seaMesh=new Mesh{name="Mar",vertices=pos,triangles=tri};
        mesh.bounds=new Bounds(Vector3.zero,new Vector3(Size,10,Size));

        var sea=new GameObject("Mar");
        sea.transform.SetParent(transform,false);
        sea.transform.position=position;
        sea.AddComponent<MeshFilter>().sharedMesh=mesh;
        var r=sea.AddComponent<MeshRenderer>();
        r.sharedMaterial=seaMaterial=new Material(Resources.Load<Shader>("AstralSea"));
        r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    }
}
