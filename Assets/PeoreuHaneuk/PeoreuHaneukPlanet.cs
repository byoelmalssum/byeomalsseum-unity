using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// '퍼르퍼르' + '하늑하늑' 행성
///  - 퍼르퍼르 : 얇은 것이 바람에 가볍게 나부끼는 모양 → 고리 주변을 바람에 날리듯 떠다니는 작은 나뭇잎들
///  - 하늑하늑 : 가볍고 부드럽게 자꾸 흔들리는 모양 → 몽글몽글 구름·솜사탕 같은 표면, 살랑이는 초록 실 고리
///  - 색 : 연핑크 · 연하늘 · 연노랑 · 하양 (+연보라)이 경계 없이 부드럽게 섞임
///
///  색 · 질감 · 모양 모두 이 컴포넌트 한 곳에서 조절합니다.
///  머티리얼 칸은 비워두면 자동으로 만들어져요. (셰이더 2개: PeoreuCloud, PeoreuDeco 필요, URP)
/// </summary>
[ExecuteAlways]
[DisallowMultipleComponent]
public class PeoreuHaneukPlanet : MonoBehaviour
{
    [Header("머티리얼 (비워두면 자동으로 만들어요)")]
    public Material cloudMaterial;
    public Material decoMaterial;
    [Tooltip("초록 실 전용 (반투명). 비워두면 자동")]
    public Material threadMaterial;

    [Header("행성 형태 — 몽글몽글")]
    [Range(0.1f, 50f)] public float radius = 1f;
    [Tooltip("5 = 약 1만 정점. 더 매끈하게는 6 (무거워짐)")]
    [Range(4, 7)] public int subdivisions = 5;
    [Tooltip("구름 덩어리가 볼록한 정도")]
    [Range(0f, 0.15f)] public float puffHeight = 0.05f;
    [Tooltip("높을수록 구름 덩어리가 작고 많음")]
    [Range(0.5f, 6f)] public float puffScale = 2.5f;
    public int seed = 3;

    [Header("구름 · 솜사탕 질감")]
    [Tooltip("보송보송한 겉 솜털 겹 수 (많을수록 부드럽고 무거움)")]
    [Range(4, 48)] public int fluffLayers = 24;
    [Tooltip("솜털 두께 (반지름 대비)")]
    [Range(0f, 0.4f)] public float fluffLength = 0.12f;
    [Tooltip("솜 뭉치 크기 (높을수록 잘게)")]
    [Range(1f, 20f)] public float fluffScale = 6f;
    [Tooltip("솜털 진하기")]
    [Range(0f, 1f)] public float fluffDensity = 0.6f;
    [Tooltip("솜털 가장자리 부드러움")]
    [Range(0.05f, 1f)] public float fluffSoftness = 0.5f;
    [Tooltip("솜사탕 결 (가는 섬유 느낌)")]
    [Range(0f, 1f)] public float cottonFiber = 0.35f;
    [Tooltip("반짝이는 하얀 점")]
    [Range(0f, 1f)] public float speckle = 0.25f;
    [Tooltip("솜털이 하늑하늑 흔들리는 정도")]
    [Range(0f, 1f)] public float fluffSway = 0.3f;
    [Range(0f, 3f)] public float fluffSwaySpeed = 0.6f;

    [Header("색 — 경계 없이 부드럽게 섞임")]
    public Color pink     = new Color(1.00f, 0.80f, 0.88f);
    public Color sky      = new Color(0.70f, 0.85f, 0.98f);
    public Color yellow   = new Color(1.00f, 0.95f, 0.74f);
    public Color white    = new Color(1.00f, 1.00f, 1.00f);
    public Color lavender = new Color(0.74f, 0.78f, 0.96f);
    [Tooltip("색 얼룩 크기 (높을수록 잘게 섞임)")]
    [Range(0.3f, 4f)] public float colorScale = 1.2f;
    [Tooltip("높을수록 색 경계가 더 흐릿하게 번짐")]
    [Range(0f, 1f)] public float colorSoftness = 0.55f;
    [Tooltip("하얀색 섞는 양")]
    [Range(0f, 1f)] public float whiteAmount = 0.15f;
    [Tooltip("가장자리 은은한 빛")]
    [Range(0f, 1f)] public float rimGlow = 0.25f;
    [Range(0.6f, 1.4f)] public float brightness = 1f;

