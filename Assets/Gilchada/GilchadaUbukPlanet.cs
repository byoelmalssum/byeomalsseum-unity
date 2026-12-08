using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// '길차다' + '우북하다' 행성 (v2)
///  - 길차다 : 풀이 아주 무성하고 길게 자람  → 덤불(Tuft)로 뭉쳐 자라는 길고 헝클어진 풀
///  - 우북하다 : 풀·털이 촘촘하게 수북함     → 두꺼운 가닥 수십 겹, 거친 질감
///  - 디자인의 갈색 선 → 표면을 기어가는 진짜 나무뿌리 (볼록한 단면 + 나무껍질 결 + 잔뿌리)
///
/// 사용법: 빈 GameObject에 붙이고 Fur Material에 'ByeolMalsseum/GilchadaFur' 머티리얼 연결 (URP)
/// </summary>
[ExecuteAlways]
[DisallowMultipleComponent]
public class GilchadaUbukPlanet : MonoBehaviour
{
    [Header("기본 형태 (3D 구)")]
    [Range(0.1f, 50f)] public float radius = 1f;
    [Range(2, 6)] public int subdivisions = 5;
    [Range(0f, 0.2f)] public float lumpiness = 0.07f;
    [Range(0.5f, 4f)] public float lumpScale = 1.5f;
    public int seed = 7;

    [Header("풀 — 우북하다 · 길차다")]
    public Material furMaterial;
    [Tooltip("겹 수. 많을수록 촘촘(무거워짐)")]
    [Range(8, 72)] public int shellCount = 48;
    [Tooltip("반지름 대비 풀 길이")]
    [Range(0f, 0.6f)] public float furLength = 0.28f;
    [Tooltip("가닥 밀도. 낮을수록 굵고 거칠어짐")]
    [Range(40f, 600f)] public float strandDensity = 150f;
    [Range(0.1f, 1f)] public float strandThickness = 0.8f;
    [Tooltip("덤불 덩어리 크기(낮을수록 큰 덤불)")]
    [Range(5f, 120f)] public float clumpDensity = 34f;
    [Tooltip("덤불로 뭉치는 정도 — 우거진 느낌")]
    [Range(0f, 1f)] public float clumpStrength = 0.8f;
    [Tooltip("풀이 제멋대로 눕고 헝클어진 정도")]
    [Range(0f, 1.5f)] public float messiness = 0.75f;
    [Range(0f, 1f)] public float droop = 0.2f;
    [Range(0f, 1f)] public float windStrength = 0.12f;
    [Range(0f, 5f)] public float windSpeed = 1f;

    [Header("나무뿌리")]
    [Tooltip("뿌리가 드러나는 영역 비율")]
    [Range(0f, 1f)] public float rootAmount = 0.6f;
    [Tooltip("뿌리 무늬 크기(높을수록 뿌리가 촘촘)")]
    [Range(1f, 10f)] public float rootScale = 3.2f;
    [Tooltip("뿌리가 구불구불한 정도")]
    [Range(0f, 2f)] public float rootWarp = 1.1f;
    [Range(0.01f, 0.3f)] public float rootWidth = 0.09f;
    [Tooltip("반지름 대비 뿌리 두께(높이)")]
    [Range(0f, 0.15f)] public float rootHeight = 0.05f;
    public Color rootColor     = new Color(0.40f, 0.29f, 0.24f);
    public Color rootDarkColor = new Color(0.15f, 0.10f, 0.08f);

    [Header("색 — 디자인 그림에서 뽑은 팔레트")]
    public Color brightGreen = new Color(0.40f, 0.66f, 0.22f);
    public Color midGreen    = new Color(0.27f, 0.53f, 0.13f);
    public Color deepGreen   = new Color(0.12f, 0.35f, 0.07f);
    public Color soilBrown   = new Color(0.31f, 0.23f, 0.21f);
    [Range(0f, 1f)] public float brownAmount = 0.25f;
    public Color speckleColor = new Color(0.93f, 0.95f, 0.90f);
    [Tooltip("하얀 점박이 가닥 비율")]
    [Range(0f, 0.6f)] public float speckleAmount = 0.22f;
    [Tooltip("마른 갈색 가닥 비율")]
    [Range(0f, 0.4f)] public float deadStrandAmount = 0.08f;
    [Tooltip("가닥마다 밝기·색 차이 — 거친 느낌")]
    [Range(0f, 1f)] public float roughness = 0.85f;
    [Range(0f, 1f)] public float tipLighten = 0.15f;
    [Tooltip("풀 사이 그늘 깊이")]
    [Range(0f, 1f)] public float grassShadow = 0.8f;
    [Range(0f, 1.5f)] public float ambientStrength = 0.6f;
    public Color rimColor = new Color(0.55f, 0.75f, 0.40f);
    [Range(0f, 2f)] public float rimStrength = 0.12f;

