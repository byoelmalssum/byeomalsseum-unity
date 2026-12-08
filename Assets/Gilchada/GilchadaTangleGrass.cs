using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// '길차다 · 우북하다' 행성 추가 레이어 — 얼기설기 우거진 풀잎
/// GilchadaUbukPlanet 이 붙은 같은 오브젝트에 이 컴포넌트만 추가하면 됩니다. (기존 스크립트/셰이더 수정 없음)
///  - 실제 풀잎 메시를 행성 표면에 심어서, 휘고 눕고 꼬이며 서로 엇갈려 덮이게 만듭니다.
///  - 덤불 단위로 부채꼴처럼 퍼지는 풀 + 혼자 길게 뻗은 들풀(길차다)
///  - 색은 행성 표면 색을 그대로 따라가므로, 행성에서 바꾼 색이 풀잎에도 반영됩니다.
/// 셰이더: ByeolMalsseum/GilchadaBlade (URP)
/// </summary>
[ExecuteAlways]
[DisallowMultipleComponent]
[RequireComponent(typeof(GilchadaUbukPlanet))]
public class GilchadaTangleGrass : MonoBehaviour
{
    [Header("얼기설기 풀잎")]
    public Material bladeMaterial;
    [Tooltip("풀잎 개수. 많을수록 빽빽하게 우거짐(무거워짐)")]
    [Range(0, 40000)] public int bladeCount = 14000;
    [Tooltip("덤불로 모여 나는 풀 비율 (나머지는 제멋대로 누운 풀)")]
    [Range(0f, 1f)] public float clumpRatio = 0.65f;
    [Range(3, 20)] public int bladesPerClump = 9;
    [Tooltip("덤불 퍼짐 크기 (반지름 대비)")]
    [Range(0f, 0.2f)] public float clumpRadius = 0.035f;

    [Header("풀잎 모양")]
    [Tooltip("풀 길이 최소 (행성 Fur Length 대비 배수)")]
    [Range(0.3f, 4f)] public float lengthMin = 0.9f;
    [Tooltip("풀 길이 최대 (행성 Fur Length 대비 배수)")]
    [Range(0.3f, 4f)] public float lengthMax = 1.9f;
    [Tooltip("유난히 길게 뻗는 들풀 비율 — 길차다")]
    [Range(0f, 0.5f)] public float wildRatio = 0.12f;
    [Range(1f, 4f)] public float wildLength = 2.3f;
    [Tooltip("풀잎 폭 (반지름 대비)")]
    [Range(0.001f, 0.03f)] public float bladeWidth = 0.007f;
    [Tooltip("처음 기울어지는 각도 최소/최대")]
    [Range(0f, 90f)] public float leanMin = 15f;
    [Range(0f, 90f)] public float leanMax = 70f;
    [Tooltip("휘어서 눕는 정도")]
    [Range(0f, 1.5f)] public float bend = 0.6f;
    [Tooltip("방향이 꺾이며 서로 엇갈리는 정도 — 얼기설기")]
    [Range(0f, 120f)] public float curl = 35f;
    [Tooltip("잎이 비틀리는 정도")]
    [Range(0f, 90f)] public float twist = 40f;
    [Range(3, 10)] public int segments = 6;

    [Header("색 (기본색은 행성 표면색을 따라감)")]
    [Range(0f, 0.6f)] public float colorVariation = 0.3f;
    [Range(0f, 0.4f)] public float dryRatio = 0.08f;
    public Color dryColor = new Color(0.42f, 0.33f, 0.22f);
    [Range(0f, 0.4f)] public float paleTipRatio = 0.1f;
    public Color paleTipColor = new Color(0.90f, 0.93f, 0.86f);
    [Range(0f, 1f)] public float bladeShadow = 0.65f;
    [Range(0f, 1f)] public float tipLighten = 0.2f;
    [Range(0f, 1.5f)] public float ambientStrength = 0.6f;

    [Header("뿌리·흙 피하기")]
    [Tooltip("뿌리 영역에 풀잎을 덜 심어서 뿌리가 보이게")]
    [Range(0f, 1f)] public float rootAvoid = 0.75f;
    [Range(0f, 1f)] public float soilAvoid = 0.5f;

