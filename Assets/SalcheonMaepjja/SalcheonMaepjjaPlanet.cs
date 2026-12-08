using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// '살천스럽다' + '맵짜다' 행성
///  - 살천스럽다 : 쌀쌀하고 매서움 → 매끈하게 얼어붙은 얼음 표면, 차가운 가장자리 빛
///  - 맵짜다     : 바람이 몹시 차고 독함 → 날카로운 얼음 바늘 서리 · 얼음 알갱이 질감, 몰려드는 어두운 구름
///  - 달 표면처럼 움푹 파인 곳 (얼음에 덮여 매끈하게)
///  - 색 : 검정 · 회색 · 청회색 · 탁한 하늘색 · 옅은 하늘색 (경계는 부드럽게, 무늬 부분만 살짝 또렷하게)
///
///  색 · 질감 · 모양 모두 이 컴포넌트 한 곳에서 조절합니다.
///  머티리얼은 비워두면 자동으로 만들어져요. (셰이더 2개: SalcheonIce, SalcheonCloud 필요, URP)
/// </summary>
[ExecuteAlways]
[DisallowMultipleComponent]
public class SalcheonMaepjjaPlanet : MonoBehaviour
{
    [Header("머티리얼 (비워두면 자동으로 만들어요)")]
    public Material iceMaterial;
    public Material cloudMaterial;

    [Header("행성 형태")]
    [Range(0.1f, 50f)] public float radius = 1f;
    [Tooltip("6 = 약 4만 정점 (분화구가 매끈)")]
    [Range(4, 7)] public int subdivisions = 6;
    [Tooltip("전체적으로 울퉁불퉁한 정도")]
    [Range(0f, 0.08f)] public float lumpiness = 0.015f;
    public int seed = 11;

    [Header("달 표면 — 움푹 파인 곳")]
    [Range(0, 80)] public int craterCount = 22;
    [Tooltip("가장 작은 구덩이 크기")]
    [Range(0.02f, 0.3f)] public float craterSizeMin = 0.06f;
    [Tooltip("가장 큰 구덩이 크기")]
    [Range(0.05f, 0.6f)] public float craterSizeMax = 0.3f;
    [Range(0f, 0.1f)] public float craterDepth = 0.03f;
    [Tooltip("구덩이 테두리가 솟은 정도")]
    [Range(0f, 0.03f)] public float craterRim = 0.007f;
    [Tooltip("얼음에 덮여 매끈한 정도")]
    [Range(0f, 1f)] public float craterSmoothness = 0.6f;

    [Header("매끈한 얼음 표면")]
    [Tooltip("높을수록 매끈하게 반짝임")]
    [Range(0f, 1f)] public float iceSmoothness = 0.88f;
    [Tooltip("반짝이는 하이라이트 세기")]
    [Range(0f, 2f)] public float iceSpecular = 0.9f;
    [Tooltip("주변이 비치는 반사 정도")]
    [Range(0f, 1f)] public float iceReflection = 0.45f;
    [Tooltip("얼음 속이 비쳐 보이는 깊이감")]
    [Range(0f, 1f)] public float iceDepth = 0.6f;
    [Tooltip("자잘한 서리 알갱이")]
    [Range(0f, 1f)] public float frost = 0.2f;

    [Header("날카로운 얼음 결정 질감 (서리 바늘 · 얼음 알갱이)")]
    [Tooltip("서리가 두껍게 앉은 영역 양 (나머지는 매끈한 맑은 얼음)")]
    [Range(0f, 1f)] public float frostCoverage = 0.6f;
    [Tooltip("서리 영역 경계를 또렷하게 잡는 정도")]
    [Range(0f, 1f)] public float frostEdge = 0.4f;
    [Tooltip("얼음 바늘 촘촘함 (높을수록 잘고 빽빽)")]
    [Range(4f, 60f)] public float needleDensity = 18f;
    [Tooltip("얼음 바늘 길이")]
    [Range(0.2f, 0.95f)] public float needleLength = 0.85f;
    [Tooltip("얼음 바늘 굵기")]
    [Range(0.005f, 0.15f)] public float needleThickness = 0.045f;
    [Tooltip("서리 하얀 정도")]
    [Range(0f, 1f)] public float frostWhiteness = 0.75f;
    [Tooltip("얼음 알갱이 양")]
    [Range(0f, 1f)] public float grainAmount = 0.5f;
    [Tooltip("얼음 알갱이 크기 (높을수록 잘게)")]
    [Range(10f, 200f)] public float grainScale = 70f;
    [Tooltip("결정 요철 (빛이 결정 따라 반짝이게)")]
    [Range(0f, 0.02f)] public float frostBump = 0.004f;
    [Tooltip("얼음 바늘 반짝임")]
    [Range(0f, 2f)] public float frostSparkle = 0.8f;
    public Color frostColor = new Color(0.86f, 0.91f, 0.98f);

