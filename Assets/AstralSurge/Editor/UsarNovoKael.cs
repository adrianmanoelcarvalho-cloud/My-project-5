using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class UsarNovoKael
{
    const string Folder="Assets/AstralSurge/Models/";
    [MenuItem("Astral Surge/Usar novo modelo no Kael")]
    static void Run()
    {
        var fighter=Object.FindAnyObjectByType<Fighter>();
        if(EditorApplication.isPlaying||!fighter||!fighter.visual||fighter.visual.childCount==0){
            Debug.LogError("Saia do Play e abra a cena 'versa 1' antes.");return;
        }
        string path=Folder+"KaelNovo.fbx";
        if(AssetImporter.GetAtPath(path) is ModelImporter importer){
            Directory.CreateDirectory(Folder+"KaelNovoTexturas");
            if(importer.ExtractTextures(Folder+"KaelNovoTexturas")){
                AssetDatabase.Refresh();importer.SaveAndReimport();
            }
        }
        var asset=AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if(!asset){Debug.LogError("Não encontrei "+path);return;}

        var scene=fighter.gameObject.scene;
        if(!string.IsNullOrEmpty(scene.path))
            AssetDatabase.CopyAsset(scene.path,AssetDatabase.GenerateUniqueAssetPath(scene.path.Replace(".unity"," backup.unity")));

        var old=fighter.visual.GetChild(0);
        var target=Measure(old.gameObject);
        var model=(GameObject)PrefabUtility.InstantiatePrefab(asset,fighter.visual);
        model.transform.localRotation=old.localRotation;
        var b=Measure(model);
        model.transform.localScale*=target.size.y/Mathf.Max(b.size.y,.001f);
        b=Measure(model);
        model.transform.position+=new Vector3(target.center.x-b.center.x,target.min.y-b.min.y,target.center.z-b.center.z);
        Object.DestroyImmediate(old.gameObject);
        model.transform.SetAsFirstSibling();
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("Kael trocado. Confira a cena e salve com Ctrl+S.");
    }
    static Bounds Measure(GameObject go)
    {
        var r=go.GetComponentsInChildren<Renderer>();
        if(r.Length==0)return new Bounds(go.transform.position,Vector3.one*1.8f);
        var b=r[0].bounds;
        foreach(var x in r)b.Encapsulate(x.bounds);
        return b;
    }
}