    [Header("움직임")]
    public bool spin = true;
    public Vector3 spinAxis = new Vector3(0.15f, 1f, 0f);
    public float spinSpeed = 6f;

    [Header("기타")]
    public bool addCollider = true;

    const string ChildName = "__GilchadaPlanetMesh";
    GameObject _child;
    Mesh _mesh;
    MeshRenderer _renderer;
    Material _fallbackMat;
    MaterialPropertyBlock _mpb;
    bool _dirty;
    int[] _perm;

    void OnEnable()  { Generate(); }
    void OnDisable() { Cleanup(); }
    void OnValidate() { _dirty = true; }

    void Update()
    {
        if (_dirty || _child == null || _mesh == null) { _dirty = false; Generate(); }
        ApplyMaterialParams();
        if (spin && Application.isPlaying && _child != null)
            _child.transform.Rotate(spinAxis.normalized, spinSpeed * Time.deltaTime, Space.Self);
    }

    [ContextMenu("행성 다시 만들기")]
    public void Generate()
    {
        Cleanup();
        InitNoise(seed);

        var dirs = new List<Vector3>();
        var tris = new List<int>();
        BuildIcosphere(subdivisions, dirs, tris);

        int V = dirs.Count;
        var basePos  = new Vector3[V];
        var baseCol  = new Color[V];
        var baseData = new Vector4[V];   // (껍질높이, 점박이영역, 뿌리영역, 흙영역)
        var flow     = new Vector3[V];   // 풀이 눕는 방향
        var rootQ    = new Vector4[V];   // 뿌리 좌표(xyz) + 두께 변화(w)

        bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
        Vector3 O(int k) => new Vector3(13.7f * k, -7.1f * k + 3f, 5.3f * k - 11f);

        for (int i = 0; i < V; i++)
        {
            Vector3 d = dirs[i];

            float lump = Fbm(d * lumpScale + O(1), 4);
            basePos[i] = d * radius * (1f + lumpiness * lump * 1.6f);

            // 초록 3톤 + 진한 초록 결
            float g = Mathf.Clamp01(Fbm(d * 2.6f + O(2), 5) * 1.7f + 0.5f);
            Color green = g < 0.5f ? Color.Lerp(deepGreen, midGreen, g * 2f)
                                   : Color.Lerp(midGreen, brightGreen, (g - 0.5f) * 2f);
            float streak = Fbm(new Vector3(d.x * 6f, d.y * 2f, d.z * 6f) + O(6), 4);
            green = Color.Lerp(green, deepGreen, Smooth(0.12f, 0.32f, streak) * 0.7f);

            // 흙갈색 영역 (움푹한 곳)
            float b = Fbm(d * 3.1f + O(3), 5) * 1.5f + 0.5f - lump * 0.9f;
            float th = 1f - brownAmount;
            float soilT = Smooth(th - 0.06f, th + 0.06f, b);
            Color c = Color.Lerp(green, soilBrown, soilT);

            // 풀 길이 마스크: 무성한 곳은 더 길게
            float lush = Mathf.Clamp01(Fbm(d * 1.8f + O(7), 3) * 1.6f + 0.5f);
            float furMask = Mathf.Lerp(Mathf.Lerp(0.65f, 1f, lush), 0.45f, soilT);

            Color outC = linear ? c.linear : c;     // ★ 색이 옅게 뜨던 원인 수정
            outC.a = furMask;
            baseCol[i] = outC;

            float speckR = Mathf.Clamp01(Fbm(d * 4.5f + O(4), 4) * 1.8f + 0.5f);
            float rr = Fbm(d * 1.4f + O(5), 3) * 1.6f + 0.5f;
            float rt = 1f - rootAmount;
            float rootR = Smooth(rt - 0.12f, rt + 0.12f, rr);
            baseData[i] = new Vector4(0f, speckR, rootR, soilT);

            Vector3 fv = new Vector3(Fbm(d * 2.2f + O(8), 3), Fbm(d * 2.2f + O(9), 3), Fbm(d * 2.2f + O(10), 3));
            fv -= d * Vector3.Dot(fv, d);
            flow[i] = fv * 2.2f;

            Vector3 w = new Vector3(Fbm(d * 1.2f + O(11), 3), Fbm(d * 1.2f + O(12), 3), Fbm(d * 1.2f + O(13), 3));
            Vector3 q = d * rootScale + w * rootWarp;
            float widthVar = Mathf.Lerp(0.45f, 1.3f, Mathf.Clamp01(Fbm(d * 1.6f + O(14), 3) * 1.6f + 0.5f));
            rootQ[i] = new Vector4(q.x, q.y, q.z, widthVar);
        }

        var core = new Mesh { hideFlags = HideFlags.HideAndDontSave };
        core.SetVertices(basePos);
        core.SetTriangles(tris, 0);
        core.RecalculateNormals();
        Vector3[] baseNrm = core.normals;
        DestroySafe(core);

        int S = shellCount, T = tris.Count, N = V * (S + 1);
        var pos = new Vector3[N]; var nrm = new Vector3[N]; var col = new Color[N];
        var uv1 = new Vector4[N]; var uv2 = new Vector3[N]; var uv3 = new Vector4[N];
        var idx = new int[T * (S + 1)];

        for (int s = 0; s <= S; s++)
        {
            float h = s / (float)S;
            int vo = s * V, to = s * T;
            for (int i = 0; i < V; i++)
            {
                pos[vo + i] = basePos[i];
                nrm[vo + i] = baseNrm[i];
                col[vo + i] = baseCol[i];
                Vector4 bd = baseData[i]; bd.x = h;
                uv1[vo + i] = bd;
                uv2[vo + i] = flow[i];
                uv3[vo + i] = rootQ[i];
            }
            for (int t = 0; t < T; t++) idx[to + t] = tris[t] + vo;
        }

        _mesh = new Mesh { name = "GilchadaUbukPlanet", hideFlags = HideFlags.DontSave };
        _mesh.indexFormat = IndexFormat.UInt32;
        _mesh.SetVertices(pos);
        _mesh.SetNormals(nrm);
        _mesh.SetColors(col);
        _mesh.SetUVs(1, uv1);
        _mesh.SetUVs(2, uv2);
        _mesh.SetUVs(3, uv3);
        _mesh.SetIndices(idx, MeshTopology.Triangles, 0);
        float ext = radius * (1f + lumpiness * 1.2f) + furLength * radius * 3f;
        _mesh.bounds = new Bounds(Vector3.zero, Vector3.one * ext * 2f);

        _child = new GameObject(ChildName) { hideFlags = HideFlags.DontSave };
        _child.transform.SetParent(transform, false);
        _child.AddComponent<MeshFilter>().sharedMesh = _mesh;
        _renderer = _child.AddComponent<MeshRenderer>();
        _renderer.sharedMaterial = GetMaterial();
        _renderer.shadowCastingMode = ShadowCastingMode.Off;

        if (addCollider)
        {
            var sc = _child.AddComponent<SphereCollider>();
            sc.radius = radius * (1f + furLength * 0.5f);
        }
        ApplyMaterialParams();
    }