    [Header("바람")]
    [Range(0f, 1f)] public float windStrength = 0.35f;
    [Range(0f, 5f)] public float windSpeed = 1.3f;

    public int seed = 21;

    const string PlanetChildName = "__GilchadaPlanetMesh";
    const string ChildName = "__GilchadaTangleMesh";

    GilchadaUbukPlanet _planet;
    GameObject _child;
    Mesh _mesh;
    Mesh _srcMesh;
    MeshRenderer _renderer;
    Material _fallbackMat;
    MaterialPropertyBlock _mpb;
    bool _dirty = true;
    System.Random _rng;

    void OnValidate() { _dirty = true; }
    void OnDisable() { Cleanup(); }

    void Update()
    {
        if (_planet == null) _planet = GetComponent<GilchadaUbukPlanet>();
        Mesh src = FindPlanetMesh(out Transform planetChild);
        if (src == null) return;

        if (_dirty || _child == null || _srcMesh != src)
        {
            if (Build(src, planetChild)) _dirty = false;
        }
        ApplyParams();
    }

    Mesh FindPlanetMesh(out Transform planetChild)
    {
        planetChild = transform.Find(PlanetChildName);
        if (planetChild == null) return null;
        var mf = planetChild.GetComponent<MeshFilter>();
        return mf != null ? mf.sharedMesh : null;
    }

    float R() => (float)_rng.NextDouble();

    Vector3 RandTan(Vector3 n)
    {
        for (int i = 0; i < 8; i++)
        {
            var v = new Vector3(R() * 2f - 1f, R() * 2f - 1f, R() * 2f - 1f);
            v -= n * Vector3.Dot(v, n);
            if (v.sqrMagnitude > 1e-4f) return v.normalized;
        }
        return Vector3.Cross(n, Vector3.up).normalized;
    }