    [Header("어두운 구름")]
    [Range(0f, 1f)] public float cloudAmount = 0.4f;
    [Tooltip("구름 진하기 (낮을수록 투명)")]
    [Range(0f, 1f)] public float cloudOpacity = 0.5f;
    [Tooltip("높을수록 구름이 작고 많음")]
    [Range(0.5f, 8f)] public float cloudScale = 2.5f;
    [Range(0.02f, 0.6f)] public float cloudSoftness = 0.3f;
    [Tooltip("표면에서 떠 있는 높이")]
    [Range(0f, 0.15f)] public float cloudHeight = 0.03f;
    public Color cloudColor  = new Color(0.20f, 0.26f, 0.33f);
    public Color cloudColor2 = new Color(0.03f, 0.04f, 0.06f);
    [Tooltip("구름이 흘러가는 속도")]
    [Range(0f, 2f)] public float cloudDrift = 0.05f;

    [Header("색 — 경계는 부드럽게")]
    public Color black    = new Color(0.07f, 0.08f, 0.10f);
    public Color gray     = new Color(0.46f, 0.48f, 0.51f);
    public Color blueGray = new Color(0.38f, 0.47f, 0.57f);
    public Color dullSky  = new Color(0.60f, 0.71f, 0.81f);
    public Color paleSky  = new Color(0.86f, 0.91f, 0.96f);
    [Tooltip("색 얼룩 크기 (높을수록 잘게)")]
    [Range(0.3f, 4f)] public float colorScale = 1.3f;
    [Tooltip("높을수록 색 경계가 흐릿")]
    [Range(0f, 1f)] public float colorSoftness = 0.6f;
    [Tooltip("검은·어두운 영역 양")]
    [Range(0f, 1f)] public float darkAmount = 0.35f;

    [Header("빛 · 분위기")]
    [Tooltip("가장자리에 도는 차가운 빛")]
    [Range(0f, 1f)] public float coldRim = 0.4f;
    public Color rimColor = new Color(0.72f, 0.86f, 1.00f);
    [Range(0.5f, 1.5f)] public float brightness = 1f;

    [Header("움직임")]
    public bool spin = true;
    public Vector3 spinAxis = new Vector3(0.1f, 1f, 0f);
    public float spinSpeed = 3f;

    [Header("기타")]
    public bool addCollider = true;

    // ─────────────────────────────────────────────
    const string PlanetName = "__SalcheonPlanet";
    const string CloudName  = "__SalcheonClouds";

    struct Crater { public Vector3 c; public float r; }

    GameObject _planet, _cloud;
    Mesh _planetMesh, _cloudMesh;
    MeshRenderer _planetR, _cloudR;
    Material _autoIce, _autoCloud;
    MaterialPropertyBlock _mpb;
    int _hash;
    int[] _perm;

    void OnEnable()  { Generate(); }
    void OnDisable() { Cleanup(); }

    void Update()
    {
        if (_planet == null || _planetMesh == null || GeoHash() != _hash) Generate();
        ApplyParams();
        if (spin && Application.isPlaying && _planet != null)
        {
            _planet.transform.Rotate(spinAxis.normalized, spinSpeed * Time.deltaTime, Space.Self);
            if (_cloud != null) _cloud.transform.localRotation = _planet.transform.localRotation;
        }
    }

    int GeoHash()
    {
        var h = new System.HashCode();
        h.Add(iceMaterial); h.Add(cloudMaterial); h.Add(radius); h.Add(subdivisions); h.Add(lumpiness); h.Add(seed);
        h.Add(craterCount); h.Add(craterSizeMin); h.Add(craterSizeMax); h.Add(craterDepth); h.Add(craterRim); h.Add(craterSmoothness);
        h.Add(cloudHeight); h.Add(addCollider);
        return h.ToHashCode();
    }