    [Header("초록 실 고리")]
    [Range(0, 10)] public int ringCount = 4;
    [Tooltip("고리 반지름 (행성 반지름 대비)")]
    [Range(1.05f, 3f)] public float ringRadius = 1.5f;
    [Tooltip("고리마다 반지름 차이")]
    [Range(0f, 0.8f)] public float ringSpread = 0.22f;
    [Tooltip("고리 기울기 (도)")]
    [Range(0f, 80f)] public float ringTilt = 28f;
    [Tooltip("고리 하나를 이루는 실 가닥 수")]
    [Range(1, 8)] public int threadsPerRing = 3;
    [Range(0.001f, 0.03f)] public float threadThickness = 0.005f;
    [Tooltip("가닥끼리 벌어진 정도")]
    [Range(0f, 0.1f)] public float threadSpread = 0.025f;
    [Tooltip("실이 구불구불한 정도")]
    [Range(0f, 0.2f)] public float threadWaviness = 0.04f;
    [Range(1, 12)] public int threadWaves = 5;
    public Color threadColor  = new Color(0.60f, 0.76f, 0.52f);
    public Color threadColor2 = new Color(0.74f, 0.86f, 0.66f);
    [Tooltip("가끔 섞이는 연한 실 색")]
    public Color threadAccent = new Color(0.86f, 0.80f, 0.96f);
    [Range(0f, 1f)] public float accentRatio = 0.2f;
    [Tooltip("실이 하늑하늑 흔들리는 정도")]
    [Range(0f, 0.1f)] public float threadSway = 0.03f;
    [Range(0f, 3f)] public float threadSwaySpeed = 0.8f;

    [Header("초록 실 고급 효과")]
    [Tooltip("실이 은은하게 빛나는 정도")]
    [Range(0f, 1f)] public float threadGlow = 0.6f;
    [Tooltip("실 진하기 (낮을수록 투명)")]
    [Range(0.1f, 1f)] public float threadOpacity = 0.85f;
    [Tooltip("실이 끊어질 듯 흐려졌다 이어지는 정도")]
    [Range(0f, 1f)] public float threadFade = 0.6f;
    [Tooltip("한 바퀴에 흐려지는 구간 수")]
    [Range(1f, 10f)] public float threadFadeCount = 3f;
    [Tooltip("흐려지는 구간이 흘러가는 속도")]
    [Range(0f, 2f)] public float threadFadeSpeed = 0.3f;
    [Tooltip("실 위 반짝이는 빛 알갱이 양")]
    [Range(0f, 1f)] public float sparkleAmount = 0.15f;
    [Tooltip("빛 알갱이 촘촘함")]
    [Range(20f, 400f)] public float sparkleCount = 120f;
    [Tooltip("실 굵기가 가늘어졌다 굵어지는 정도")]
    [Range(0f, 1f)] public float threadTaper = 0.7f;

    [Header("바람에 날리는 나뭇잎")]
    [Range(0, 150)] public int leafCount = 40;
    [Range(0.01f, 0.2f)] public float leafSize = 0.05f;
    public Color leafColor  = new Color(0.45f, 0.64f, 0.38f);
    public Color leafColor2 = new Color(0.66f, 0.80f, 0.52f);
    [Tooltip("고리에서 흩어진 정도")]
    [Range(0f, 0.5f)] public float leafScatter = 0.12f;
    [Tooltip("고리를 따라 흘러가는 속도 (도/초)")]
    [Range(0f, 40f)] public float leafDriftSpeed = 6f;
    [Tooltip("퍼르퍼르 나부끼는 정도")]
    [Range(0f, 2f)] public float leafFlutter = 1f;
    [Range(0f, 6f)] public float leafFlutterSpeed = 2.5f;