    bool Build(Mesh src, Transform planetChild)
    {
        int S = _planet.shellCount;
        int V = src.vertexCount / (S + 1);
        if (V * (S + 1) != src.vertexCount) return false;   // 행성이 아직 다시 만들어지는 중

        Cleanup();
        _rng = new System.Random(seed);

        // 행성 맨 안쪽 껍질(표면) 정보 읽기
        Vector3[] sv = src.vertices;
        Vector3[] sn = src.normals;
        Color[]   sc = src.colors;
        var sd = new List<Vector4>();
        src.GetUVs(1, sd);
        int[] allIdx = src.GetIndices(0);
        int triIdxCount = allIdx.Length / (S + 1);
        int triCount = triIdxCount / 3;

        // 면적 비례 샘플링
        var cdf = new float[triCount];
        float acc = 0f;
        for (int i = 0; i < triCount; i++)
        {
            Vector3 a = sv[allIdx[i * 3]], b = sv[allIdx[i * 3 + 1]], c = sv[allIdx[i * 3 + 2]];
            acc += Vector3.Cross(b - a, c - a).magnitude;
            cdf[i] = acc;
        }

        bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
        Color dryC  = linear ? dryColor.linear : dryColor;
        Color paleC = linear ? paleTipColor.linear : paleTipColor;

        float radius = _planet.radius;
        float furLen = Mathf.Max(_planet.furLength * radius, 0.01f * radius);
        float lMin = Mathf.Min(lengthMin, lengthMax), lMax = Mathf.Max(lengthMin, lengthMax);
        float aMin = Mathf.Min(leanMin, leanMax), aMax = Mathf.Max(leanMin, leanMax);

        var verts = new List<Vector3>(bladeCount * (segments * 2 + 1));
        var norms = new List<Vector3>(verts.Capacity);
        var cols  = new List<Color>(verts.Capacity);
        var uv0   = new List<Vector2>(verts.Capacity);
        var uv1   = new List<Vector2>(verts.Capacity);
        var tris  = new List<int>(bladeCount * (segments * 2 - 1) * 3);

        int placed = 0, attempts = 0;
        while (placed < bladeCount && attempts < bladeCount * 4 + 100)
        {
            attempts++;

            // 표면 한 점 뽑기
            int ti = System.Array.BinarySearch(cdf, R() * acc);
            if (ti < 0) ti = ~ti;
            ti = Mathf.Clamp(ti, 0, triCount - 1);
            int i0 = allIdx[ti * 3], i1 = allIdx[ti * 3 + 1], i2 = allIdx[ti * 3 + 2];
            float r1 = Mathf.Sqrt(R()), r2 = R();
            float wa = 1f - r1, wb = r1 * (1f - r2), wc = r1 * r2;
            Vector3 pos = sv[i0] * wa + sv[i1] * wb + sv[i2] * wc;
            Vector3 n   = (sn[i0] * wa + sn[i1] * wb + sn[i2] * wc).normalized;
            Color   col = sc[i0] * wa + sc[i1] * wb + sc[i2] * wc;
            Vector4 dat = sd[i0] * wa + sd[i1] * wb + sd[i2] * wc;

            if (R() < dat.z * rootAvoid + dat.w * soilAvoid * 0.5f) continue;

            bool clump = R() < clumpRatio;
            int count = clump ? Mathf.Max(2, Mathf.RoundToInt(bladesPerClump * Mathf.Lerp(0.5f, 1.5f, R()))) : 1;
            Vector3 t0 = RandTan(n);
            float clumpLenMul = Mathf.Lerp(0.8f, 1.25f, R());

            for (int k = 0; k < count && placed < bladeCount; k++)
            {
                Vector3 bp = pos, t;
                float lean;
                if (clump)
                {
                    Vector3 rdir = RandTan(n);
                    bp = pos + rdir * (clumpRadius * radius * Mathf.Sqrt(R()));
                    t = rdir + RandTan(n) * 0.5f;                 // 덤불 바깥쪽으로 부채꼴처럼 퍼짐
                    t -= n * Vector3.Dot(t, n);
                    t = t.sqrMagnitude > 1e-6f ? t.normalized : rdir;
                    lean = Mathf.Lerp(aMin, aMax * 0.85f, R());
                }
                else
                {
                    t = t0;
                    lean = Mathf.Lerp(Mathf.Min(aMin + 10f, aMax), aMax, R());
                }

                float len = furLen * Mathf.Lerp(lMin, lMax, R()) * clumpLenMul;
                if (R() < wildRatio) len *= wildLength;

                // 잎 색
                Color bc = col * Mathf.Lerp(1f - colorVariation, 1f + colorVariation * 0.6f, R());
                if (R() < dryRatio) bc = Color.Lerp(bc, dryC, Mathf.Lerp(0.5f, 0.9f, R()));
                bool paleTip = R() < paleTipRatio;

                AddBlade(verts, norms, cols, uv0, uv1, tris, bp, n, t, lean, len, bc, paleTip, paleC, radius);
                placed++;
            }
        }

        _mesh = new Mesh { name = "GilchadaTangleGrass", hideFlags = HideFlags.DontSave };
        _mesh.indexFormat = IndexFormat.UInt32;
        _mesh.SetVertices(verts);
        _mesh.SetNormals(norms);
        _mesh.SetColors(cols);
        _mesh.SetUVs(0, uv0);
        _mesh.SetUVs(1, uv1);
        _mesh.SetTriangles(tris, 0);
        var bounds = src.bounds;
        bounds.Expand(furLen * lMax * wildLength * 2f);
        _mesh.bounds = bounds;

        _child = new GameObject(ChildName) { hideFlags = HideFlags.DontSave };
        _child.transform.SetParent(planetChild, false);     // 행성이 자전하면 같이 돎
        _child.AddComponent<MeshFilter>().sharedMesh = _mesh;
        _renderer = _child.AddComponent<MeshRenderer>();
        _renderer.sharedMaterial = GetMaterial();
        _renderer.shadowCastingMode = ShadowCastingMode.Off;

        _srcMesh = src;
        return true;
    }

