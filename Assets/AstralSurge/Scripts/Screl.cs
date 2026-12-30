using UnityEngine;

public partial class Fighter
{
    // Existing combat roles determine the silhouette and skin, never the damage.
    static readonly string[] ScrelSkin={"Musgo","Cobalto","Cobre"};
    static readonly float[] ScrelScale={1.15f,1f,.87f};
    readonly GameObject[] screls=new GameObject[4];
    readonly Vector2[] defaultBody=new Vector2[4];

    bool IsScrel(int role)=>sector==0&&!training&&role>=0&&role<ScrelSkin.Length;
    string EnemyLabel(int role)=>role==3?Guardian:IsScrel(role)?"Screl "+ScrelSkin[role]:roles[role];

    Transform EnemyVisual(int slot,int role)
    {
        if(!IsScrel(role))return models[slot];
        var cc=bodies[slot];
        var prefab=Resources.Load<GameObject>("Screl/Screl");
        var skin=Resources.Load<Material>("Screl/"+ScrelSkin[role]);
        if(!prefab||!skin){
            Debug.LogError("Screl sem prefab ou material: "+ScrelSkin[role]);
            return models[slot];
        }
        defaultBody[slot]=new Vector2(cc.height,cc.radius);
        var scale=ScrelScale[role];
        cc.height=1.8f*scale;
        cc.radius=.43f*scale;
        var instance=Instantiate(prefab,cc.transform,false);
        screls[slot]=instance;
        instance.name=EnemyLabel(role);
        instance.transform.localScale=Vector3.one*scale;
        instance.transform.localPosition=Vector3.up*(cc.center.y-cc.height*.5f);
        var renderer=instance.GetComponent<SkinnedMeshRenderer>();
        renderer.sharedMaterial=skin;
        var block=new MaterialPropertyBlock();
        block.SetTexture("_BaseMap",skin.GetTexture("_BaseMap"));
        renderer.SetPropertyBlock(block);
        models[slot].gameObject.SetActive(false);
        return instance.transform;
    }

    void ClearScrel(int slot)
    {
        var go=screls[slot];
        if(!go)return;
        go.SetActive(false);
        Destroy(go);screls[slot]=null;
        var cc=bodies[slot];
        cc.height=defaultBody[slot].x;
        cc.radius=defaultBody[slot].y;
        models[slot].gameObject.SetActive(true);
    }
}
