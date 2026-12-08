using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// '논틀밭틀' + '고샅' 행성 (v7)
///  - 표면 : 구불구불 이어지는 산봉우리 같은 굴곡 (흙 갈색)
///  - 솟은 땅·밭 : 곳곳에 크게 솟은 둥근 덩어리. 밭에는 고랑 결, 초록을 살짝 섞을 수 있음
///  - 좁은 길 : 솟은 땅·밭 둘레를 두르는 밭두렁 길 + 그 사이를 구불구불 지나는 좁은 흙길
///  모양은 이 컴포넌트에서, 색과 질감은 머티리얼(NonteulGosatSurface) Inspector에서 조절합니다.
/// </summary>
[ExecuteAlways]
[DisallowMultipleComponent]
public class NonteulGosatPlanet : MonoBehaviour
{
    [Header("기본")]
    public Material surfaceMaterial;
    [Range(0.1f, 50f)] public float radius = 1f;
    [Tooltip("7 = 약 16만 정점(매끈). 느리면 6")]
    [Range(5, 7)] public int subdivisions = 7;
    [Tooltip("숫자를 바꾸면 배치가 달라져요")]
    public int seed = 7;
    [Tooltip("전체 윤곽이 울퉁불퉁한 정도")]
    [Range(0f, 0.1f)] public float outlineLumpiness = 0.03f;

    [Header("산봉우리처럼 구불거리는 표면")]
    [Range(0f, 0.15f)] public float mountainHeight = 0.06f;
    [Tooltip("높을수록 능선이 촘촘")]
    [Range(0.5f, 6f)] public float mountainScale = 2.2f;
    [Tooltip("높을수록 봉우리가 뾰족")]
    [Range(1f, 5f)] public float mountainSharpness = 3f;
    [Tooltip("능선이 구불구불한 정도")]
    [Range(0f, 1.5f)] public float winding = 0.6f;

    [Header("크게 솟은 땅·밭")]
    [Tooltip("솟은 덩어리 양")]
    [Range(0f, 1f)] public float plotAmount = 0.32f;
    [Tooltip("높을수록 덩어리가 작고 많음")]
    [Range(0.5f, 5f)] public float plotScale = 1.9f;
    [Range(0f, 0.12f)] public float plotHeight = 0.045f;
    [Tooltip("덩어리 가장자리 경사 (작을수록 뚝 떨어짐)")]
    [Range(0.005f, 0.1f)] public float plotEdgeSoftness = 0.02f;
    [Tooltip("덩어리 윗면이 평평한 정도")]
    [Range(0f, 1f)] public float plotFlatness = 0.75f;
    [Tooltip("솟은 덩어리 중 밭(고랑 있음)의 비율")]
    [Range(0f, 1f)] public float fieldRatio = 0.5f;

    [Header("좁은 길 (고샅 · 밭두렁 길)")]
    [Tooltip("높을수록 길이 많고 촘촘")]
    [Range(0.5f, 5f)] public float pathScale = 1.6f;
    [Tooltip("길 폭")]
    [Range(0.003f, 0.06f)] public float pathWidth = 0.014f;
    [Range(0f, 0.04f)] public float pathDepth = 0.012f;
    [Tooltip("솟은 땅·밭 둘레를 두르는 밭두렁 길")]
    public bool ringPath = true;
    [Tooltip("밭두렁 길이 덩어리에서 떨어진 거리")]
    [Range(0.005f, 0.15f)] public float ringGap = 0.035f;

    [Header("움직임")]
    public bool spin = true;
    public Vector3 spinAxis = new Vector3(0.1f, 1f, 0f);
    public float spinSpeed = 5f;

    [Header("기타")]
    public bool addCollider = true;

    const string ChildName = "__NonteulGosatMesh";
    GameObject _child;
    Mesh _mesh;
    MeshRenderer _renderer;
    Material _fallbackMat;
    MaterialPropertyBlock _mpb;
    int _builtHash;
    int[] _perm;

    void OnEnable()  { Generate(); }
    void OnDisable() { Cleanup(); }

    void Update()
    {
        if (_child == null || _mesh == null || GeoHash() != _builtHash) Generate();
        ApplyPathParams();
        if (spin && Application.isPlaying && _child != null)
            _child.transform.Rotate(spinAxis.normalized, spinSpeed * Time.deltaTime, Space.Self);
    }

    int GeoHash()
    {
        var h = new System.HashCode();
        h.Add(surfaceMaterial); h.Add(radius); h.Add(subdivisions); h.Add(seed); h.Add(outlineLumpiness);
        h.Add(mountainHeight); h.Add(mountainScale); h.Add(mountainSharpness); h.Add(winding);
        h.Add(plotAmount); h.Add(plotScale); h.Add(plotHeight); h.Add(plotEdgeSoftness); h.Add(plotFlatness); h.Add(fieldRatio);
        h.Add(pathScale); h.Add(pathWidth); h.Add(pathDepth); h.Add(ringPath); h.Add(ringGap); h.Add(addCollider);
        return h.ToHashCode();
    }