    [ContextMenu("행성 다시 만들기")]
    public void Generate()
    {
        Cleanup();
        _hash = GeoHash();
        InitNoise(seed);

        // 구덩이 위치 (작은 것이 더 많게)
        var rng = new System.Random(seed * 53 + 1);
        var craters = new Crater[craterCount];
        float sMin = Mathf.Min(craterSizeMin, craterSizeMax), sMax = Mathf.Max(craterSizeMin, craterSizeMax);
        for (int i = 0; i < craterCount; i++)
        {
            Vector3 c;
            do { c = new Vector3((float)rng.NextDouble() * 2f - 1f, (float)rng.NextDouble() * 2f - 1f, (float)rng.NextDouble() * 2f - 1f); }
            while (c.sqrMagnitude < 0.01f || c.sqrMagnitude > 1f);
            craters[i] = new Crater { c = c.normalized, r = Mathf.Lerp(sMin, sMax, Mathf.Pow((float)rng.NextDouble(), 2.2f)) };
        }

        var dirs = new List<Vector3>();
        var tris = new List<int>();
        BuildIcosphere(subdivisions, dirs, tris);

        int V = dirs.Count;
        var verts = new Vector3[V];
        var uv0 = new List<Vector4>(V);   // x 구덩이 안쪽, y 구덩이 테두리
        float powK = 1f + craterSmoothness * 1.5f;

        for (int i = 0; i < V; i++)
        {
            Vector3 d = dirs[i];
            float h = lumpiness * (Fbm(d * 1.8f + O(1), 4) * 1.6f);
            float inside = 0f, rim = 0f;
            foreach (var cr in craters)
            {
                float dist = Mathf.Acos(Mathf.Clamp(Vector3.Dot(d, cr.c), -1f, 1f));
                float x = dist / cr.r;
                if (x > 1.8f) continue;
                float depth = craterDepth * Mathf.Lerp(0.4f, 1f, cr.r / sMax);
                if (x < 1f)
                {
                    float b = Mathf.Pow(1f - x * x, powK);
                    h -= depth * b;
                    inside = Mathf.Max(inside, b);
                }
                float rr = Mathf.Exp(-Sq((x - 1f) / 0.22f));
                h += craterRim * Mathf.Lerp(0.5f, 1f, cr.r / sMax) * rr;
                rim = Mathf.Max(rim, rr);
            }
            verts[i] = d * radius * (1f + h);
            uv0.Add(new Vector4(inside, rim, 0f, 0f));
        }

        _planetMesh = new Mesh { name = "SalcheonMaepjjaPlanet", hideFlags = HideFlags.DontSave, indexFormat = IndexFormat.UInt32 };
        _planetMesh.vertices = verts;
        _planetMesh.SetUVs(0, uv0);
        _planetMesh.SetTriangles(tris, 0);
        _planetMesh.RecalculateNormals();
        _planetMesh.RecalculateBounds();

        _planet = new GameObject(PlanetName) { hideFlags = HideFlags.DontSave };
        _planet.transform.SetParent(transform, false);
        _planet.AddComponent<MeshFilter>().sharedMesh = _planetMesh;
        _planetR = _planet.AddComponent<MeshRenderer>();
        _planetR.sharedMaterial = GetIceMat();
        _planetR.shadowCastingMode = ShadowCastingMode.Off;
        if (addCollider) _planet.AddComponent<SphereCollider>().radius = radius;

        // 어두운 구름 껍질
        var cdirs = new List<Vector3>();
        var ctris = new List<int>();
        BuildIcosphere(4, cdirs, ctris);
        var cverts = new Vector3[cdirs.Count];
        float cr2 = radius * (1f + lumpiness * 1.2f + craterRim + cloudHeight);
        for (int i = 0; i < cdirs.Count; i++) cverts[i] = cdirs[i] * cr2;
        _cloudMesh = new Mesh { name = "SalcheonClouds", hideFlags = HideFlags.DontSave };
        _cloudMesh.vertices = cverts;
        _cloudMesh.SetTriangles(ctris, 0);
        _cloudMesh.RecalculateNormals();
        _cloudMesh.RecalculateBounds();

        _cloud = new GameObject(CloudName) { hideFlags = HideFlags.DontSave };
        _cloud.transform.SetParent(transform, false);
        _cloud.AddComponent<MeshFilter>().sharedMesh = _cloudMesh;
        _cloudR = _cloud.AddComponent<MeshRenderer>();
        _cloudR.sharedMaterial = GetCloudMat();
        _cloudR.shadowCastingMode = ShadowCastingMode.Off;

        ApplyParams();
    }

