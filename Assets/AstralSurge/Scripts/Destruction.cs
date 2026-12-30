using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Modular destruction system for breakable rocks, trees, and environment objects.
/// Uses object pooling and generates craters + debris upon destruction.
/// </summary>
[RequireComponent(typeof(MeshCollider))]
public class Destruction : MonoBehaviour
{
    [Header("Destruction Settings")]
    public bool canDestroy = true;
    public float destroyThreshold = 25f; // Minimum damage to trigger destruction
    public int maxDebrisCount = 15;
    public float debrisForceScale = 5f;
    
    [Header("Craters")]
    public bool generateCrater = true;
    public float craterRadius = 3f;
    public float craterDepth = 0.5f;
    public AnimationCurve craterHeightCurve;
    
    [Header("Effects")]
    public GameObject debrisPrefab;
    public GameObject dustPrefab;
    public GameObject sparkPrefab;
    public AudioClip destroySound;
    public float soundVolume = 1f;
    
    [Header("Object Pooling")]
    public bool useObjectPooling = true;
    public int poolSize = 50;
    
    private MeshCollider meshCollider;
    private bool isDestroyed;
    private Material originalMaterial;
    private readonly List<GameObject> debrisPool = new List<GameObject>();
    const float DebrisLifetime = 10f;
    const float CraterLifetime = 5f;

    void Awake()
    {
        meshCollider = GetComponent<MeshCollider>();
        var source = GetComponent<MeshRenderer>();
        originalMaterial = source ? source.sharedMaterial : null;

        // One destruction per object. Never prewarm more than a single burst.
        if (!useObjectPooling) return;
        int count = Mathf.Min(poolSize, maxDebrisCount);
        for (int i = 0; i < count; i++)
            debrisPool.Add(CreateNewDebris());
    }

    void OnDestroy()
    {
        // Spawned fragments own their remaining lifetime independently.
        foreach (var unused in debrisPool)
            if (unused) Destroy(unused);
    }

    /// <summary>
    /// Apply damage and potentially destroy the object
    /// </summary>
    /// <param name="damage">Damage amount</param>
    /// <param name="origin">World position of damage origin</param>
    public void TakeDamage(float damage, Vector3 origin)
    {
        if (!canDestroy || isDestroyed) return;
        
        // Check if damage exceeds threshold
        if (damage >= destroyThreshold)
        {
            TriggerDestruction(origin);
        }
    }
    
    /// <summary>
    /// Trigger full destruction sequence
    /// </summary>
    void TriggerDestruction(Vector3 origin)
    {
        if (isDestroyed) return;
        isDestroyed = true;
        
        // Play destruction sound
        if (destroySound != null)
        {
            AudioSource.PlayClipAtPoint(destroySound, origin, soundVolume);
        }
        
        // Generate debris
        GenerateDebris(origin);
        
        // Generate crater if enabled
        if (generateCrater)
        {
            GenerateCrater(origin);
        }
        
        // Disable the original collider and renderer
        if (meshCollider != null) meshCollider.enabled = false;
        var renderer = GetComponent<MeshRenderer>();
        if (renderer != null) renderer.enabled = false;
        
        // Destroy the original gameobject after a delay
        Destroy(gameObject, CraterLifetime);
    }
    
    /// <summary>
    /// Generate debris fragments around the destruction point
    /// </summary>
    void GenerateDebris(Vector3 origin)
    {
        for (int i = 0; i < maxDebrisCount; i++)
        {
            var debris = GetDebrisFromPool();
            float angle = Random.Range(0f, 2 * Mathf.PI);
            var dir = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
            debris.transform.SetPositionAndRotation(origin + dir * Random.Range(.5f, 2f), Random.rotation);
            debris.SetActive(true);
            var rb = debris.GetComponent<Rigidbody>();
            rb.AddForce((dir + Vector3.up * .4f) * Random.Range(debrisForceScale * 2, debrisForceScale * 5), ForceMode.Impulse);
            rb.AddTorque(Random.insideUnitSphere * Random.Range(5f, 15f), ForceMode.Impulse);
            Destroy(debris, DebrisLifetime);
        }
    }

    GameObject GetDebrisFromPool()
    {
        while (useObjectPooling && debrisPool.Count > 0)
        {
            int last = debrisPool.Count - 1;
            var debris = debrisPool[last];
            debrisPool.RemoveAt(last);
            if (debris) return debris;
        }
        return CreateNewDebris();
    }

    GameObject CreateNewDebris()
    {
        // Built-in spheres share their mesh and have a matching solid collider.
        var debris = debrisPrefab ? Instantiate(debrisPrefab) : GameObject.CreatePrimitive(PrimitiveType.Sphere);
        debris.SetActive(false);
        debris.transform.SetParent(transform.parent, true);
        if (!debrisPrefab)
        {
            debris.name = "Debris";
            debris.transform.localScale = Vector3.one * Random.Range(.4f, 1.6f);
            if (originalMaterial) debris.GetComponent<MeshRenderer>().sharedMaterial = originalMaterial;
        }
        if (!debris.GetComponentInChildren<Collider>(true)) debris.AddComponent<SphereCollider>();
        if (!debris.TryGetComponent<Rigidbody>(out var rb))
            rb = debris.AddComponent<Rigidbody>();
        rb.isKinematic = false;
        rb.mass = Random.Range(0.5f, 2f);
        rb.linearDamping = 0.5f;
        rb.angularDamping = 0.5f;
        return debris;
    }

