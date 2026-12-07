using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 《枕溪静待风来》玩法皮肤：把货架上的商品换成「溪畔纸舟 + 风灯 + 柳叶」。
/// 沿用 FlowerWaresSkin 的类名与公开方法，场景/BoardGenerator 的调用点无需改动。
/// 三个低模合并成一个 Mesh、三个子材质，每个商品仍只占 1 个 Renderer。
/// 资源加载失败会自动回退原商品模型。
/// </summary>
public static class FlowerWaresSkin
{
    /// <summary>总开关，设为 false 即恢复原来的商品</summary>
    public static bool Enabled = true;

    // 风灯颜色（同关按商品顺序分配，保证 6 种商品颜色不撞）
    static readonly Color[] LanternColors =
    {
        new Color(0.180f, 0.640f, 0.590f), // 青玉
        new Color(0.330f, 0.690f, 0.780f), // 雾蓝
        new Color(0.960f, 0.790f, 0.400f), // 暖金
        new Color(0.980f, 0.950f, 0.880f), // 米白
        new Color(0.520f, 0.560f, 0.800f), // 远山紫
        new Color(0.870f, 0.550f, 0.480f), // 夕照
        new Color(0.310f, 0.510f, 0.640f), // 深溪蓝
        new Color(0.590f, 0.780f, 0.570f), // 竹青
        new Color(0.950f, 0.680f, 0.490f), // 杏黄
        new Color(0.720f, 0.790f, 0.840f), // 月白
        new Color(0.420f, 0.610f, 0.510f), // 松绿
        new Color(0.880f, 0.750f, 0.620f), // 茶褐
    };

    static readonly Color HullColor = new Color(0.930f, 0.860f, 0.720f, 1f);
    static readonly Color LeafColor = new Color(0.240f, 0.520f, 0.420f, 1f);

    const string ModelName = "StreamRelicModel";

    static Mesh shipMesh, lampMesh, leafMesh, relicMesh;
    static Shader shadedShader;
    static Texture2D whiteTex;
    static bool loadTried, buildTried;

    static readonly Dictionary<int, int> idStyle = new Dictionary<int, int>();

    /// <summary>加载本关商品 ID，按顺序分配风灯颜色并预热网格</summary>
    public static void RegisterProductSet(int[] productIds)
    {
        idStyle.Clear();
        if (productIds != null)
        {
            for (int i = 0; i < productIds.Length; i++)
                idStyle[productIds[i]] = i % LanternColors.Length;
        }
        if (Enabled) GetRelicMesh();
    }

    /// <summary>在 WaresController.InitWares 之后调用，把商品换成纸舟风灯</summary>
    public static void Apply(WaresController wares, Material sourceMaterial)
    {
        if (!Enabled || wares == null) return;

        Mesh mesh = GetRelicMesh();
        if (mesh == null) return;

        int style = GetStyle(wares.waresID);

        for (int i = 0; i < wares.transform.childCount; i++)
        {
            Transform child = wares.transform.GetChild(i);
            if (child.name == ModelName) continue;
            child.gameObject.SetActive(false);
        }

        GameObject model = new GameObject(ModelName);
        model.transform.SetParent(wares.transform, false);
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;
        model.transform.localScale = Vector3.one;

        MeshFilter filter = model.AddComponent<MeshFilter>();
        filter.sharedMesh = mesh;

        MeshRenderer renderer = model.AddComponent<MeshRenderer>();
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;

        Shader shader = shadedShader;
        if (shader == null && sourceMaterial != null) shader = sourceMaterial.shader;
        if (shader == null) shader = Shader.Find("Unlit/Color");

        Material[] mats =
        {
            CreateMaterial(shader, HullColor),
            CreateMaterial(shader, LanternColors[style]),
            CreateMaterial(shader, LeafColor),
        };
        renderer.sharedMaterials = mats;
        wares.meshRenderer = renderer;
        wares.material = mats;
    }

    // ------------------------------------------------------------------ 构建

