using UnityEngine;

[CreateAssetMenu(fileName = "ArenaData", menuName = "Astral Surge/Arena Data")]
public sealed class ArenaData : ScriptableObject
{
    public string displayName = "Arena";
    public string sceneName = "Arena1";
    [TextArea] public string description;
    public Sprite icon;
    public Color ambientColor = Color.white;
    public Color fogColor = new(0.2f, 0.2f, 0.3f);
    public float fogDensity = 0.01f;
    public Vector3 playerSpawn = Vector3.zero;
    public Vector3[] enemySpawns = new Vector3[3];
    public float arenaRadius = 64f;
    public float floorHeight = 1f;
    public bool hasHazards = false;
    public AudioClip musicOverride;
    public float musicIntensity = 1f;
}

#if UNITY_6000_7_OR_NEWER
[Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
#endif
public static partial class ArenaRegistry
{
    static ArenaData[] _arenas;
    static bool _loaded;

    public static ArenaData[] All
    {
        get
        {
            if (!_loaded) Load();
            return _arenas;
        }
    }

    public static int Count => All.Length;

    public static ArenaData Get(int index)
    {
        var all = All;
        if (index < 0 || index >= all.Length) return all[0];
        return all[index];
    }

    public static ArenaData Get(string sceneName)
    {
        foreach (var a in All) if (a.sceneName == sceneName) return a;
        return All[0];
    }

    static void Load()
    {
        _arenas = Resources.LoadAll<ArenaData>("Arenas");
        if (_arenas.Length == 0) CreateDefault();
        _loaded = true;
    }

    static void CreateDefault()
    {
        var defaultArena = ScriptableObject.CreateInstance<ArenaData>();
        defaultArena.displayName = "Arena 01";
        defaultArena.sceneName = "Arena1";
        defaultArena.description = "A arena original.";
        defaultArena.enemySpawns = new Vector3[]
        {
            new(10, 1, 0), new(-5, 1, 8), new(-5, 1, -8)
        };
        _arenas = new[] { defaultArena };
    }
}