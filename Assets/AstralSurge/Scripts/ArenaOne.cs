using UnityEngine;

[ExecuteAlways, DisallowMultipleComponent]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider))]
public sealed class ArenaOne : MonoBehaviour
{
    static Mesh ReadMesh(string id)
    {
        var model = Resources.Load<GameObject>("Arena1/" + id);
        var filter = model ? model.GetComponentInChildren<MeshFilter>() : null;
        return filter ? filter.sharedMesh : null;
    }

    void OnEnable()
    {
        var terrain = ReadMesh("Arena1");
        var collision = ReadMesh("Arena1Collision");
        var color = Resources.Load<Texture2D>("Arena1/Arena1Color");
        if (!terrain || !collision || !color)
        {
            Debug.LogError("Arena 1: faltam malhas ou textura em Resources/Arena1.", this);
            return;
        }

        var bounds = terrain.bounds;
        float scale = 180f / Mathf.Max(bounds.size.x, bounds.size.z);
        // Altura do piso medida na malha exportada, relativa ao limite inferior.
        float floor = bounds.min.y + bounds.size.y * (9.869827f / 58.44498f);
        transform.localScale = Vector3.one * scale;
        transform.localPosition = -new Vector3(bounds.center.x, floor, bounds.center.z) * scale;
        GetComponent<MeshFilter>().sharedMesh = terrain;
        var collider = GetComponent<MeshCollider>();
        if (collider.sharedMesh != collision) collider.sharedMesh = collision;

        var properties = new MaterialPropertyBlock();
        properties.SetTexture("_BaseMap", color);
        properties.SetColor("_BaseColor", Color.white);
        properties.SetFloat("_Smoothness", .12f);
        GetComponent<MeshRenderer>().SetPropertyBlock(properties);
    }
}
