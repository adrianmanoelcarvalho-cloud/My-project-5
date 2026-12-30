using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class CreateTestScene
{
    [MenuItem("Astral Surge/Criar cena de teste")]
    static void Create()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects);

        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Arena";
        ground.transform.localScale = new Vector3(20, 1, 20);

        var cam = Camera.main.gameObject.AddComponent<FollowCamera>();

        var player = new GameObject("Kael Arden");
        player.transform.position = new Vector3(0, 1, 0);
        AddController(player);
        var fighter = player.AddComponent<Fighter>();
        fighter.cam = cam.transform;
        cam.target = player.transform;

        var visual = new GameObject("Visual").transform;
        visual.SetParent(player.transform, false);
        fighter.visual = visual;
        AddModel(visual, "Kael Arden");

        var dummy = new GameObject("Boneco de treino");
        dummy.transform.position = new Vector3(0, 1, 5);
        dummy.transform.rotation = Quaternion.Euler(0, 180, 0);
        AddController(dummy);
        dummy.AddComponent<Target>();
        AddModel(dummy.transform, "Lyra Voss");
    }

    static void AddController(GameObject go)
    {
        var cc = go.AddComponent<CharacterController>();
        cc.height = 1.8f;
        cc.radius = .4f;
    }

    static void AddModel(Transform parent, string name)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/AstralSurge/Models/{name}.glb");
        GameObject model;
        if (asset)
        {
            model = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
            // ajusta para 1,8 m com os pés no chão
            var renderers = model.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return;
            var b = renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            float scale = 1.8f / Mathf.Max(b.size.y, .01f);
            float feet = (b.min.y - model.transform.position.y) * scale;
            model.transform.localScale *= scale;
            model.transform.localPosition = new Vector3(0, -.9f - feet, 0);
        }
        else
        {
            Debug.LogWarning($"Modelo {name}.glb não importado. Instale com.unity.cloud.gltfast. Usando cápsula.");
            model = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            Object.DestroyImmediate(model.GetComponent<Collider>());
            model.transform.SetParent(parent, false);
            model.transform.localScale = new Vector3(.8f, .9f, .8f);
        }
    }
}