    [Header("움직임")]
    public bool spin = true;
    public Vector3 spinAxis = new Vector3(0f, 1f, 0f);
    public float spinSpeed = 4f;

    [Header("기타")]
    public bool addCollider = true;

    // ─────────────────────────────────────────────
    const string PlanetName = "__PeoreuPlanet";
    const string RingsName  = "__PeoreuRings";
    const string LeavesName = "__PeoreuLeaves";

    struct RingInfo { public Quaternion rot; public float r, wav, phase; public int waves; }
    struct LeafInfo { public int ring; public float angle, speed, radOff, upOff, size, ph1, ph2, ph3, flap; public Color color; }

    GameObject _planet, _rings, _leavesRoot;
    Mesh _planetMesh, _ringMesh, _leafMesh;
    MeshRenderer _planetR, _ringR;
    readonly List<Transform> _leafT = new List<Transform>();
    readonly List<MeshRenderer> _leafR = new List<MeshRenderer>();
    RingInfo[] _ringInfo = new RingInfo[0];
    LeafInfo[] _leafInfo = new LeafInfo[0];
    Material _autoCloud, _autoDeco, _autoThread;
    MaterialPropertyBlock _mpb;
    int _planetHash, _ringHash, _leafHash;
    int[] _perm;

    void OnEnable()  { RebuildAll(); }
    void OnDisable() { Cleanup(); }

    void Update()
    {
        if (_planet == null || _planetMesh == null || PlanetHash() != _planetHash) BuildPlanet();
        if (_rings == null || RingHash() != _ringHash) { BuildRings(); BuildLeaves(); }
        else if (_leavesRoot == null || LeafHash() != _leafHash) BuildLeaves();

        ApplyParams();
        AnimateLeaves();

        if (spin && Application.isPlaying && _planet != null)
            _planet.transform.Rotate(spinAxis.normalized, spinSpeed * Time.deltaTime, Space.Self);
    }

    [ContextMenu("행성 다시 만들기")]
    public void RebuildAll()
    {
        Cleanup();
        BuildPlanet();
        BuildRings();
        BuildLeaves();
        ApplyParams();
        AnimateLeaves();
    }

    int PlanetHash()
    {
        var h = new System.HashCode();
        h.Add(cloudMaterial); h.Add(radius); h.Add(subdivisions); h.Add(puffHeight); h.Add(puffScale); h.Add(seed);
        h.Add(fluffLayers); h.Add(addCollider);
        return h.ToHashCode();
    }

    int RingHash()
    {
        var h = new System.HashCode();
        h.Add(decoMaterial); h.Add(radius); h.Add(seed); h.Add(ringCount); h.Add(ringRadius); h.Add(ringSpread); h.Add(ringTilt);
        h.Add(threadsPerRing); h.Add(threadThickness); h.Add(threadSpread); h.Add(threadWaviness); h.Add(threadWaves);
        h.Add(threadColor); h.Add(threadColor2); h.Add(threadAccent); h.Add(accentRatio); h.Add(threadTaper); h.Add(threadMaterial);
        return h.ToHashCode();
    }

    int LeafHash()
    {
        var h = new System.HashCode();
        h.Add(decoMaterial); h.Add(seed); h.Add(leafCount); h.Add(leafSize); h.Add(leafColor); h.Add(leafColor2); h.Add(leafScatter);
        return h.ToHashCode();
    }

