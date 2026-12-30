using UnityEngine;

/// <summary>
/// LOD Group component setup for the Arena 1 terrain.
/// Uses GPU Instancing for static batching and LOD transitions.
/// </summary>
[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
public class ArenaLOD : MonoBehaviour
{
    [Header("LOD Settings")]
    public float transitionDistance = 50f;
    public int LODLevelCount = 4;
    public AnimationCurve screenErrorCostCurve = AnimationCurve.Linear(0, 0, 1, 1);
    
    [Header("GPU Instancing")]
    public bool useGPUInstancing = true;
    public int maxInstances = 1000;
    [System.NonSerialized] public MaterialPropertyBlock propertyBlock;
    
    [Header("Texture Settings")]
    public Texture2D baseTexture;
    public Texture2D normalTexture;
    public Vector2 tiling = new Vector2(8f, 8f);
    
    private MeshRenderer meshRenderer;
    private Material originalMaterial, instancedMaterial;
    
    void Awake()
    {
        meshRenderer = GetComponent<MeshRenderer>();
        
        originalMaterial = meshRenderer.sharedMaterial;
        if (useGPUInstancing && originalMaterial && !originalMaterial.enableInstancing)
        {
            instancedMaterial = new Material(originalMaterial) { enableInstancing = true };
            meshRenderer.sharedMaterial = instancedMaterial;
        }
        // Keep the original renderer until distinct LOD meshes have been assigned.
        var group = GetComponent<LODGroup>();
        if (group != null && group.lodCount > 0) group.RecalculateBounds();
    }

    void OnDestroy()
    {
        if (!instancedMaterial) return;
        if (meshRenderer && meshRenderer.sharedMaterial == instancedMaterial)
            meshRenderer.sharedMaterial = originalMaterial;
        Destroy(instancedMaterial);
    }

    // Material property block for GPU instancing
    public MaterialPropertyBlock GetPropertyBlock()
    {
        if (propertyBlock == null)
        {
            propertyBlock = new MaterialPropertyBlock();
            SetTextureParams(propertyBlock);
        }
        return propertyBlock;
    }
    
    public void SetTextureParams(MaterialPropertyBlock block)
    {
        if (baseTexture != null) block.SetTexture("_MainTex", baseTexture);
        if (normalTexture != null) block.SetTexture("_BumpMap", normalTexture);
        block.SetVector("_Tiling", new Vector4(tiling.x, tiling.y, 0, 0));
    }
}
