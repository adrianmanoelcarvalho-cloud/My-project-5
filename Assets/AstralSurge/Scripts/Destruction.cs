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
    private bool isDestroyed = false;
    private Material originalMaterial;
    private Transform cachedTransform;
    
    // Object pool for debris
    private List<GameObject> debrisPool = new List<GameObject>();
    private bool poolInitialized = false;
    
    void Awake()
    {
        cachedTransform = transform;
        meshCollider = GetComponent<MeshCollider>();
        
        if (useObjectPooling)
        {
            InitializePool();
        }
    }
    
    void InitializePool()
    {
        if (debrisPool.Count > 0) return;
        
        for (int i = 0; i < poolSize; i++)
        {
            GameObject debris = new GameObject("Debris Pool Entry");
            debris.transform.parent = transform.parent;
            debris.transform.position = Vector3.zero;
            debris.transform.rotation = Quaternion.identity;
            debris.hideFlags = HideFlags.HideAndDontSave;
            
            // Add a simple mesh filter with a cube or sphere
            MeshFilter mf = debris.AddComponent<MeshFilter>();
            MeshRenderer mr = debris.AddComponent<MeshRenderer>();
            
            // Use a sphere for debris
            mf.mesh = CreateProceduralMesh.CreateSphere(0.5f);
            mr.material = GetComponent<MeshRenderer>()?.material;
            
            // Set up collider
            SphereCollider col = debris.AddComponent<SphereCollider>();
            col.radius = 0.3f;
            col.isTrigger = true;
            
            debrisPool.Add(debris);
        }
        
        poolInitialized = true;
    }
    
    /// <summary>
    /// Apply damage and potentially destroy the object
    /// </summary>
    /// <param name="damage">Damage amount</param>
    /// <paramile origin">World position of damage origin</param>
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
        Destroy(gameObject, 5f);
    }
    
    /// <summary>
    /// Generate debris fragments around the destruction point
    /// </summary>
    void GenerateDebris(Vector3 origin)
    {
        int debrisCount = Mathf.Min(maxDebrisCount, debrisPool.Count);
        
        for (int i = 0; i < debrisCount; i++)
        {
            GameObject debris = GetDebrisFromPool();
            if (debris == null) continue;
            
            // Position debris around origin
            float angle = Random.Range(0f, 360f);
            float distance = Random.Range(0.5f, 2f);
            Vector3 pos = origin + new Vector3(Mathf.Cos(angle) * distance, 0, Mathf.Sin(angle) * distance);
            
            debris.transform.position = pos;
            debris.transform.rotation = Random.rotation;
            
            // Add force based on direction and randomness
            Rigidbody rb = debris.GetComponent<Rigidbody>();
            if (rb != null)
            {
                Vector3 dir = (debris.transform.position - origin).normalized;
                rb.AddForce(dir * Random.Range(debrisForceScale * 2, debrisForceScale * 5), ForceMode.Impulse);
                rb.AddTorque(Random.insideUnitSphere * Random.Range(5f, 15f), ForceMode.Impulse);
            }
            
            // Set lifetime
            Destroy(debris, 10f);
        }
    }
    
    /// <summary>
    /// Get a debris object from the pool
    /// </summary>
    GameObject GetDebrisFromPool()
    {
        // Return first inactive debris
        for (int i = 0; i < debrisPool.Count; i++)
        {
            if (!debrisPool[i].activeInHierarchy)
            {
                return debrisPool[i];
            }
        }
        
        // If pool is exhausted, create a new one
        return CreateNewDebris();
    }
    
    /// <summary>
    /// Create a new debris object when pool is exhausted
    /// </summary>
    GameObject CreateNewDebris()
    {
        GameObject debris = new GameObject("Debris");
        debris.transform.parent = transform.parent;
        
        MeshFilter mf = debris.AddComponent<MeshFilter>();
        MeshRenderer mr = debris.AddComponent<MeshRenderer>();
        mf.mesh = CreateProceduralMesh.CreateSphere(Random.Range(0.2f, 0.8f));
        mr.material = GetComponent<MeshRenderer>()?.material;
        
        SphereCollider col = debris.AddComponent<SphereCollider>();
        col.radius = Random.Range(0.2f, 0.5f);
        
        Rigidbody rb = debris.AddComponent<Rigidbody>();
        rb.mass = Random.Range(0.5f, 2f);
        rb.drag = 0.5f;
        rb.angularDrag = 0.5f;
        
        return debris;
    }
    
    /// <summary>
    /// Generate a crater at the destruction point
    /// </summary>
    void GenerateCrater(Vector3 origin)
    {
        // Create a crater gameobject
        GameObject crater = new GameObject("Crater");
        crater.transform.position = origin + Vector3.up * 0.1f;
        crater.transform.parent = transform.parent;
        
        // Add a mesh filter with a plane that has been scaled to look like a crater
        MeshFilter mf = crater.AddComponent<MeshFilter>();
        MeshRenderer mr = crater.AddComponent<MeshRenderer>();
        
        // Create a plane mesh with subdivisions
        Mesh mesh = new Mesh();
        Vector3[] vertices = new Vector3[16];
        Vector2[] uv = new Vector2[16];
        int[] triangles = new int[36];
        
        // Create a flat plane with a depression in the center
        float radius = craterRadius;
        float depth = craterDepth;
        
        for (int i = 0; i < 4; i++)
        {
            float angle = i * 90f;
            float x = Mathf.Cos(angle) * radius;
            float z = Mathf.Sin(angle) * radius;
            vertices[i] = new Vector3(x, 0, z);
            uv[i] = new Vector2(x / radius + 0.5f, z / radius + 0.5f);
        }
        
        // Add center vertex depressed
        vertices[4] = Vector3.zero;
        uv[4] = new Vector2(0.5f, 0.5f);
        
        // Create depression vertices around center
        int vertexIndex = 5;
        for (int i = 0; i < 8; i++)
        {
            float angle = i * 45f;
            float r = radius * 0.5f + Random.Range(0, radius * 0.2f);
            float x = Mathf.Cos(angle) * r;
            float z = Mathf.Sin(angle) * r;
            float y = -depth * Random.Range(0.3f, 1f);
            vertices[vertexIndex] = new Vector3(x, y, z);
            uv[vertexIndex] = new Vector2((x / radius) + 0.5f, (z / radius) + 0.5f);
            vertexIndex++;
        }
        
        // Triangulate
        for (int i = 0; i < 16; i++)
        {
            triangles[i * 3] = 0;
            triangles[i * 3 + 1] = (i + 1) % 4 + 4;
            triangles[i * 3 + 2] = ((i + 1) % 4 + 4 == 4) ? 5 : ((i + 1) % 4 + 4);
        }
        
        mesh.vertices = vertices;
        mesh.uv = uv;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        
        mf.mesh = mesh;
        
        // Add collider
        MeshCollider craterCollider = crater.AddComponent<MeshCollider>();
        craterCollider.sharedMesh = mesh;
        craterCollider.convex = true;
        
        // Fade out crater over time
        StartCoroutine(FadeCraterOverTime(crater, 5f));
    }
    
    /// <summary>
    /// Fade out crater over time
    /// </summary>
    System.Collections.IEnumerator FadeCraterOverTime(GameObject crater, float duration)
    {
        float elapsed = 0f;
        MeshRenderer mr = crater.GetComponent<MeshRenderer>();
        Material mat = mr.material;
        
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(1 - (elapsed / duration));
            Color c = mat.color;
            c.a = Mathf.Lerp(1f, 0f, t);
            mat.color = c;
            yield return null;
        }
        
        Destroy(crater);
    }
    
    /// <summary>
    /// Draw gizmos for editor visualization
    /// </summary>
    void OnDrawGizmosSelected()
    {
        if (!canDestroy) return;
        
        Gizmos.color = Color.red;
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireSphere(transform.position, 5f);
        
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
        
        int segments = 20 + subdivisions * 5;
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
                    1f - (stackAngle / Mathf.PI));
                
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