    // ───────────────────────── 행성 (몽글몽글 구름 + 솜털) ─────────────────────────
    void BuildPlanet()
    {
        DestroyChild(ref _planet, PlanetName);
        if (_planetMesh != null) DestroySafe(_planetMesh);
        _planetHash = PlanetHash();
        InitNoise(seed);

        var dirs = new List<Vector3>();
        var tris = new List<int>();
        BuildIcosphere(subdivisions, dirs, tris);

        int V = dirs.Count;
        var basePos = new Vector3[V];
        for (int i = 0; i < V; i++)
        {
            Vector3 d = dirs[i];
            // 몽글몽글: 둥근 구름 덩어리 (빌로우 노이즈)
            float b = Mathf.Abs(Perlin(d * puffScale + O(1))) * 0.6f
                    + Mathf.Abs(Perlin(d * puffScale * 2.1f + O(2))) * 0.3f
                    + Mathf.Abs(Perlin(d * puffScale * 4.3f + O(3))) * 0.1f;
            basePos[i] = d * radius * (1f + puffHeight * (b * 2.2f - 0.4f));
        }

        var core = new Mesh { hideFlags = HideFlags.HideAndDontSave };
        core.SetVertices(basePos);
        core.SetTriangles(tris, 0);
        core.RecalculateNormals();
        Vector3[] baseNrm = core.normals;
        DestroySafe(core);

        int S = fluffLayers, T = tris.Count, N = V * (S + 1);
        var pos = new Vector3[N]; var nrm = new Vector3[N]; var uv = new Vector2[N];
        var idx = new int[T * (S + 1)];
        for (int s = 0; s <= S; s++)
        {
            float h = s / (float)S;
            int vo = s * V, to = s * T;
            for (int i = 0; i < V; i++) { pos[vo + i] = basePos[i]; nrm[vo + i] = baseNrm[i]; uv[vo + i] = new Vector2(h, 0f); }
            for (int t = 0; t < T; t++) idx[to + t] = tris[t] + vo;   // 안쪽 겹부터 그려야 부드럽게 겹침
        }

        _planetMesh = new Mesh { name = "PeoreuHaneukPlanet", hideFlags = HideFlags.DontSave, indexFormat = IndexFormat.UInt32 };
        _planetMesh.vertices = pos;
        _planetMesh.normals = nrm;
        _planetMesh.uv = uv;
        _planetMesh.triangles = idx;
        float ext = radius * (1f + puffHeight * 2f + 0.5f);
        _planetMesh.bounds = new Bounds(Vector3.zero, Vector3.one * ext * 2f);

        _planet = new GameObject(PlanetName) { hideFlags = HideFlags.DontSave };
        _planet.transform.SetParent(transform, false);
        _planet.AddComponent<MeshFilter>().sharedMesh = _planetMesh;
        _planetR = _planet.AddComponent<MeshRenderer>();
        _planetR.sharedMaterial = GetCloudMat();
        _planetR.shadowCastingMode = ShadowCastingMode.Off;
        if (addCollider) _planet.AddComponent<SphereCollider>().radius = radius;
    }

    // ───────────────────────── 초록 실 고리 ─────────────────────────
    Vector3 RingLocal(RingInfo ri, float a, float radOff, float upOff, float wavPhase)
    {
        float r = ri.r + radOff + ri.wav * Mathf.Sin(a * ri.waves + ri.phase + wavPhase);
        float y = upOff + ri.wav * 0.6f * Mathf.Sin(a * (ri.waves + 1) + ri.phase * 1.3f + wavPhase);
        return new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
    }