    static Mesh GetRelicMesh()
    {
        if (relicMesh != null) return relicMesh;
        if (buildTried) return relicMesh;
        buildTried = true;

        LoadAssets();
        if (shipMesh == null || lampMesh == null)
        {
            Debug.LogWarning("[FlowerWaresSkin] 纸舟/风灯模型加载失败，继续使用原商品模型");
            Enabled = false;
            return null;
        }

        GameObject root = new GameObject("StreamRelicBuild");
        root.transform.position = Vector3.zero;
        root.transform.rotation = Quaternion.identity;
        root.transform.localScale = Vector3.one;

        var hull = new List<CombineInstance>();
        var lantern = new List<CombineInstance>();
        var leaves = new List<CombineInstance>();

        // 纸舟：底部对齐 y = 0，横向居中
        AddNormalized(root, shipMesh, new Vector3(1.18f, 0.42f, 0.52f),
            new Vector3(0f, 0.21f, 0f), Quaternion.identity, hull);

        // 风灯：坐在舟中，稍高于舟沿
        AddNormalized(root, lampMesh, new Vector3(0.50f, 0.72f, 0.50f),
            new Vector3(0f, 0.74f, 0f), Quaternion.Euler(0f, 20f, 0f), lantern);

        // 两片柳叶从舟两侧斜伸
        if (leafMesh != null)
        {
            for (int i = 0; i < 2; i++)
            {
                float sign = i == 0 ? 1f : -1f;
                AddUniform(root, leafMesh, 0.62f,
                    new Vector3(sign * 0.52f, 0.40f, 0f),
                    Quaternion.Euler(0f, sign * 70f, sign * 22f), leaves);
            }
        }

        Mesh final = new Mesh();
        final.name = "StreamRelic";
        CombineInstance[] subs =
        {
            MergeGroup(hull),
            MergeGroup(lantern),
            MergeGroup(leaves),
        };
        final.CombineMeshes(subs, false, true);
        final.RecalculateBounds();
        relicMesh = final;

        DestroyTemp(root);
        return relicMesh;
    }

    static void AddPart(GameObject root, Mesh mesh, Vector3 pos, Quaternion rot, Vector3 scale,
        List<CombineInstance> group)
    {
        GameObject go = new GameObject("Part");
        go.transform.SetParent(root.transform, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = rot;
        go.transform.localScale = scale;
        group.Add(new CombineInstance { mesh = mesh, transform = go.transform.localToWorldMatrix });
    }

    static void AddNormalized(GameObject root, Mesh mesh, Vector3 targetSize, Vector3 center,
        Quaternion rot, List<CombineInstance> group)
    {
        Bounds b = mesh.bounds;
        Vector3 s = new Vector3(
            targetSize.x / Mathf.Max(0.0001f, b.size.x),
            targetSize.y / Mathf.Max(0.0001f, b.size.y),
            targetSize.z / Mathf.Max(0.0001f, b.size.z));
        Vector3 pos = center - new Vector3(b.center.x * s.x, b.center.y * s.y, b.center.z * s.z);
        AddPart(root, mesh, pos, rot, s, group);
    }

    static void AddUniform(GameObject root, Mesh mesh, float targetMaxSide, Vector3 center,
        Quaternion rot, List<CombineInstance> group)
    {
        Bounds b = mesh.bounds;
        float maxSide = Mathf.Max(0.0001f, Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z)));
        float s = targetMaxSide / maxSide;
        Vector3 pos = center - b.center * s;
        AddPart(root, mesh, pos, rot, Vector3.one * s, group);
    }

    static CombineInstance MergeGroup(List<CombineInstance> list)
    {
        Mesh m = new Mesh();
        if (list.Count > 0) m.CombineMeshes(list.ToArray(), true, true);
        return new CombineInstance { mesh = m, transform = Matrix4x4.identity };
    }

    // ------------------------------------------------------------------ 资源

    static void LoadAssets()
    {
        if (loadTried) return;
        loadTried = true;

        shipMesh = LoadMesh("Stream/ship");
        lampMesh = LoadMesh("Stream/lamp");
        leafMesh = LoadMesh("Stream/leaf");
        shadedShader = Resources.Load<Shader>("Shaders/WaresShaded");

        if (shipMesh != null) shipMesh.name = "StreamShip";
        if (lampMesh != null) lampMesh.name = "StreamLamp";
        if (leafMesh != null) leafMesh.name = "StreamLeaf";
    }

    static Mesh LoadMesh(string path)
    {
        GameObject prefab = Resources.Load<GameObject>(path);
        if (prefab == null) return null;
        MeshFilter filter = prefab.GetComponentInChildren<MeshFilter>(true);
        return filter != null ? filter.sharedMesh : null;
    }

    static Material CreateMaterial(Shader shader, Color color)
    {
        Material m = new Material(shader);
        if (m.HasProperty("_Color")) m.SetColor("_Color", color);
        if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", WhiteTexture());
        return m;
    }

    static Texture2D WhiteTexture()
    {
        if (whiteTex == null)
        {
            whiteTex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            whiteTex.name = "StreamWhite";
            whiteTex.SetPixel(0, 0, Color.white);
            whiteTex.Apply();
        }
        return whiteTex;
    }

    static int GetStyle(int waresID)
    {
        int style;
        if (idStyle.TryGetValue(waresID, out style)) return style;
        style = Mathf.Abs(waresID * 31 + 7) % LanternColors.Length;
        idStyle[waresID] = style;
        return style;
    }

    static void DestroyTemp(GameObject root)
    {
        if (Application.isPlaying) Object.Destroy(root);
        else Object.DestroyImmediate(root);
    }
}
