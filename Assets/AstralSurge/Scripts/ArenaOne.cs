using UnityEngine;

// The scene stores the original FBX mesh, material and collider directly.
[DisallowMultipleComponent, RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider))]
public sealed class ArenaOne : MonoBehaviour
{
    void Awake()
    {
        if(GetComponent<MeshFilter>().sharedMesh&&GetComponent<MeshCollider>().sharedMesh)
            ArenaSea.Create(this);
    }
}