    void BuildRings()
    {
        DestroyChild(ref _rings, RingsName);
        if (_ringMesh != null) DestroySafe(_ringMesh);
        _ringHash = RingHash();

        var rng = new System.Random(seed * 31 + 7);
        float R() => (float)rng.NextDouble();
        bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;

        _ringInfo = new RingInfo[ringCount];
        var verts = new List<Vector3>(); var norms = new List<Vector3>(); var cols = new List<Color>();
        var uv0 = new List<Vector4>(); var uv1 = new List<Vector4>(); var tris = new List<int>();
        const int SEG = 256, SIDES = 5;

        for (int r = 0; r < ringCount; r++)
        {
            float sign = r % 2 == 0 ? 1f : -1f;
            var ri = new RingInfo
            {
                rot = Quaternion.Euler(sign * ringTilt * Mathf.Lerp(0.6f, 1.1f, R()), R() * 360f, ringTilt * Mathf.Lerp(-0.4f, 0.4f, R())),
                r = radius * (ringRadius + (R() - 0.5f) * ringSpread),
                wav = threadWaviness * radius * Mathf.Lerp(0.6f, 1.2f, R()),
                phase = R() * 6.2832f,
                waves = Mathf.Max(1, threadWaves + rng.Next(-1, 2))
            };
            _ringInfo[r] = ri;
            Vector3 swayDir = ri.rot * Vector3.up;

            for (int s = 0; s < threadsPerRing; s++)
            {
                float radOff = (R() - 0.5f) * threadSpread * radius;
                float upOff  = (R() - 0.5f) * threadSpread * radius;
                float wph    = (R() - 0.5f) * 1.2f;
                float thick  = threadThickness * radius * Mathf.Lerp(0.6f, 1.2f, R());
                float sph    = R() * 6.2832f;
                float noiseOff = R() * 100f;
                Color c = R() < accentRatio ? Color.Lerp(threadAccent, threadColor2, R() * 0.4f)
                                            : Color.Lerp(threadColor, threadColor2, R());
                if (linear) c = c.linear;

                int start = verts.Count;
                for (int k = 0; k < SEG; k++)
                {
                    float a  = k / (float)SEG * Mathf.PI * 2f;
                    float a2 = (k + 1) / (float)SEG * Mathf.PI * 2f;
                    Vector3 p  = ri.rot * RingLocal(ri, a,  radOff, upOff, wph);
                    Vector3 pn = ri.rot * RingLocal(ri, a2, radOff, upOff, wph);
                    Vector3 tan = (pn - p).normalized;
                    Vector3 n1 = Vector3.ProjectOnPlane(swayDir, tan).normalized;
                    Vector3 b1 = Vector3.Cross(tan, n1);
                    // 손으로 그린 실처럼 굵기가 살짝 들쭉날쭉
                    float th = thick * Mathf.Lerp(Mathf.Lerp(1f, 0.2f, threadTaper), 1.25f, Mathf.PerlinNoise(a * 2.5f + noiseOff, sph));
                    for (int j = 0; j < SIDES; j++)
                    {
                        float ang = j / (float)SIDES * Mathf.PI * 2f;
                        Vector3 off = n1 * Mathf.Cos(ang) + b1 * Mathf.Sin(ang);
                        verts.Add(p + off * th);
                        norms.Add(off);
                        cols.Add(c);
                        uv0.Add(new Vector4(k / (float)SEG, sph, 1f, 0f));
                        uv1.Add(new Vector4(swayDir.x, swayDir.y, swayDir.z, 0f));
                    }
                }
                for (int k = 0; k < SEG; k++)
                {
                    int k2 = (k + 1) % SEG;
                    for (int j = 0; j < SIDES; j++)
                    {
                        int j2 = (j + 1) % SIDES;
                        int a = start + k * SIDES + j, b = start + k * SIDES + j2;
                        int c2 = start + k2 * SIDES + j, d = start + k2 * SIDES + j2;
                        tris.Add(a); tris.Add(c2); tris.Add(b);
                        tris.Add(b); tris.Add(c2); tris.Add(d);
                    }
                }
            }
        }

        _ringMesh = new Mesh { name = "PeoreuRings", hideFlags = HideFlags.DontSave, indexFormat = IndexFormat.UInt32 };
        _ringMesh.SetVertices(verts);
        _ringMesh.SetNormals(norms);
        _ringMesh.SetColors(cols);
        _ringMesh.SetUVs(0, uv0);
        _ringMesh.SetUVs(1, uv1);
        _ringMesh.SetTriangles(tris, 0);
        _ringMesh.RecalculateBounds();

        _rings = new GameObject(RingsName) { hideFlags = HideFlags.DontSave };
        _rings.transform.SetParent(transform, false);
        _rings.AddComponent<MeshFilter>().sharedMesh = _ringMesh;
        _ringR = _rings.AddComponent<MeshRenderer>();
        _ringR.sharedMaterial = GetThreadMat();
        _ringR.shadowCastingMode = ShadowCastingMode.Off;
    }

