using UnityEngine;

// The preview owns its model and camera. Never move or pose a combatant here.
sealed class DuelPreview
{
    const int PreviewLayer = 30;
    readonly GameObject stage;
    readonly Camera lens;
    readonly RenderTexture target;
    readonly Transform[] actors = new Transform[2];
    readonly FightPose[] poses = new FightPose[2];
    int current = -1;
    bool staticPose;
    float started;

    public Texture Image => target;

    public DuelPreview()
    {
        stage = new GameObject("Menu - lutadores");
        stage.hideFlags = HideFlags.DontSave;
        stage.transform.position = Vector3.up * 3000f;
        target = new RenderTexture(800, 800, 24, RenderTextureFormat.ARGB32) {
            name = "Menu - retrato", antiAliasing = 2
        };
        lens = new GameObject("Menu - câmera").AddComponent<Camera>();
        lens.transform.SetParent(stage.transform, false);
        lens.transform.localPosition = new Vector3(0, 1.03f, 4.3f);
        lens.transform.localRotation = Quaternion.Euler(0, 180, 0);
        lens.orthographic = true;
        lens.orthographicSize = 1.16f;
        lens.nearClipPlane = .15f;
        lens.farClipPlane = 8;
        lens.cullingMask = 1 << PreviewLayer;
        lens.clearFlags = CameraClearFlags.SolidColor;
        lens.backgroundColor = Color.clear;
        lens.allowHDR = false;
        #if !UNITY_6000_7_OR_NEWER
        lens.useOcclusionCulling = false;
        #endif
        lens.targetTexture = target;
        LightAt(new Vector3(2, 2.8f, 2), new Color(1,.91f,.78f), 6);
        LightAt(new Vector3(-1, 2, -1), new Color(.38f,.77f,1), 8);
    }

    void LightAt(Vector3 position, Color color, float intensity)
    {
        var light = new GameObject("Menu - luz").AddComponent<Light>();
        light.transform.SetParent(stage.transform, false);
        light.transform.localPosition = position;
        light.type = LightType.Point;
        light.cullingMask = 1 << PreviewLayer;
        light.color = color;
        light.intensity = intensity;
        light.range = 6;
    }

    public void Show(bool lyra, bool motion, Transform sceneKael)
    {
        stage.SetActive(true);
        int next = lyra ? 1 : 0;
        bool changed = current != next;
        if (changed) {
            if (current >= 0 && actors[current]) actors[current].gameObject.SetActive(false);
            current = next;
            started = Time.unscaledTime;
            if (!actors[next]) {
                var source = !lyra && sceneKael ? sceneKael.gameObject : Resources.Load<GameObject>(lyra ? "Heroes/Vinho" : "Heroes/Azul");
                if (!source) { current = -1; return; }
                Transform actor = Object.Instantiate(source, stage.transform, false).transform;
                actor.name = lyra ? "Lyra Voss" : "Kael Arden";
                actor.localPosition = Vector3.zero;
                actor.localRotation = Quaternion.identity;
                foreach (var node in actor.GetComponentsInChildren<Transform>(true))
                    node.gameObject.layer = PreviewLayer;
                actors[next] = actor;
                poses[next] = new FightPose(actor);
            }
            actors[next].gameObject.SetActive(true);
        }
        if (!actors[next] || (!motion && !changed && staticPose)) return;
        staticPose = !motion;
        float age = motion ? Time.unscaledTime - started : 1;
        float turn = Mathf.Pow(Mathf.Max(0, 1-age/.45f), 3);
        actors[next].localRotation = Quaternion.Euler(0, 22 + 40*turn + 3*Mathf.Sin(age), 0);
        poses[next].Apply("idle", age, changed || !motion ? 1 : Time.unscaledDeltaTime);
    }

    public void Hide()
    {
        if (!stage.activeSelf) return;
        stage.SetActive(false);
        current = -1;
        foreach (var actor in actors) if (actor) actor.gameObject.SetActive(false);
    }

    public void Dispose()
    {
        if (lens) lens.targetTexture = null;
        if (target) { target.Release(); Object.Destroy(target); }
        if (stage) Object.Destroy(stage);
    }
}