    Material GetMaterial()
    {
        if (furMaterial != null) return furMaterial;
        if (_fallbackMat == null)
        {
            var sh = Shader.Find("ByeolMalsseum/GilchadaFur");
            if (sh == null) { Debug.LogWarning("[GilchadaUbukPlanet] GilchadaFur.shader를 찾을 수 없어요."); return null; }
            _fallbackMat = new Material(sh) { hideFlags = HideFlags.DontSave };
        }
        return _fallbackMat;
    }

    void ApplyMaterialParams()
    {
        if (_renderer == null) return;
        if (_mpb == null) _mpb = new MaterialPropertyBlock();
        _renderer.GetPropertyBlock(_mpb);
        _mpb.SetFloat("_FurLength", furLength * radius);
        _mpb.SetFloat("_StrandDensity", strandDensity);
        _mpb.SetFloat("_Thickness", strandThickness);
        _mpb.SetFloat("_ClumpDensity", clumpDensity);
        _mpb.SetFloat("_ClumpStrength", clumpStrength);
        _mpb.SetFloat("_Messiness", messiness);
        _mpb.SetFloat("_Droop", droop);
        _mpb.SetFloat("_WindStrength", windStrength);
        _mpb.SetFloat("_WindSpeed", windSpeed);
        _mpb.SetFloat("_RootWidth", rootWidth);
        _mpb.SetFloat("_RootHeight", rootHeight * radius);
        _mpb.SetColor("_RootColor", rootColor);
        _mpb.SetColor("_RootDarkColor", rootDarkColor);
        _mpb.SetColor("_SoilColor", soilBrown);
        _mpb.SetColor("_SpeckleColor", speckleColor);
        _mpb.SetFloat("_SpeckleAmount", speckleAmount);
        _mpb.SetFloat("_DeadAmount", deadStrandAmount);
        _mpb.SetFloat("_Roughness", roughness);
        _mpb.SetFloat("_TipLighten", tipLighten);
        _mpb.SetFloat("_RootDarkness", grassShadow);
        _mpb.SetFloat("_AmbientStrength", ambientStrength);
        _mpb.SetColor("_RimColor", rimColor);
        _mpb.SetFloat("_RimStrength", rimStrength);
        _renderer.SetPropertyBlock(_mpb);
    }

