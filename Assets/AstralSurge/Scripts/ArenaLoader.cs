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
        _filter = GetComponent<MeshFilter>();
        _renderer = GetComponent<MeshRenderer>();
        _collider = GetComponent<MeshCollider>();
        _props = new MaterialPropertyBlock();

        if (!Application.isPlaying) return;
        LoadArena(arenaIndex);
    }

    public void LoadArena(int index)
    {
        arenaIndex = index;
        currentArena = ArenaRegistry.Get(index);
        ApplyArena(currentArena);
    }

    public void LoadArena(string sceneName)
    {
        currentArena = ArenaRegistry.Get(sceneName);
        arenaIndex = System.Array.IndexOf(ArenaRegistry.All, currentArena);
        if (arenaIndex < 0) arenaIndex = 0;
        ApplyArena(currentArena);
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

    void ApplyArena(ArenaData data)
    {
        if (data == null)
        {
            Debug.LogWarning($"[ArenaLoader] Arena '{fallbackSceneName}' não encontrada, usando fallback.");
            data = ArenaRegistry.Get(fallbackSceneName);
        }

        var visualMesh = LoadMesh(data.sceneName);
        var collisionMesh = LoadMesh(data.sceneName + "Collision");
        var colorTex = LoadTexture(data.sceneName + "Color");

        if (!visualMesh || !collisionMesh || !colorTex)
        {
            Debug.LogError($"[ArenaLoader] Assets faltando para '{data.sceneName}' em Resources/Arenas/{data.sceneName}/");
            return;
        }

        var bounds = visualMesh.bounds;
        float scale = 180f / Mathf.Max(bounds.size.x, bounds.size.z);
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
    }

    static Mesh LoadMesh(string name) => Resources.Load<GameObject>($"Arenas/{name}")?.GetComponentInChildren<MeshFilter>()?.sharedMesh;
    static Texture2D LoadTexture(string name) => Resources.Load<Texture2D>($"Arenas/{name}");

    public Vector3 GetPlayerSpawn() => currentArena?.playerSpawn ?? Vector3.zero;
    public Vector3 GetEnemySpawn(int index)
    {
        if (currentArena?.enemySpawns != null && index < currentArena.enemySpawns.Length)
            return currentArena.enemySpawns[index];
        return Quaternion.Euler(0, 55 * index, 0) * Vector3.forward * 10f;
    }
    public float GetArenaRadius() => currentArena?.arenaRadius ?? 64f;
    public float GetFloorHeight() => currentArena?.floorHeight ?? 1f;

#if UNITY_EDITOR
    void OnValidate()
    {
        if (!Application.isPlaying && currentArena != null)
            ApplyArena(currentArena);
    }
#endif
}