    void GenerateCrater(Vector3 origin)
    {
        if (craterRadius <= 0f) return;
        const int segments = 16;
        var vertices = new Vector3[1 + 2 * segments];
        var uv = new Vector2[vertices.Length];
        var triangles = new int[segments * 9];
        vertices[0] = Vector3.down * craterDepth;
        uv[0] = new Vector2(.5f, .5f);
        float middle = craterHeightCurve != null && craterHeightCurve.length > 0
            ? Mathf.Clamp01(craterHeightCurve.Evaluate(.5f)) : .55f;
        for (int i = 0; i < segments; i++)
        {
            float angle = i * (2 * Mathf.PI / segments);
            var radial = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
            int inner = 1 + i, next = 1 + (i + 1) % segments;
            int rim = inner + segments, rimNext = next + segments;
            vertices[inner] = radial * (.5f * craterRadius) + Vector3.down * (craterDepth * middle);
            vertices[rim] = radial * craterRadius;
            var tex = new Vector2(radial.x, radial.z);
            uv[inner] = uv[0] + .25f * tex;
            uv[rim] = uv[0] + .5f * tex;
            int j = 9 * i;
            triangles[j] = 0; triangles[j+1] = next; triangles[j+2] = inner;
            triangles[j+3] = inner; triangles[j+4] = next; triangles[j+5] = rim;
            triangles[j+6] = rim; triangles[j+7] = next; triangles[j+8] = rimNext;
        }
        var mesh = new Mesh { name = "Crater", vertices = vertices, uv = uv, triangles = triangles };
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        var crater = new GameObject("Crater");
        crater.transform.position = origin + Vector3.up * .1f;
        crater.transform.SetParent(transform.parent, true);
        crater.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = crater.AddComponent<MeshRenderer>();
        var material = originalMaterial;
        if (!material)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader)
            {
                material = new Material(shader);
                Destroy(material, CraterLifetime);
            }
        }
        renderer.sharedMaterial = material;
        crater.AddComponent<MeshCollider>().sharedMesh = mesh;
        // Cleanup must still happen if the owner or its coroutine stops early.
        Destroy(crater, CraterLifetime);
        Destroy(mesh, CraterLifetime);
        if (material && isActiveAndEnabled)
            StartCoroutine(FadeCraterOverTime(renderer, material));
    }

    System.Collections.IEnumerator FadeCraterOverTime(MeshRenderer renderer, Material mat)
    {
        int tint = Shader.PropertyToID(mat.HasProperty("_BaseColor") ? "_BaseColor" : "_Color");
        if (!mat.HasProperty(tint)) yield break;
        var props = new MaterialPropertyBlock();
        Color color = mat.GetColor(tint);
        float alpha = color.a;
        for (float elapsed = 0; elapsed < CraterLifetime && renderer; elapsed += Time.deltaTime)
        {
            color.a = alpha * (1 - elapsed / CraterLifetime);
            props.SetColor(tint, color);
            renderer.SetPropertyBlock(props);
            yield return null;
        }
    }

    /// <summary>
    /// Draw gizmos for editor visualization
    /// </summary>
    void OnDrawGizmosSelected()
    {
        if (!canDestroy) return;
        
        Gizmos.color = Color.red;
        Gizmos.matrix = Matrix4x4.identity;
        Gizmos.DrawWireSphere(transform.position, craterRadius);
        
        // Draw damage radius
        Gizmos.color = new Color(1, 0.5f, 0, 0.3f);
        Gizmos.DrawWireSphere(transform.position, destroyThreshold / 2f);
    }
}

/// <summary>
/// Helper class for creating procedural meshes
/// </summary>
public static class CreateProceduralMesh
{
    public static Mesh CreateSphere(float radius = 1f, int subdivisions = 3)
    {
        Mesh mesh = new Mesh();
        mesh.name = "ProceduralSphere";
        
        int segments = 20 + Mathf.Clamp(subdivisions, 0, 46) * 5;
        int vertCount = (segments + 1) * (segments + 1);
        Vector3[] vertices = new Vector3[vertCount];
        Vector2[] uv = new Vector2[vertCount];
        int[] triangles = new int[segments * segments * 6];
        
        float x, y;
        
        float sectorStep = 2f * Mathf.PI / segments;
        float stackStep = Mathf.PI / segments;
        
        int vertexIndex = 0;
        for (int i = 0; i <= segments; i++)
        {
            float stackAngle = Mathf.PI / 2f - i * stackStep; // angle from Y axis
            float xy = radius * Mathf.Cos(stackAngle); // radius around Y axis
            float z = radius * Mathf.Sin(stackAngle);
            
            for (int j = 0; j <= segments; j++)
            {
                float sectorAngle = j * sectorStep; // angle from X axis
                
                x = xy * Mathf.Cos(sectorAngle);
                y = xy * Mathf.Sin(sectorAngle);
                
                
                vertices[vertexIndex] = new Vector3(x, y, z);
                
                // UV coordinates
                uv[vertexIndex] = new Vector2(
                    1f - (sectorAngle / (2f * Mathf.PI)),
                    0.5f - (stackAngle / Mathf.PI));
                
                vertexIndex++;
            }
        }
        
        // Generate triangles
        int triangleIndex = 0;
        for (int i = 0; i < segments; i++)
        {
            for (int j = 0; j < segments; j++)
            {
                int currentRow = (i * (segments + 1)) + j;
                int nextRow = ((i + 1) * (segments + 1)) + j;
                
                triangles[triangleIndex] = currentRow;
                triangles[triangleIndex + 1] = nextRow;
                triangles[triangleIndex + 2] = currentRow + 1;
                
                triangles[triangleIndex + 3] = nextRow;
                triangles[triangleIndex + 4] = nextRow + 1;
                triangles[triangleIndex + 5] = currentRow + 1;
                
                triangleIndex += 6;
            }
        }
        
        mesh.vertices = vertices;
        mesh.uv = uv;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        
        return mesh;
    }
}