    [ContextMenu("행성 다시 만들기")]
    public void Generate()
    {
        Cleanup();
        _builtHash = GeoHash();
        InitNoise(seed);

        var dirs = new List<Vector3>();
        var tris = new List<int>();
        BuildIcosphere(subdivisions, dirs, tris);

        int V = dirs.Count;
        var verts = new Vector3[V];
        var uv0 = new List<Vector4>(V);   // x 솟은 덩어리, y 밭 여부, z 길 노이즈(원본), w 능선
        var uv1 = new List<Vector4>(V);   // xyz 밭고랑 방향, w 밭두렁 길 거리(원본)

        float t = 0.25f - 0.5f * plotAmount;   // 덩어리 문턱값

        for (int i = 0; i < V; i++)
        {
            Vector3 d = dirs[i];
            Vector3 warp = new Vector3(Fbm(d * 1.5f + O(1), 3), Fbm(d * 1.5f + O(2), 3), Fbm(d * 1.5f + O(3), 3)) * winding;

            // 1) 산봉우리처럼 구불거리는 능선
            float rn = Fbm(d * mountainScale + warp + O(4), 3);
            float ridge = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(rn) * 2f), mountainSharpness);
            float h = mountainHeight * (ridge - 0.35f);

            // 2) 크게 솟은 땅·밭
            float pv = Fbm(d * plotScale + warp * 0.7f + O(5), 3);
            float plot = Smooth(t, t + plotEdgeSoftness, pv);
            float top = h * (1f - plotFlatness) + plotHeight;
            h = Mathf.Lerp(h, top, plot);
            float fsel = Fbm(d * plotScale * 0.7f + O(6), 2);
            float field = Smooth(-0.03f, 0.03f, fsel + (fieldRatio - 0.5f) * 0.5f);

            // 3) 좁은 길: 구불구불한 흙길 + 덩어리 둘레 밭두렁 길
            float n2 = Fbm(d * pathScale + warp + O(7), 3);
            float ringD = pv - (t - ringGap);
            float path = 1f - Smooth(pathWidth * 0.6f, pathWidth, Mathf.Abs(n2));
            float ring = ringPath ? 1f - Smooth(pathWidth * 0.6f, pathWidth, Mathf.Abs(ringD)) : 0f;
            float pathM = Mathf.Max(path, ring) * (1f - plot);
            h -= pathDepth * pathM;

            // 4) 전체 윤곽
            float lump = Mathf.PerlinNoise(d.x * 2.1f + 11f, d.y * 2.1f + 7f)
                       + Mathf.PerlinNoise(d.y * 2.1f + 31f, d.z * 2.1f + 3f)
                       + Mathf.PerlinNoise(d.z * 2.1f + 17f, d.x * 2.1f + 23f) - 1.5f;
            h += outlineLumpiness * lump;

            // 밭고랑 방향 (덩어리마다 자연스럽게 달라짐)
            Vector3 fd = new Vector3(Fbm(d + O(8), 2), Fbm(d + O(9), 2), Fbm(d + O(10), 2));
            fd -= d * Vector3.Dot(fd, d);
            fd = fd.sqrMagnitude > 1e-8f ? fd.normalized : Vector3.Cross(d, Vector3.up).normalized;

            verts[i] = d * radius * (1f + h);
            uv0.Add(new Vector4(plot, field, n2, ridge));
            uv1.Add(new Vector4(fd.x, fd.y, fd.z, ringD));
        }

        _mesh = new Mesh { name = "NonteulGosatPlanet", hideFlags = HideFlags.DontSave, indexFormat = IndexFormat.UInt32 };
        _mesh.vertices = verts;
        _mesh.SetUVs(0, uv0);
        _mesh.SetUVs(1, uv1);
        _mesh.SetTriangles(tris, 0);
        _mesh.RecalculateNormals();
        _mesh.RecalculateBounds();

        _child = new GameObject(ChildName) { hideFlags = HideFlags.DontSave };
        _child.transform.SetParent(transform, false);
        _child.AddComponent<MeshFilter>().sharedMesh = _mesh;
        _renderer = _child.AddComponent<MeshRenderer>();
        _renderer.sharedMaterial = GetMaterial();
        _renderer.shadowCastingMode = ShadowCastingMode.Off;
        if (addCollider) _child.AddComponent<SphereCollider>().radius = radius;
        ApplyPathParams();
    }

    // 길 폭은 모양과 같이 움직여야 해서 스크립트가 셰이더에 넘겨줌
    void ApplyPathParams()
    {
        if (_renderer == null) return;
        if (_mpb == null) _mpb = new MaterialPropertyBlock();
        _renderer.GetPropertyBlock(_mpb);
        _mpb.SetFloat("_GeoPathWidth", pathWidth);
        _mpb.SetFloat("_GeoRingOn", ringPath ? 1f : 0f);
        _renderer.SetPropertyBlock(_mpb);
    }

    Material GetMaterial()
    {
        if (surfaceMaterial != null) return surfaceMaterial;
        if (_fallbackMat == null)
        {
            var sh = Shader.Find("ByeolMalsseum/NonteulGosatSurface");
            if (sh == null) { Debug.LogWarning("[NonteulGosatPlanet] NonteulGosatSurface.shader를 찾을 수 없어요."); return null; }
            _fallbackMat = new Material(sh) { hideFlags = HideFlags.DontSave };
        }
        return _fallbackMat;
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

    // ───────── 노이즈 ─────────
    static Vector3 O(int k) => new Vector3(13.7f * k, -7.1f * k + 3f, 5.3f * k - 11f);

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