    // ───────────────────────── 날리는 나뭇잎 ─────────────────────────
    void BuildLeaves()
    {
        DestroyChild(ref _leavesRoot, LeavesName);
        _leafT.Clear(); _leafR.Clear();
        _leafHash = LeafHash();
        if (_leafMesh == null) _leafMesh = BuildLeafMesh();

        _leavesRoot = new GameObject(LeavesName) { hideFlags = HideFlags.DontSave };
        _leavesRoot.transform.SetParent(transform, false);
        if (ringCount == 0) { _leafInfo = new LeafInfo[0]; return; }

        var rng = new System.Random(seed * 97 + 3);
        float R() => (float)rng.NextDouble();
        _leafInfo = new LeafInfo[leafCount];
        for (int i = 0; i < leafCount; i++)
        {
            _leafInfo[i] = new LeafInfo
            {
                ring = rng.Next(ringCount),
                angle = R() * 6.2832f,
                speed = Mathf.Lerp(0.5f, 1.5f, R()) * (R() < 0.85f ? 1f : -1f),
                radOff = (R() - 0.5f) * 2f * leafScatter * radius,
                upOff = (R() - 0.5f) * 2f * leafScatter * radius,
                size = Mathf.Lerp(0.6f, 1.3f, R()),
                ph1 = R() * 6.2832f, ph2 = R() * 6.2832f, ph3 = R() * 6.2832f,
                flap = Mathf.Lerp(0.7f, 1.3f, R()),
                color = Color.Lerp(leafColor, leafColor2, R())
            };
            var go = new GameObject("leaf") { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(_leavesRoot.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = _leafMesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = GetDecoMat();
            mr.shadowCastingMode = ShadowCastingMode.Off;
            _leafT.Add(go.transform);
            _leafR.Add(mr);
        }
    }

    void AnimateLeaves()
    {
        if (_leafInfo == null || _ringInfo == null || _ringInfo.Length == 0) return;
        float t = Application.isPlaying ? Time.time : Time.realtimeSinceStartup;
        for (int i = 0; i < _leafT.Count && i < _leafInfo.Length; i++)
        {
            var L = _leafInfo[i];
            if (L.ring >= _ringInfo.Length || _leafT[i] == null) continue;
            var ri = _ringInfo[L.ring];
            float a = L.angle + t * leafDriftSpeed * Mathf.Deg2Rad * L.speed;

            // 바람에 날리듯 살랑살랑 흩날림
            Vector3 drift = new Vector3(Mathf.Sin(t * 0.7f + L.ph1), Mathf.Sin(t * 0.9f + L.ph2) * 1.4f, Mathf.Cos(t * 0.6f + L.ph3))
                          * leafScatter * radius * 0.5f;
            Vector3 local = RingLocal(ri, a, L.radOff, L.upOff, 0f) + drift;
            Vector3 ahead = RingLocal(ri, a + 0.05f * Mathf.Sign(L.speed), L.radOff, L.upOff, 0f) + drift;

            Vector3 p = ri.rot * local;
            Vector3 dir = (ri.rot * ahead - p);
            if (dir.sqrMagnitude < 1e-8f) dir = Vector3.forward;

            // 퍼르퍼르 나부끼는 회전
            float fs = leafFlutterSpeed * L.flap;
            Quaternion flutter = Quaternion.Euler(
                Mathf.Sin(t * fs + L.ph1) * 55f * leafFlutter,
                Mathf.Sin(t * fs * 0.6f + L.ph2) * 35f * leafFlutter,
                Mathf.Sin(t * fs * 0.8f + L.ph3) * 70f * leafFlutter);

            var tr = _leafT[i];
            tr.localPosition = p;
            tr.localRotation = Quaternion.LookRotation(dir.normalized, ri.rot * Vector3.up) * flutter;
            tr.localScale = Vector3.one * leafSize * radius * L.size;
        }
    }

    static Mesh BuildLeafMesh()
    {
        // 끝이 뾰족한 작은 잎 (가운데 잎맥이 살짝 밝음, 오목하게 휨)
        const int N = 10;
        var v = new List<Vector3>(); var c = new List<Color>(); var n = new List<Vector3>(); var tri = new List<int>();
        for (int i = 0; i <= N; i++)
        {
            float t = i / (float)N;
            float z = Mathf.Lerp(-0.5f, 0.5f, t);
            float w = 0.24f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.PI * t)), 0.75f);
            float bend = 0.06f * Mathf.Sin(Mathf.PI * t);
            v.Add(new Vector3(-w, 0.08f, z + 0f) + Vector3.up * bend); c.Add(new Color(0.85f, 0.85f, 0.85f));
            v.Add(new Vector3(0f, 0f, z) + Vector3.up * bend);         c.Add(Color.white);
            v.Add(new Vector3(w, 0.08f, z) + Vector3.up * bend);       c.Add(new Color(0.85f, 0.85f, 0.85f));
            n.Add(Vector3.up); n.Add(Vector3.up); n.Add(Vector3.up);
        }
        for (int i = 0; i < N; i++)
        {
            int a = i * 3, b = (i + 1) * 3;
            tri.Add(a); tri.Add(b); tri.Add(a + 1);   tri.Add(a + 1); tri.Add(b); tri.Add(b + 1);
            tri.Add(a + 1); tri.Add(b + 1); tri.Add(a + 2); tri.Add(a + 2); tri.Add(b + 1); tri.Add(b + 2);
        }
        var m = new Mesh { name = "PeoreuLeaf", hideFlags = HideFlags.DontSave };
        m.SetVertices(v); m.SetColors(c); m.SetNormals(n); m.SetTriangles(tri, 0);
        var uvs = new List<Vector4>(); for (int i = 0; i < v.Count; i++) uvs.Add(Vector4.zero);
        m.SetUVs(0, uvs);
        m.RecalculateBounds();
        return m;
    }

    // ───────────────────────── 색 · 질감 값 넘기기 ─────────────────────────
    void ApplyParams()
    {
        if (_mpb == null) _mpb = new MaterialPropertyBlock();

        if (_planetR != null)
        {
            _planetR.GetPropertyBlock(_mpb);
            _mpb.SetColor("_ColPink", pink); _mpb.SetColor("_ColSky", sky); _mpb.SetColor("_ColYellow", yellow);
            _mpb.SetColor("_ColWhite", white); _mpb.SetColor("_ColLavender", lavender);
            _mpb.SetFloat("_ColorScale", colorScale); _mpb.SetFloat("_ColorSoftness", colorSoftness);
            _mpb.SetFloat("_WhiteAmount", whiteAmount); _mpb.SetFloat("_RimGlow", rimGlow); _mpb.SetFloat("_Brightness", brightness);
            _mpb.SetFloat("_FluffLength", fluffLength * radius); _mpb.SetFloat("_FluffScale", fluffScale);
            _mpb.SetFloat("_FluffDensity", fluffDensity); _mpb.SetFloat("_FluffSoftness", fluffSoftness);
            _mpb.SetFloat("_Fiber", cottonFiber); _mpb.SetFloat("_Speckle", speckle);
            _mpb.SetFloat("_Sway", fluffSway); _mpb.SetFloat("_SwaySpeed", fluffSwaySpeed);
            _planetR.SetPropertyBlock(_mpb);
        }
        if (_ringR != null)
        {
            _ringR.GetPropertyBlock(_mpb);
            _mpb.SetColor("_Tint", Color.white);
            _mpb.SetFloat("_SwayAmount", threadSway * radius);
            _mpb.SetFloat("_SwaySpeed", threadSwaySpeed);
            _mpb.SetFloat("_Brightness", brightness);
            _mpb.SetFloat("_ThreadMode", 1f);
            _mpb.SetFloat("_Glow", threadGlow);
            _mpb.SetFloat("_Opacity", threadOpacity);
            _mpb.SetFloat("_Fade", threadFade);
            _mpb.SetFloat("_FadeCount", threadFadeCount);
            _mpb.SetFloat("_FadeSpeed", threadFadeSpeed);
            _mpb.SetFloat("_SparkleAmount", sparkleAmount);
            _mpb.SetFloat("_SparkleCount", sparkleCount);
            _ringR.SetPropertyBlock(_mpb);
        }
        for (int i = 0; i < _leafR.Count && i < _leafInfo.Length; i++)
        {
            if (_leafR[i] == null) continue;
            _leafR[i].GetPropertyBlock(_mpb);
            _mpb.SetColor("_Tint", _leafInfo[i].color);
            _mpb.SetFloat("_SwayAmount", 0f);
            _mpb.SetFloat("_Brightness", brightness);
            _mpb.SetFloat("_ThreadMode", 0f);
            _leafR[i].SetPropertyBlock(_mpb);
        }
    }

    Material GetCloudMat()
    {
        if (cloudMaterial != null) return cloudMaterial;
        if (_autoCloud == null)
        {
            var sh = Shader.Find("ByeolMalsseum/PeoreuCloud");
            if (sh == null) { Debug.LogWarning("[PeoreuHaneukPlanet] PeoreuCloud.shader를 찾을 수 없어요."); return null; }
            _autoCloud = new Material(sh) { hideFlags = HideFlags.DontSave };
        }
        return _autoCloud;
    }

    Material GetDecoMat()
    {
        if (decoMaterial != null) return decoMaterial;
        if (_autoDeco == null)
        {
            var sh = Shader.Find("ByeolMalsseum/PeoreuDeco");
            if (sh == null) { Debug.LogWarning("[PeoreuHaneukPlanet] PeoreuDeco.shader를 찾을 수 없어요."); return null; }
            _autoDeco = new Material(sh) { hideFlags = HideFlags.DontSave };
        }
        return _autoDeco;
    }

    Material GetThreadMat()
    {
        if (threadMaterial != null) return threadMaterial;
        if (_autoThread == null)
        {
            var sh = Shader.Find("ByeolMalsseum/PeoreuDeco");
            if (sh == null) { Debug.LogWarning("[PeoreuHaneukPlanet] PeoreuDeco.shader를 찾을 수 없어요."); return null; }
            _autoThread = new Material(sh) { hideFlags = HideFlags.DontSave };
            _autoThread.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            _autoThread.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            _autoThread.SetFloat("_ZWrite", 1f);
            _autoThread.renderQueue = 2999;   // 행성보다 먼저 그려야 앞뒤가 맞음
        }
        return _autoThread;
    }

    // ───────────────────────── 정리 ─────────────────────────
    void DestroyChild(ref GameObject go, string name)
    {
        if (go != null) DestroySafe(go);
        go = null;
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            var c = transform.GetChild(i);
            if (c.name == name) DestroySafe(c.gameObject);
        }
    }

    void Cleanup()
    {
        DestroyChild(ref _planet, PlanetName);
        DestroyChild(ref _rings, RingsName);
        DestroyChild(ref _leavesRoot, LeavesName);
        if (_planetMesh != null) DestroySafe(_planetMesh);
        if (_ringMesh != null) DestroySafe(_ringMesh);
        if (_leafMesh != null) DestroySafe(_leafMesh);
        _planetMesh = null; _ringMesh = null; _leafMesh = null;
        _planetR = null; _ringR = null;
        _leafT.Clear(); _leafR.Clear();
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

    void InitNoise(int s)
    {
        var rng = new System.Random(s);
        var p = new int[256];
        for (int i = 0; i < 256; i++) p[i] = i;
        for (int i = 255; i > 0; i--) { int j = rng.Next(i + 1); (p[i], p[j]) = (p[j], p[i]); }
        _perm = new int[512];
        for (int i = 0; i < 512; i++) _perm[i] = p[i & 255];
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