    void Cleanup()
    {
        if (_child != null) DestroySafe(_child);
        if (_mesh != null) DestroySafe(_mesh);
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            var c = transform.GetChild(i);
            if (c.name == ChildName) DestroySafe(c.gameObject);
        }
        _child = null; _mesh = null; _renderer = null;
    }

    static void DestroySafe(Object o)
    {
        if (o == null) return;
        if (Application.isPlaying) Destroy(o); else DestroyImmediate(o);
    }

    // ───────── 아이코스피어 ─────────
    static void BuildIcosphere(int sub, List<Vector3> v, List<int> tris)
    {
        float t = (1f + Mathf.Sqrt(5f)) * 0.5f;
        Vector3[] init =
        {
            new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
            new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
            new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1)
        };
        foreach (var p in init) v.Add(p.normalized);
        tris.AddRange(new[]
        {
            0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
            3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1
        });
        var cache = new Dictionary<long, int>();
        for (int s = 0; s < sub; s++)
        {
            var nt = new List<int>(tris.Count * 4);
            for (int i = 0; i < tris.Count; i += 3)
            {
                int a = tris[i], b = tris[i + 1], c = tris[i + 2];
                int ab = Mid(a, b, v, cache), bc = Mid(b, c, v, cache), ca = Mid(c, a, v, cache);
                nt.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
            }
            tris.Clear(); tris.AddRange(nt);
        }
        for (int i = 0; i < tris.Count; i += 3)
        {
            Vector3 a = v[tris[i]], b = v[tris[i + 1]], c = v[tris[i + 2]];
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), a + b + c) < 0f)
            { int tmp = tris[i + 1]; tris[i + 1] = tris[i + 2]; tris[i + 2] = tmp; }
        }
    }

    static int Mid(int a, int b, List<Vector3> v, Dictionary<long, int> cache)
    {
        long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
        if (cache.TryGetValue(key, out int id)) return id;
        v.Add(((v[a] + v[b]) * 0.5f).normalized);
        id = v.Count - 1; cache[key] = id;
        return id;
    }

    // ───────── 3D 노이즈 ─────────
    void InitNoise(int s)
    {
        var rng = new System.Random(s);
        var p = new int[256];
        for (int i = 0; i < 256; i++) p[i] = i;
        for (int i = 255; i > 0; i--) { int j = rng.Next(i + 1); (p[i], p[j]) = (p[j], p[i]); }
        _perm = new int[512];
        for (int i = 0; i < 512; i++) _perm[i] = p[i & 255];
    }

    float Fbm(Vector3 p, int oct)
    {
        float sum = 0f, amp = 0.5f, f = 1f;
        for (int i = 0; i < oct; i++) { sum += amp * Perlin(p * f); f *= 2.03f; amp *= 0.5f; }
        return sum;
    }

    float Perlin(Vector3 p)
    {
        int X = Mathf.FloorToInt(p.x) & 255, Y = Mathf.FloorToInt(p.y) & 255, Z = Mathf.FloorToInt(p.z) & 255;
        float x = p.x - Mathf.Floor(p.x), y = p.y - Mathf.Floor(p.y), z = p.z - Mathf.Floor(p.z);
        float u = Fade(x), w = Fade(y), q = Fade(z);
        int A = _perm[X] + Y, AA = _perm[A] + Z, AB = _perm[A + 1] + Z;
        int B = _perm[X + 1] + Y, BA = _perm[B] + Z, BB = _perm[B + 1] + Z;
        return Mathf.Lerp(
            Mathf.Lerp(Mathf.Lerp(Grad(_perm[AA], x, y, z), Grad(_perm[BA], x - 1, y, z), u),
                       Mathf.Lerp(Grad(_perm[AB], x, y - 1, z), Grad(_perm[BB], x - 1, y - 1, z), u), w),
            Mathf.Lerp(Mathf.Lerp(Grad(_perm[AA + 1], x, y, z - 1), Grad(_perm[BA + 1], x - 1, y, z - 1), u),
                       Mathf.Lerp(Grad(_perm[AB + 1], x, y - 1, z - 1), Grad(_perm[BB + 1], x - 1, y - 1, z - 1), u), w),
            q);
    }

    static float Fade(float t) => t * t * t * (t * (t * 6f - 15f) + 10f);

    static float Grad(int h, float x, float y, float z)
    {
        h &= 15;
        float u = h < 8 ? x : y;
        float v = h < 4 ? y : (h == 12 || h == 14 ? x : z);
        return ((h & 1) == 0 ? u : -u) + ((h & 2) == 0 ? v : -v);
    }

    static float Smooth(float e0, float e1, float x)
    {
        float t = Mathf.Clamp01((x - e0) / (e1 - e0));
        return t * t * (3f - 2f * t);
    }
}
