using UnityEngine;
using UnityEngine.Rendering;

// Each sector has three encounters and one final duel.
public partial class Fighter
{
    int sector;
    string SectorName=>sector==0?"Ilha Astral":"Vale de Âmbar";
    string Guardian=>sector==0?"Varkon":"Oráculo de Âmbar";
    MeshCollider island,valley;
    Mesh cliffs,titan;
    Material rocks,bronze,oracle;
    GameObject guardianBody;

    static Mesh Imported(string id)=>Resources.Load<GameObject>("Finals/"+id)
        .GetComponentInChildren<MeshFilter>().sharedMesh;

    // Normalized positions and zero-based triangles, baked from the two STL files.
    static Mesh ReadSurface(string id)
    {
        byte[] data=Resources.Load<TextAsset>("Finals/"+id).bytes;
        int size=System.BitConverter.ToInt32(data,0),count=System.BitConverter.ToInt32(data,4);
        var xyz=new float[size*3];
        var faces=new int[count];
        System.Buffer.BlockCopy(data,8,xyz,0,xyz.Length*4);
        System.Buffer.BlockCopy(data,8+xyz.Length*4,faces,0,count*4);
        var points=new Vector3[size];
        for(int i=0;i<size;i++)points[i]=new Vector3(xyz[i*3],xyz[i*3+1],xyz[i*3+2]);
        var mesh=new Mesh{name=id,indexFormat=IndexFormat.UInt32,vertices=points,triangles=faces};
        if(id=="Titan")mesh.RecalculateNormals();
        return mesh;
    }
    static Material Finish(string texture,Color tint,float metal)
    {
        var mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));
        if(texture!=null)mat.SetTexture("_BaseMap",Resources.Load<Texture2D>("Finals/"+texture+"Color"));
        mat.SetColor("_BaseColor",tint);
        mat.SetFloat("_Metallic",metal);
        mat.SetFloat("_Smoothness",metal>.2f?.48f:.16f);
        return mat;
    }
    static GameObject Surface(string title,Mesh mesh,Material finish,float scale)
    {
        var obj=new GameObject(title);
        obj.AddComponent<MeshFilter>().sharedMesh=mesh;
        obj.AddComponent<MeshRenderer>().sharedMaterial=finish;
        obj.transform.localScale=Vector3.one*scale;
        var b=mesh.bounds;
        obj.transform.localPosition=-new Vector3(b.center.x,b.min.y,b.center.z)*scale;
        return obj;
    }
    void SelectSector(int index)
    {
        sector=index;
        if(!island)island=ground;
        if(index==1&&!valley){
            var terrain=Imported("Valley");
            rocks=Finish("Valley",Color.white,0);
            var obj=Surface(SectorName,terrain,rocks,164/terrain.bounds.size.x);
            cliffs=ReadSurface("Cliffs");
            var collision=new GameObject("Relevo");
            collision.transform.position=new Vector3(82,0,-82*16273/16383f);
            collision.transform.localScale=Vector3.one*164;
            collision.transform.SetParent(obj.transform,true);
            valley=collision.AddComponent<MeshCollider>();
            valley.sharedMesh=cliffs;
        }
        if(island)island.gameObject.SetActive(index==0);
        if(valley)valley.gameObject.SetActive(index==1);
        ground=index==0?island:valley;
        Physics.SyncTransforms();
        Place(bodies[0],Vector3.zero,false);
        rig.ResetView();
    }
    void ShowGuardian()
    {
        if(sector==0){
            if(!titan)titan=ReadSurface("Titan");
            if(!bronze)bronze=Finish(null,new Color(.83f,.43f,.17f),.62f);
        }else if(!oracle)oracle=Finish("Oracle",Color.white,.08f);
        var mesh=sector==0?titan:Imported("Oracle");
        guardianBody=new GameObject(Guardian);
        guardianBody.transform.SetParent(bodies[1].transform,false);
        var skin=Surface(Guardian,mesh,sector==0?bronze:oracle,2.32f/mesh.bounds.size.y);
        skin.transform.SetParent(guardianBody.transform,false);
        models[1].gameObject.SetActive(false);
        PoseGuardian();
    }
    void PoseGuardian()
    {
        if(!guardianBody)return;
        var actor=team[1];
        float attack=actor.strike==Strike.None?0:Mathf.Sin(Mathf.PI*Mathf.Clamp01(actor.elapsed/
            Mathf.Max(.01f,Moves.Get(actor.strike).Windup+.18f)));
        float rise=sector==1?.14f+.07f*Mathf.Sin(Time.time*3):0;
        guardianBody.transform.localPosition=new Vector3(0,-.9f+rise,attack*.32f);
        guardianBody.transform.localRotation=Quaternion.Euler(!actor.Alive?78:actor.stun>0?-14:attack*18,attack*22,0);
    }
    void AdvanceSector()
    {
        Clear(0);Clear(1);
        SelectSector(1-sector);
        locked=false;stop=slow=autosave=0;transform.rotation=Quaternion.identity;
        team[0]=new Combatant(this,bodies[0],models[0],-1,save.Player);
        Spawn();SetMode(ScreenMode.Playing);
    }
    void ReleaseFinals()
    {
        if(valley)Destroy(valley.gameObject);
        foreach(var obj in new UnityEngine.Object[]{titan,cliffs,rocks,bronze,oracle})if(obj)Destroy(obj);
    }
}