    void AddBlade(List<Vector3> verts, List<Vector3> norms, List<Color> cols, List<Vector2> uv0, List<Vector2> uv1,
                  List<int> tris, Vector3 bp, Vector3 n, Vector3 t, float leanDeg, float len,
                  Color bc, bool paleTip, Color paleC, float radius)
    {
        float leanRad  = leanDeg * Mathf.Deg2Rad;
        Vector3 dir    = (n * Mathf.Cos(leanRad) + t * Mathf.Sin(leanRad)).normalized;
        float curlStep = curl * Mathf.Lerp(0.3f, 1f, R()) * (R() < 0.5f ? -1f : 1f) / segments;
        float bendStep = bend * Mathf.Lerp(0.5f, 1.3f, R()) * (Mathf.PI * 0.5f) / segments;
        float twistAmt = twist * (R() * 2f - 1f);
        float w0       = bladeWidth * radius * Mathf.Lerp(0.7f, 1.3f, R());
        float segLen   = len / segments;
        float phase    = R() * 6.2832f;

        Vector3 p = bp - n * len * 0.06f;     // 뿌리를 살짝 묻음
        int start = verts.Count;

        for (int s = 0; s <= segments; s++)
        {
            float f = s / (float)segments;
            Color c = bc;
            if (paleTip) c = Color.Lerp(bc, paleC, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.5f, 1f, f)));
            c.a = f;

            if (s < segments)
            {
                Vector3 side = Vector3.Cross(n, t).normalized;
                side = Quaternion.AngleAxis(twistAmt * f, dir) * side;
                float w = w0 * Mathf.Pow(1f - f, 0.7f) * 0.5f;
                verts.Add(p - side * w); verts.Add(p + side * w);
                norms.Add(n); norms.Add(n);
                cols.Add(c); cols.Add(c);
                uv0.Add(new Vector2(0f, f)); uv0.Add(new Vector2(1f, f));
                uv1.Add(new Vector2(phase, len)); uv1.Add(new Vector2(phase, len));

                // 다음 마디: 방향이 꺾이고(얼기설기) 휘어 눕기
                t = Quaternion.AngleAxis(curlStep, n) * t;
                float hgt = Vector3.Dot(p - bp, n);
                Vector3 target = hgt < len * 0.12f ? (t + n * 0.4f).normalized : (t - n * 0.5f).normalized;
                dir = Vector3.RotateTowards(dir, target, bendStep, 0f).normalized;
                p += dir * segLen;
            }
            else
            {
                verts.Add(p); norms.Add(n); cols.Add(c);
                uv0.Add(new Vector2(0.5f, 1f)); uv1.Add(new Vector2(phase, len));
            }
        }

        for (int s = 0; s < segments - 1; s++)
        {
            int a = start + s * 2, b = a + 1, c2 = a + 2, d = a + 3;
            tris.Add(a); tris.Add(c2); tris.Add(b);
            tris.Add(b); tris.Add(c2); tris.Add(d);
        }
        int la = start + (segments - 1) * 2;
        tris.Add(la); tris.Add(start + segments * 2); tris.Add(la + 1);
    }

    Material GetMaterial()
    {
        if (bladeMaterial != null) return bladeMaterial;
        if (_fallbackMat == null)
        {
            var sh = Shader.Find("ByeolMalsseum/GilchadaBlade");
            if (sh == null) { Debug.LogWarning("[GilchadaTangleGrass] GilchadaBlade.shader를 찾을 수 없어요."); return null; }
            _fallbackMat = new Material(sh) { hideFlags = HideFlags.DontSave };
        }
        return _fallbackMat;
    }

    void ApplyParams()
    {
        if (_renderer == null) return;
        if (_mpb == null) _mpb = new MaterialPropertyBlock();
        _renderer.GetPropertyBlock(_mpb);
        _mpb.SetFloat("_BladeShadow", bladeShadow);
        _mpb.SetFloat("_TipLighten", tipLighten);
        _mpb.SetFloat("_AmbientStrength", ambientStrength);
        _mpb.SetFloat("_WindStrength", windStrength);
        _mpb.SetFloat("_WindSpeed", windSpeed);
        _renderer.SetPropertyBlock(_mpb);
    }

    void Cleanup()
    {
        if (_child != null) DestroySafe(_child);
        if (_mesh != null) DestroySafe(_mesh);
        _child = null; _mesh = null; _renderer = null; _srcMesh = null;
    }

    static void DestroySafe(Object o)
    {
        if (o == null) return;
        if (Application.isPlaying) Destroy(o); else DestroyImmediate(o);
    }
}
