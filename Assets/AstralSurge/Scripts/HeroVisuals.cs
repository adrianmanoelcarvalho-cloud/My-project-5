using UnityEngine;

public partial class Fighter
{
    [Tooltip("Mantém o modelo de Kael escolhido na cena em vez do visual Azul.")]
    public bool useSceneKael;

    // Substitute only scene instances. Keep the serialized avatars as a fallback.
    static Transform HeroVisual(Transform original, string resource, string hero)
    {
        var prefab=Resources.Load<GameObject>("Heroes/"+resource);
        if(!prefab || !prefab.TryGetComponent<SkinnedMeshRenderer>(out var skin)
            || !skin.sharedMesh || !skin.sharedMaterial || !skin.sharedMaterial.mainTexture){
            Debug.LogWarning("Usando o modelo da cena para "+hero+".");
            return original;
        }
        var next=Instantiate(prefab,original.parent,false).transform;
        next.name=hero;
        next.localPosition=Vector3.down*.9f;
        next.localRotation=Quaternion.identity;
        next.SetSiblingIndex(original.GetSiblingIndex());
        original.gameObject.SetActive(false);
        if(Application.isPlaying)Destroy(original.gameObject);
        return next;
    }

    void InstallHeroes()
    {
        if(!useSceneKael)models[0]=HeroVisual(models[0],"Azul","Kael Arden");
        for(int i=1;i<models.Length;i++)
            models[i]=HeroVisual(models[i],"Vinho","Lyra Voss");
    }
}
