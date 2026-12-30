using UnityEngine;

[ExecuteAlways, DisallowMultipleComponent]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider))]
public sealed class ArenaLoader : MonoBehaviour
{
    [Header("Runtime (preenchido automaticamente)")]
    public ArenaData currentArena;
    public int arenaIndex = 0;

    [Header("Configuração de Fallback")]
    public string fallbackSceneName = "Arena1";

    MeshFilter _filter;
    MeshRenderer _renderer;
    MeshCollider _collider;
    MaterialPropertyBlock _props;

    void OnEnable()
    {
        CacheComponents();
        if (Application.isPlaying) LoadArena(arenaIndex);
    }

    void CacheComponents()
    {
        _filter = GetComponent<MeshFilter>();
        _renderer = GetComponent<MeshRenderer>();
        _collider = GetComponent<MeshCollider>();
        _props ??= new MaterialPropertyBlock();
    }

    public void LoadArena(int index)
    {
        var arenas = ArenaRegistry.All;
        int next = index >= 0 && index < arenas.Length ? index : 0;
        if (ApplyArena(arenas[next]))
        {
            currentArena = arenas[next];
            arenaIndex = next;
        }
    }

    public void LoadArena(string sceneName)
    {
        var arenas = ArenaRegistry.All;
        int next = System.Array.FindIndex(arenas, a => a && a.sceneName == sceneName);
        if (next < 0) next = System.Array.IndexOf(arenas, ArenaRegistry.Get(fallbackSceneName));
        LoadArena(next);
    }

    public void LoadNextArena()
    {
        int next = (arenaIndex + 1) % ArenaRegistry.Count;
        LoadArena(next);
    }

    public void LoadPreviousArena()
    {
        int prev = (arenaIndex - 1 + ArenaRegistry.Count) % ArenaRegistry.Count;
        LoadArena(prev);
    }

    bool ApplyArena(ArenaData data)
    {
        if (data == null)
        {
            Debug.LogWarning($"[ArenaLoader] Arena '{fallbackSceneName}' não encontrada, usando fallback.");
            data = ArenaRegistry.Get(fallbackSceneName);
        }

        if (!data || string.IsNullOrEmpty(data.sceneName)) return false;
        if (!_filter || !_renderer || !_collider) CacheComponents();
        if (!_filter || !_renderer || !_collider) return false;

        var visualMesh = LoadMesh(data.sceneName, "");
        var collisionMesh = LoadMesh(data.sceneName, "Collision");
        var colorTex = LoadResource<Texture2D>(data.sceneName, "Color");

        if (!visualMesh || !collisionMesh || !colorTex)
        {
            Debug.LogError($"[ArenaLoader] Assets faltando para '{data.sceneName}' em Resources/Arenas/{data.sceneName}/");
            return false;
        }

        var bounds = visualMesh.bounds;
        float span = Mathf.Max(bounds.size.x, bounds.size.z);
        if (span <= Mathf.Epsilon)
        {
            Debug.LogError($"[ArenaLoader] Malha sem extensão para '{data.sceneName}'.");
            return false;
        }
        float scale = 180f / span;
        float floor = bounds.min.y + bounds.size.y * (9.869827f / 58.44498f);

        transform.localScale = Vector3.one * scale;
        transform.localPosition = -new Vector3(bounds.center.x, floor, bounds.center.z) * scale;

        _filter.sharedMesh = visualMesh;
        if (_collider.sharedMesh != collisionMesh) _collider.sharedMesh = collisionMesh;

        _renderer.GetPropertyBlock(_props);
        _props.SetTexture("_BaseMap", colorTex);
        _props.SetColor("_BaseColor", data.ambientColor);
        _props.SetFloat("_Smoothness", 0.12f);
        _renderer.SetPropertyBlock(_props);

        RenderSettings.ambientLight = data.ambientColor;
        RenderSettings.fogColor = data.fogColor;
        RenderSettings.fogDensity = data.fogDensity;

        Debug.Log($"[ArenaLoader] Carregada: {data.displayName} ({data.sceneName})");
        return true;
    }

    static T LoadResource<T>(string id, string suffix) where T : Object
    {
        // Keep the flat paths used by older arena packs as a fallback.
        var resource = Resources.Load<T>($"Arenas/{id}/{id}{suffix}");
        return resource ? resource : Resources.Load<T>($"Arenas/{id}{suffix}");
    }

    static Mesh LoadMesh(string id, string suffix)
    {
        var obj = LoadResource<GameObject>(id, suffix);
        var filter = obj ? obj.GetComponentInChildren<MeshFilter>(true) : null;
        return filter ? filter.sharedMesh : LoadResource<Mesh>(id, suffix);
    }

    public Vector3 GetPlayerSpawn() => currentArena?.playerSpawn ?? Vector3.zero;
    public Vector3 GetEnemySpawn(int index)
    {
        if (index >= 0 && currentArena?.enemySpawns != null && index < currentArena.enemySpawns.Length)
            return currentArena.enemySpawns[index];
        return Quaternion.Euler(0, 55 * index, 0) * Vector3.forward * 10f;
    }
    public float GetArenaRadius() => currentArena?.arenaRadius ?? 64f;
    public float GetFloorHeight() => currentArena?.floorHeight ?? 1f;

#if UNITY_EDITOR
    volatile bool refreshPreview;
    void OnValidate() => refreshPreview = true;

    void Update()
    {
        if (!refreshPreview) return;
        refreshPreview = false;
        if (!Application.isPlaying && currentArena) ApplyArena(currentArena);
    }
#endif
}