    void ApplyParams()
    {
        if (_mpb == null) _mpb = new MaterialPropertyBlock();
        if (_planetR != null)
        {
            _planetR.GetPropertyBlock(_mpb);
            _mpb.SetColor("_Black", black); _mpb.SetColor("_Gray", gray); _mpb.SetColor("_BlueGray", blueGray);
            _mpb.SetColor("_DullSky", dullSky); _mpb.SetColor("_PaleSky", paleSky);
            _mpb.SetFloat("_ColorScale", colorScale); _mpb.SetFloat("_ColorSoftness", colorSoftness); _mpb.SetFloat("_DarkAmount", darkAmount);
            _mpb.SetFloat("_Smoothness", iceSmoothness); _mpb.SetFloat("_Specular", iceSpecular);
            _mpb.SetFloat("_Reflection", iceReflection); _mpb.SetFloat("_IceDepth", iceDepth); _mpb.SetFloat("_Frost", frost);
            _mpb.SetFloat("_FrostCoverage", frostCoverage); _mpb.SetFloat("_FrostEdge", frostEdge);
            _mpb.SetFloat("_NeedleDensity", needleDensity); _mpb.SetFloat("_NeedleLength", needleLength);
            _mpb.SetFloat("_NeedleThickness", needleThickness); _mpb.SetFloat("_FrostWhiteness", frostWhiteness);
            _mpb.SetFloat("_GrainAmount", grainAmount); _mpb.SetFloat("_GrainScale", grainScale);
            _mpb.SetFloat("_FrostBump", frostBump * radius); _mpb.SetFloat("_FrostSparkle", frostSparkle);
            _mpb.SetColor("_FrostColor", frostColor);
            _mpb.SetFloat("_ColdRim", coldRim); _mpb.SetColor("_RimColor", rimColor); _mpb.SetFloat("_Brightness", brightness);
            _planetR.SetPropertyBlock(_mpb);
        }
        if (_cloudR != null)
        {
            _cloudR.GetPropertyBlock(_mpb);
            _mpb.SetFloat("_CloudAmount", cloudAmount); _mpb.SetFloat("_CloudOpacity", cloudOpacity);
            _mpb.SetFloat("_CloudScale", cloudScale); _mpb.SetFloat("_CloudSoftness", cloudSoftness);
            _mpb.SetColor("_CloudColor", cloudColor); _mpb.SetColor("_CloudColor2", cloudColor2);
            _mpb.SetFloat("_CloudDrift", cloudDrift); _mpb.SetFloat("_Brightness", brightness);
            _cloudR.SetPropertyBlock(_mpb);
        }
    }

    Material GetIceMat()
    {
        if (iceMaterial != null) return iceMaterial;
        if (_autoIce == null)
        {
            var sh = Shader.Find("ByeolMalsseum/SalcheonIce");
            if (sh == null) { Debug.LogWarning("[SalcheonMaepjjaPlanet] SalcheonIce.shader를 찾을 수 없어요."); return null; }
            _autoIce = new Material(sh) { hideFlags = HideFlags.DontSave };
        }
        return _autoIce;
    }

    Material GetCloudMat()
    {
        if (cloudMaterial != null) return cloudMaterial;
        if (_autoCloud == null)
        {
            var sh = Shader.Find("ByeolMalsseum/SalcheonCloud");
            if (sh == null) { Debug.LogWarning("[SalcheonMaepjjaPlanet] SalcheonCloud.shader를 찾을 수 없어요."); return null; }
            _autoCloud = new Material(sh) { hideFlags = HideFlags.DontSave };
        }
        return _autoCloud;
    }

    void Cleanup()
    {
        if (_planet != null) DestroySafe(_planet);
        if (_cloud != null) DestroySafe(_cloud);
        if (_planetMesh != null) DestroySafe(_planetMesh);
        if (_cloudMesh != null) DestroySafe(_cloudMesh);
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            var c = transform.GetChild(i);
            if (c.name == PlanetName || c.name == CloudName) DestroySafe(c.gameObject);
        }
        _planet = null; _cloud = null; _planetMesh = null; _cloudMesh = null; _planetR = null; _cloudR = null;
    }

    static void DestroySafe(Object o)
    {
        if (o == null) return;
        if (Application.isPlaying) Destroy(o); else DestroyImmediate(o);
    }

    // ───────────────────────── 아이코스피어 ─────────────────────────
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

    // ───────────────────────── 노이즈 ─────────────────────────
    static Vector3 O(int k) => new Vector3(13.7f * k, -7.1f * k + 3f, 5.3f * k - 11f);
    static float Sq(float x) => x * x;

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
}
