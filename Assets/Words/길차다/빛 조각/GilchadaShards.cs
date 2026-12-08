using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// [길차다] 빛 조각 — 반딧불 씨앗
//  · 조각 4개: 숲길을 따라 가는 길목에 놓임
//  · 마지막 조각: 세계수 공터에 들어가면 묘목처럼 작고 병든 세계수를 3단계로 깨움 (나무가 우거져 깊숙하다 / 알차게 길다)
//      ① 뿌리  : 손바닥을 앞으로 내밀고 있으면 뿌리에 민트빛이 차오름
//      ② 줄기  : 손을 천천히 위로 올리면 그 빛이 줄기를 타고 올라가며 나무가 크고 길게 자라고 가지가 뻗음
//      ③ 잎    : 손을 펴고 흔들면 가지 끝마다 잎이 피어나 우거짐
//    → 다 깨어나면 플레이어 시점으로 돌아와 눈앞에 마지막 조각이 뿅
//  · 손 인식이 안 될 때 확인용: 스페이스바를 누르고 있으면 그 단계가 진행됨
//  · 한참 동안 손이 안 보이면 (전시용) 조금씩 저절로 진행됨
[GilchadaShardsWord("길차다")]
[DefaultExecutionOrder(2000)]   // 다른 스크립트보다 늦게: 연출 중 카메라를 마지막에 확정
public class GilchadaShards : GilchadaShardsBase
{
    [Header("세계수 깨우기 (마지막 조각)")]
    [Tooltip("처음 세계수 크기 (원래 크기 대비) — 묘목처럼 작게")] [Range(0.1f, 1f)] public float frailScale = 0.2f;
    [Tooltip("처음 몸통 굵기 (가늘수록 어린 나무)")] [Range(0.3f, 1f)] public float frailThickness = 0.5f;
    [Tooltip("묘목일 때 땅에 묻히는 깊이 (m) — 뿌리가 땅 위로 드러나지 않게")] public float frailSink = 1.3f;
    [Tooltip("다 자란 세계수 크기 (원래 크기 대비)")] [Range(1f, 3f)] public float grownScale = 1.5f;
    [Tooltip("병들었을 때 색이 바랜 정도")] [Range(0f, 1f)] public float frailFade = 0.6f;
    [Tooltip("세계수 중심에서 이 거리(m) 안으로 들어오면 시작")] public float startRadius = 22f;

    [Header("① 뿌리 — 손바닥 내밀기")]
    [Tooltip("손바닥을 내밀고 있어야 하는 시간 (초)")] public float rootSeconds = 3f;
    [Tooltip("손이 이만큼(화면 대비) 커 보이면 '앞으로 내민 것'")] [Range(0.05f, 0.4f)] public float pushSize = 0.17f;

    [Header("② 줄기 — 손 올리기")]
    [Tooltip("손목이 이 높이(0 = 화면 위, 1 = 아래)에 오면 다 자람")] [Range(0f, 0.6f)] public float raiseTop = 0.22f;
    [Tooltip("손목이 이 높이보다 아래면 아직 시작 전")] [Range(0.4f, 1f)] public float raiseBottom = 0.85f;
    [Tooltip("스페이스바로 확인할 때 다 자라는 시간 (초)")] public float trunkSeconds = 5f;

    [Header("③ 잎 — 손 펴고 흔들기")]
    [Tooltip("흔들어야 하는 양 (손이 화면을 움직인 거리 합, 화면 너비 = 1)")] public float waveAmount = 2f;
    [Tooltip("스페이스바로 확인할 때 다 피어나는 시간 (초)")] public float leafSeconds = 4f;

    [Header("손이 안 보일 때 (전시용)")]
    [Tooltip("이 시간(초) 동안 진행이 없으면 저절로 천천히 진행")] public float idleHelpSeconds = 20f;

    [Header("세계수 깨우기 — 카메라")]
    [Tooltip("다 자란 뒤 카메라 높이 (다 자란 세계수 높이 대비)")] public float camHeight = 1.2f;
    [Tooltip("다 자란 뒤 바라보는 높이 (다 자란 세계수 높이 대비)")] public float lookHeight = 0.55f;
    [Tooltip("카메라 시야각")] public float camFov = 62f;

    [Header("손 인식")]
    [Tooltip("씬에 손 인식이 없으면 자동으로 켬")] public bool autoHandTracker = true;
    [Tooltip("손 인식 카메라 화면을 왼쪽 위에 보여줌 (확인용)")] public bool showHandPreview = false;

    protected override void ApplyDefaults()
    {
        word = "길차다"; meaning = "나무가 우거져 깊숙하다";
        shardColor = new Color(0.78f, 1f, 0.45f, 1f);
        autoArea = AutoArea.시작_앞쪽_길; cameraCollision = false; shardHeight = 1.5f; minGap = 12f;
    }

    // ── 길차다 숲에 맞춘 자리: 숲길을 따라 4개, 마지막은 세계수 위 하늘
    Transform forestT;
    Transform Origin
    {
        get
        {
            if (!forestT) { var f = FindAnyObjectByType<GilchadaForest>(); forestT = f ? f.transform : null; }
            return forestT;
        }
    }
    Vector3 W(float lx, float lz, float up)
    {
        var o = Origin;
        float h = GilchadaForest.H(lx, lz) + up;
        return o ? o.TransformPoint(new Vector3(lx, h, lz)) : new Vector3(lx, h, lz);
    }

    protected override float GroundY(float x, float z)
    {
        var o = Origin;
        Vector3 l = o ? o.InverseTransformPoint(new Vector3(x, 0, z)) : new Vector3(x, 0, z);
        return W(l.x, l.z, 0f).y;
    }

    // 카메라용 매끈한 땅 높이 (무작위 울퉁불퉁함을 빼서 카메라가 떨리지 않게)
    float SmoothGround(float x, float z)
    {
        var o = Origin;
        Vector3 l = o ? o.InverseTransformPoint(new Vector3(x, 0, z)) : new Vector3(x, 0, z);
        float h = GilchadaWalk.SmoothH(l.x, l.z);
        return o ? o.TransformPoint(new Vector3(l.x, h, l.z)).y : h;
    }

    const float clearingEdge = 20f;
    [Tooltip("4번째 조각을 세계수 공터 입구에서 얼마나(m) 앞쪽 숲길에 둘지")] public float lastShardGap = 20f;

    protected override List<Vector3> AutoSpots(int count, out Vector3 last, bool log)
    {
        var rng = randomEachPlay && Application.isPlaying ? new System.Random() : new System.Random(seed);
        var list = new List<Vector3>();
        float z0 = -6f, z1 = GilchadaForest.TREE.z - clearingEdge - lastShardGap;   // 숲길 시작 ~ 세계수 입구 연출 전
        for (int i = 0; i < count; i++)
        {
            float u = count <= 1 ? 0.5f : (float)i / (count - 1);
            float z = Mathf.Lerp(z0, z1, u) + (float)(rng.NextDouble() * 2 - 1) * 3f;
            float x = GilchadaForest.PathX(z) + (float)(rng.NextDouble() * 2 - 1) * 1.8f;
            list.Add(W(x, z, shardHeight));
        }
        last = W(GilchadaForest.TREE.x, GilchadaForest.TREE.z, 60f);       // 세계수 위 하늘 (나중에 내려옴)
        if (log) Debug.Log("[빛 조각] 길차다 숲길 자동 배치: " + count + "개 + 마지막 1개(세계수 위 하늘)");
        return list;
    }

    protected override Mesh BuildShardMesh()
    {
        GilchadaMeshKit.Begin();
        GilchadaMeshKit.Ellipsoid(Vector3.zero, new Vector3(0.17f, 0.2f, 0.17f), Quaternion.identity, 14);
        for (int i = 0; i < 4; i++)
        {
            Quaternion q = Quaternion.Euler(0, i * 90f + 20f, 0) * Quaternion.Euler(0, 0, -18f);
            GilchadaMeshKit.Ellipsoid(q * new Vector3(0.38f, 0.05f, 0f), new Vector3(0.36f, 0.025f, 0.13f), q, 12);
        }
        GilchadaMeshKit.Ellipsoid(new Vector3(0, 0.26f, 0), new Vector3(0.04f, 0.1f, 0.04f), Quaternion.identity, 8);
        return GilchadaMeshKit.End("빛 조각 (반딧불 씨앗)", false);
    }

    protected override void AnimateShard(Shard s, Transform cam, float t)
    {
        s.core.localPosition = new Vector3(Mathf.Cos(t * 0.7f + s.phase) * 0.25f, Mathf.Sin(t * 1.3f + s.phase) * 0.2f, Mathf.Sin(t * 0.7f + s.phase) * 0.25f);
        s.core.localRotation = Quaternion.Euler(Mathf.Sin(t + s.phase) * 12f, t * 75f, 0);
    }

    protected override string IntroMessage { get { return "우거진 숲길에 빛 조각이 숨어 있어요"; } }
    protected override string FinalMessage { get { return "세계수가 병들었어요\n당신이 깨워 주세요"; } }
    protected override float ChimeBase { get { return 783.99f; } }

    // ───────────────────────────── 세계수 (허약 → 무성)
    Transform tree;
    Vector3 treeBaseScale, treeBase;
    float treeHeight = 20f, treeRadius = 8f;
    readonly List<Renderer> treeRends = new List<Renderer>();
    readonly List<Color[]> treeCols = new List<Color[]>();
    float grow;                     // 전체 진행 (0 = 병듦, 1 = 다 깨어남)
    float rootG, trunkG, leafG;     // 단계별 진행 (뿌리 · 줄기 · 잎)
    readonly HashSet<Renderer> rootRends = new HashSet<Renderer>();
    Light lifeLight;
    AudioClip rustle;

    protected override void Start()
    {
        base.Start();
        if (!enabled) return;
        FindTree();
        if (tree)
        {
            SetStage(0f, 0f, 0f);
            // 숲 입구 연출이 하늘(예전 큰 세계수 높이)을 올려다보지 않고 묘목을 보게
            // 숲 입구 연출(GilchadaWalk)이 예전 큰 세계수 높이(하늘)를 올려다보지 않고 묘목을 보게
            var walk = FindAnyObjectByType<GilchadaWalk>();
            if (walk && walk.lookAt)
            {
                walk.lookAtWorldTreeAuto = false;
                walk.lookAt.position = treeBase + Vector3.up * (treeHeight * frailScale * 0.5f);
            }
            atmoRef = FindAnyObjectByType<ForestAtmosphere>();
        }

    }

    void FindTree()
    {
        var o = Origin;
        tree = o ? o.Find("세계수") : null;
        if (!tree) { var g = GameObject.Find("세계수"); tree = g ? g.transform : null; }
        if (!tree) { Debug.LogWarning("[빛 조각] '세계수'를 찾지 못했어요. 세계수 깨우기 없이 진행해요."); return; }

        treeBaseScale = tree.localScale;
        treeBase = tree.position;
        bool any = false; Bounds b = new Bounds(treeBase, Vector3.zero);
        foreach (var r in tree.GetComponentsInChildren<Renderer>())
        {
            if (r is ParticleSystemRenderer) continue;
            if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            var mats = r.sharedMaterials;
            var cols = new Color[mats.Length];
            for (int i = 0; i < mats.Length; i++)
                cols[i] = mats[i] && mats[i].HasProperty(BaseColorId) ? mats[i].GetColor(BaseColorId) : new Color(-1, 0, 0);
            treeRends.Add(r); treeCols.Add(cols);
        }
        FindParts();
        if (any)
        {
            treeHeight = Mathf.Max(4f, b.max.y - treeBase.y);
            treeRadius = Mathf.Max(Mathf.Abs(b.max.x - treeBase.x), Mathf.Abs(b.min.x - treeBase.x),
                                   Mathf.Abs(b.max.z - treeBase.z), Mathf.Abs(b.min.z - treeBase.z));
        }
        BuildGrowTree();
    }

    // ───────────────────────────── 가지·잎이 하나씩 자라는 연출
    class GrowPart
    {
        public Transform t; public Vector3 s, p; public Quaternion r;
        public int kind;            // 0 가지(길이로 뻗음) · 1 잎(퐁 피어남) · 2 가지 위 이끼(가지가 닿으면 돋음) · 3 그 밖(서서히)
        public float start, dur, min, k, phase;
        public GrowPart branch;
        public Vector3 a, d;        // 가지: 시작점, 방향×길이 (부모 기준)
    }
    readonly List<GrowPart> parts = new List<GrowPart>();
    readonly List<Transform> wideGroups = new List<Transform>();      // 몸통이 가늘어져도 모양이 눌리지 않게 되돌려 줄 묶음 (가지·수관·뿌리)
    readonly List<Vector3> wideScales = new List<Vector3>();

    void FindParts()
    {
        parts.Clear();
        var rnd = new System.Random(7);
        float R() => (float)rnd.NextDouble();
        foreach (Transform grp in tree)
        {
            string n = grp.name;
            if (n == "큰 가지" || n == "판뿌리" || n.StartsWith("높은 수관")) { wideGroups.Add(grp); wideScales.Add(grp.localScale); }
            if (n == "판뿌리" || n == "밑동 둔덕") foreach (var rr in grp.GetComponentsInChildren<Renderer>()) rootRends.Add(rr);
            if (n == "큰 가지" || n == "판뿌리")
            {
                bool roots = n == "판뿌리";
                var limbs = new List<GrowPart>();
                int idx = 0, count = 0;
                foreach (Transform c in grp) if (c.name == "가지") count++;
                foreach (Transform c in grp)
                {
                    if (c.name != "가지") continue;
                    var gp = Make(c, 0);
                    gp.d = c.localRotation * Vector3.up * c.localScale.y; gp.a = c.localPosition;
                    gp.start = roots ? 0.02f * idx : 0.08f + 0.24f * idx / Mathf.Max(1, count) + R() * 0.05f;
                    gp.dur = roots ? 0.45f : 0.5f;
                    gp.min = roots ? 0.7f : 0.7f;
                    limbs.Add(gp); idx++;
                }
                foreach (Transform c in grp)
                {
                    if (c.name == "가지") continue;
                    // 가장 가까운 가지에 붙임 (가지가 그 자리까지 뻗으면 돋아남)
                    GrowPart best = null; float bestD = 3.5f, bestK = 0f;
                    foreach (var L in limbs)
                    {
                        float k = Mathf.Clamp01(Vector3.Dot(c.localPosition - L.a, L.d) / Mathf.Max(1e-4f, L.d.sqrMagnitude));
                        float dist = Vector3.Distance(c.localPosition, L.a + L.d * k);
                        if (dist < bestD) { bestD = dist; best = L; bestK = k; }
                    }
                    var gp = Make(c, best != null ? 2 : 3);
                    gp.branch = best; gp.k = bestK;
                    if (best == null) { gp.start = 0.1f + R() * 0.3f; gp.dur = 0.4f; gp.min = 0.3f; }
                }
            }
            else if (n.StartsWith("높은 수관"))
            {
                float rMax = 1f;
                foreach (Transform c in grp) rMax = Mathf.Max(rMax, Flat(c.localPosition).magnitude);
                int i = 0;
                foreach (Transform c in grp)
                {
                    var gp = Make(c, 1);
                    float r = Flat(c.localPosition).magnitude / rMax;
                    gp.start = 0.5f * r + R() * 0.12f;            // 안쪽 잎부터 바깥쪽으로 퍼지며 돋음
                    gp.dur = 0.38f;
                    gp.min = 0f;                                   // 병든 묘목엔 잎이 하나도 없음
                    i++;
                }
            }
            else if (n == "몸통 이끼")
            {
                foreach (Transform c in grp)
                {
                    var gp = Make(c, 3);
                    gp.start = 0.05f + Mathf.Clamp01(c.localPosition.y / 30f) * 0.3f; gp.dur = 0.35f; gp.min = 0.35f;
                }
            }
        }
        if (parts.Count == 0) Debug.Log("[빛 조각] 세계수 가지·잎 구조를 못 찾아서 통째로 자라게 해요.");

        GrowPart Make(Transform c, int kind)
        {
            var gp = new GrowPart { t = c, s = c.localScale, p = c.localPosition, r = c.localRotation, kind = kind, phase = R() * 6.28f };
            parts.Add(gp);
            return gp;
        }
    }

    static float OutCubic(float x) { x = Mathf.Clamp01(x); return 1f - Mathf.Pow(1f - x, 3f); }
    static float OutBack(float x) { x = Mathf.Clamp01(x); const float c1 = 1.70158f, c3 = c1 + 1f; return 1f + c3 * Mathf.Pow(x - 1f, 3) + c1 * Mathf.Pow(x - 1f, 2); }

    float BranchLen(GrowPart b, float g) => Mathf.Lerp(b.min, 1f, OutCubic((g - b.start) / b.dur));

    void AnimateParts(float g, float lg)
    {
        float time = Time.time;
        foreach (var gp in parts)
        {
            if (!gp.t) continue;
            switch (gp.kind)
            {
                case 0:   // 가지: 밑에서부터 길이로 쭉 뻗고, 굵어짐. 자라는 동안 살짝 꿈틀
                {
                    float x = Mathf.Clamp01((g - gp.start) / gp.dur), e = OutCubic(x);
                    float len = Mathf.Lerp(gp.min, 1f, e), thick = Mathf.Lerp(0.55f, 1f, e);
                    gp.t.localScale = new Vector3(gp.s.x * thick, gp.s.y * len, gp.s.z * thick);
                    float wig = (x > 0f && x < 1f) ? Mathf.Sin(time * 2.3f + gp.phase) * 3f * (1f - x) : 0f;
                    gp.t.localRotation = gp.r * Quaternion.Euler(wig, 0, wig * 0.6f);
                    break;
                }
                case 1:   // 잎: 작게 접혀 있다가 펼쳐지듯 퐁 피어남
                {
                    float x = Mathf.Clamp01((lg - gp.start) / gp.dur);
                    float v = Mathf.Lerp(gp.min, 1f, OutBack(x));
                    gp.t.localScale = gp.s * v;
                    // 가지가 뻗는 만큼 잎도 몸통 가까이에서 바깥으로 퍼져 나감
                    float spread = Mathf.Lerp(0.55f, 1f, OutCubic(g * 0.6f + lg * 0.4f));
                    gp.t.localPosition = new Vector3(gp.p.x * spread, gp.p.y, gp.p.z * spread);
                    gp.t.localRotation = gp.r * Quaternion.Euler((1f - x) * 25f, (1f - x) * 70f, 0);
                    break;
                }
                case 2:   // 가지 위 이끼: 가지 끝이 이 자리를 지나가면 돋아남
                {
                    float len = BranchLen(gp.branch, g);
                    float v = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(gp.k - 0.02f, gp.k + 0.15f, len));
                    gp.t.localScale = gp.s * v;
                    break;
                }
                default:
                {
                    float x = Mathf.Clamp01((g - gp.start) / gp.dur);
                    gp.t.localScale = gp.s * Mathf.Lerp(gp.min, 1f, OutCubic(x));
                    break;
                }
            }
        }
    }

    // ───────────────────────────── 진짜 나무처럼 자라는 가지 (무작위로 뻗고 갈라짐) + 가지 끝에 피는 잎
    class Twig
    {
        public List<Vector3> pts = new List<Vector3>(); public List<float> rad = new List<float>();
        public float len, t0, dur, minVis; public int depth;
    }
    class LeafTuft { public Transform t; public Vector3 s; public Quaternion r; public float start; }
    readonly List<Twig> twigs = new List<Twig>();
    readonly List<LeafTuft> tufts = new List<LeafTuft>();
    Transform growRoot; Mesh growMesh; MeshRenderer growRend;
    float lastTg = -1f;
    System.Random gr;

    void BuildGrowTree()
    {
        // 원래 있던 곧은 막대 가지와 둥근 수관은 숨기고, 새로 자라는 가지·잎으로 대신함
        Transform crown = null, bigBranches = null, trunk = null;
        foreach (Transform c in tree)
        {
            if (c.name == "큰 가지") bigBranches = c;
            else if (c.name.StartsWith("높은 수관")) crown = c;
            else if (c.name == "몸통") trunk = c;
        }
        if (!trunk) return;
        Material bark = trunk.GetComponent<Renderer>() ? trunk.GetComponent<Renderer>().sharedMaterial : null;

        // 몸통 꼭대기 높이 · 반지름
        float topY = 30f, topR = 4f;
        var mf = trunk.GetComponent<MeshFilter>();
        if (mf && mf.sharedMesh)
        {
            var m = mf.sharedMesh;
            topY = m.bounds.max.y * trunk.localScale.y + trunk.localPosition.y;
            if (m.isReadable)
            {
                float sum = 0; int n = 0;
                foreach (var v in m.vertices) if (v.y > m.bounds.max.y - 0.5f) { sum += new Vector2(v.x, v.z).magnitude; n++; }
                if (n > 0) topR = sum / n * trunk.localScale.x;
            }
        }

        var go = new GameObject("자라는 가지", typeof(MeshFilter), typeof(MeshRenderer));
        growRoot = go.transform;
        growRoot.SetParent(tree, false);
        wideGroups.Add(growRoot); wideScales.Add(Vector3.one);          // 몸통이 가늘어도 가지 모양은 눌리지 않게
        growMesh = new Mesh { name = "자라는 가지" };
        growMesh.MarkDynamic();
        go.GetComponent<MeshFilter>().sharedMesh = growMesh;
        growRend = go.GetComponent<MeshRenderer>();
        growRend.sharedMaterial = bark;
        var cols = new Color[] { bark && bark.HasProperty(BaseColorId) ? bark.GetColor(BaseColorId) : new Color(-1, 0, 0) };
        treeRends.Add(growRend); treeCols.Add(cols);

        gr = new System.Random(seed * 7 + 3);
        // 꼭대기: 몸통 윗면을 덮으며 위로 조금 올라가다 두세 갈래로 나뉨
        AddTwig(new Vector3(0, topY - 2.5f, 0), (Vector3.up + RandV() * 0.1f).normalized, 11f, topR * 0.95f, 0, 0.02f, 0.35f, 0.35f);
        // 몸통 위쪽에서 우산처럼 넓게 퍼지는 큰 가지 (높이·방향·시작 시점이 제각각)
        int mains = 8;
        for (int i = 0; i < mains; i++)
        {
            float a = (i + Rf(-0.3f, 0.3f)) / mains * Mathf.PI * 2f;
            float y = topY * Rf(0.62f, 0.95f);
            Vector3 radial = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            float elev = Rf(18f, 38f) * Mathf.Deg2Rad;                          // 옆으로 넓게
            Vector3 dir = (radial * Mathf.Cos(elev) + Vector3.up * Mathf.Sin(elev)).normalized;
            float rAt = Mathf.Lerp(topR * 1.9f, topR, y / topY) * 0.3f;               // 몸통 안쪽에서 시작
            AddTwig(new Vector3(radial.x * rAt, y, radial.z * rAt), dir, Rf(17f, 24f), Rf(1.7f, 2.2f), 0, Rf(0.03f, 0.32f), Rf(0.22f, 0.34f), 0f);   // 묘목일 때도 짧은 가지가 조금 나와 있음
        }

        // 잎: 가지 끝마다 잎 뭉치 (원래 수관 잎을 복사해서 씀)
        Transform template = null;
        if (crown) foreach (Transform c in crown) { template = c; break; }
        if (template)
        {
            var leafRoot = new GameObject("가지 끝 잎").transform;
            leafRoot.SetParent(growRoot, false);
            var sway = leafRoot.gameObject.AddComponent<ForestSway>(); sway.amount = 0.8f; sway.speed = 0.5f;
            float maxD = 1f;
            foreach (var tw in twigs) if (tw.depth >= 1) maxD = Mathf.Max(maxD, Flat(tw.pts[tw.pts.Count - 1]).magnitude);
            foreach (var tw in twigs)
            {
                if (tw.depth < 1) continue;
                Vector3 tip = tw.pts[tw.pts.Count - 1];
                int k = tw.depth == 2 ? 3 : 4;
                for (int i = 0; i < k; i++)
                {
                    Vector3 p = i == 0 ? tip : Vector3.Lerp(tw.pts[0], tip, Rf(0.4f, 0.85f));
                    var leaf = Instantiate(template, leafRoot);
                    leaf.name = "잎";
                    leaf.localPosition = p + RandV() * 2.2f;
                    leaf.localRotation = Quaternion.Euler(Rf(0, 360), Rf(0, 360), Rf(0, 360));
                    float sz = Rf(3.2f, 5.2f) * (tw.depth == 2 ? 0.9f : 1f);
                    Vector3 s0 = template.localScale.normalized * sz * 1.7f;
                    var lt = new LeafTuft { t = leaf, s = s0, r = leaf.localRotation };
                    lt.start = 0.5f * Flat(p).magnitude / maxD + Rf(0f, 0.25f);     // 안쪽부터, 조금씩 제멋대로
                    leaf.localScale = Vector3.zero;
                    tufts.Add(lt);
                    foreach (var rr in leaf.GetComponentsInChildren<Renderer>())
                    {
                        var ms = rr.sharedMaterials; var cc = new Color[ms.Length];
                        // 잎 뭉치 안쪽 덩어리는 원래 어둡게 칠해져 있어서, 밑에서 보면 검은 덩어리로 보임 → 밝게
                        float bright = rr.transform == leaf ? 1.9f : 1.15f;
                        for (int q = 0; q < ms.Length; q++)
                        {
                            if (ms[q] && ms[q].HasProperty(BaseColorId)) { Color c0 = ms[q].GetColor(BaseColorId); cc[q] = new Color(c0.r * bright, c0.g * bright, c0.b * bright, c0.a); }
                            else cc[q] = new Color(-1, 0, 0);
                        }
                        treeRends.Add(rr); treeCols.Add(cc);
                    }
                }
            }
        }
        if (crown) crown.gameObject.SetActive(false);
        if (bigBranches) bigBranches.gameObject.SetActive(false);
    }

    float Rf(float a, float b) => a + (float)gr.NextDouble() * (b - a);
    Vector3 RandV() => new Vector3(Rf(-1, 1), Rf(-1, 1), Rf(-1, 1));

    // 휘어지며 뻗는 가지 하나 + 곁가지 (부드럽게 굽고, 끝으로 갈수록 가늘어짐)
    void AddTwig(Vector3 start, Vector3 dir, float len, float r, int depth, float t0, float minVis, float extraUp)
    {
        var tw = new Twig { len = len, depth = depth, t0 = t0, minVis = minVis };
        tw.dur = depth == 0 ? 0.42f : depth == 1 ? 0.32f : 0.24f;
        int n = Mathf.Max(8, Mathf.RoundToInt(len / 1.1f));
        Vector3 p = start, d = dir;
        Vector3 wob = RandV() * 0.5f;                                   // 가지마다 휘는 방향이 다름
        float ph = Rf(0, 6.28f);
        for (int i = 0; i <= n; i++)
        {
            float f = i / (float)n;
            tw.pts.Add(p);
            tw.rad.Add(Mathf.Lerp(r, r * 0.32f, Mathf.Pow(f, 0.7f)) * (1f + 0.25f * Mathf.Exp(-f * 10f)));   // 밑동이 살짝 굵게
            // 부드럽게 구불 (사인파로 천천히) + 끝 쪽은 하늘로 살짝 들림
            Vector3 bend = (wob + new Vector3(Mathf.Sin(f * 4f + ph), 0, Mathf.Cos(f * 3.3f + ph)) * 0.35f) * (0.6f / n);
            d = (d + bend + Vector3.up * ((depth == 0 ? 0.25f : 0.35f) + extraUp) * f / n).normalized;
            p += d * len / n;
        }
        twigs.Add(tw);
        if (depth >= 2) return;
        int kids = depth == 0 ? Rn(3, 5) : Rn(2, 4);
        for (int c = 0; c < kids; c++)
        {
            float f = Mathf.Lerp(0.3f, 0.92f, (c + Rf(0.1f, 0.9f)) / kids);       // 가지를 따라 고르게 흩어짐
            int idx = Mathf.Clamp(Mathf.RoundToInt(f * n), 1, n - 1);
            Vector3 at = tw.pts[idx];
            Vector3 tan = (tw.pts[idx + 1] - tw.pts[idx - 1]).normalized;
            // 옆으로 벌어지되 너무 위로 솟지 않게 (수평에 가까운 쪽을 선호)
            Vector3 side = Vector3.Cross(tan, Vector3.up); if (side.sqrMagnitude < 1e-3f) side = Vector3.right;
            side = side.normalized * (c % 2 == 0 ? 1f : -1f);
            Vector3 cd = (tan * 0.75f + side * Rf(0.45f, 0.8f) + Vector3.up * Rf(0.05f, 0.3f)).normalized;
            float childT0 = t0 + f * tw.dur * 0.85f + Rf(0f, 0.06f);
            float childMin = (minVis > 0f && f < minVis * 0.85f) ? 0.3f : 0f;   // 이미 보이는 부분에서 나온 곁가지는 묘목 때도 살짝
            AddTwig(at, cd, len * Rf(0.42f, 0.6f) * (1f - f * 0.3f), tw.rad[idx] * 0.72f, depth + 1, childT0, childMin, 0f);
        }
    }
    int Rn(int a, int b) => a + gr.Next(b - a);

    readonly List<Vector3> gv = new List<Vector3>(); readonly List<Vector3> gn = new List<Vector3>(); readonly List<int> gt = new List<int>();

    void UpdateGrowTree(float tg, float lg)
    {
        if (!growRoot) return;
        // 가지: 줄기 단계에서 시작 시점이 제각각인 가지들이 끝으로 쭉 뻗어 나감
        if (Mathf.Abs(tg - lastTg) > 1e-4f)
        {
            lastTg = tg;
            gv.Clear(); gn.Clear(); gt.Clear();
            const int SIDES = 12;
            foreach (var tw in twigs)
            {
                float e = Mathf.Max(tw.minVis, OutCubic((tg - tw.t0) / tw.dur));
                if (e <= 0.001f) continue;
                float vis = tw.len * e, acc = 0f;
                var ring = new List<Vector3>(); var ringR = new List<float>();
                ring.Add(tw.pts[0]); ringR.Add(tw.rad[0]);
                for (int i = 1; i < tw.pts.Count; i++)
                {
                    float seg = Vector3.Distance(tw.pts[i - 1], tw.pts[i]);
                    if (acc + seg >= vis)
                    {
                        float u = (vis - acc) / Mathf.Max(1e-4f, seg);
                        ring.Add(Vector3.Lerp(tw.pts[i - 1], tw.pts[i], u)); ringR.Add(Mathf.Lerp(tw.rad[i - 1], tw.rad[i], u) * 0.9f);
                        break;
                    }
                    acc += seg; ring.Add(tw.pts[i]); ringR.Add(tw.rad[i]);
                }
                if (ring.Count < 2) continue;
                int b0 = gv.Count;
                for (int i = 0; i < ring.Count; i++)
                {
                    Vector3 tan = (ring[Mathf.Min(i + 1, ring.Count - 1)] - ring[Mathf.Max(i - 1, 0)]).normalized;
                    Vector3 ax = Mathf.Abs(Vector3.Dot(tan, Vector3.up)) > 0.9f ? Vector3.right : Vector3.up;
                    Vector3 s1 = Vector3.Cross(tan, ax).normalized, s2 = Vector3.Cross(tan, s1);
                    for (int k = 0; k < SIDES; k++)
                    {
                        float a = k / (float)SIDES * Mathf.PI * 2f;
                        Vector3 o = s1 * Mathf.Cos(a) + s2 * Mathf.Sin(a);
                        gv.Add(ring[i] + o * ringR[i]); gn.Add(o);
                    }
                }
                for (int i = 0; i < ring.Count - 1; i++)
                    for (int k = 0; k < SIDES; k++)
                    {
                        int k2 = (k + 1) % SIDES;
                        int a0 = b0 + i * SIDES + k, a1 = b0 + i * SIDES + k2, c0 = a0 + SIDES, c1 = a1 + SIDES;
                        gt.Add(a0); gt.Add(a1); gt.Add(c0); gt.Add(a1); gt.Add(c1); gt.Add(c0);
                    }
                // 끝을 뾰족하게 닫음
                Vector3 endP = ring[ring.Count - 1], endT = (ring[ring.Count - 1] - ring[ring.Count - 2]).normalized;
                int tip = gv.Count; gv.Add(endP + endT * ringR[ringR.Count - 1] * 1.5f); gn.Add(endT);
                int last = b0 + (ring.Count - 1) * SIDES;
                for (int k = 0; k < SIDES; k++) { gt.Add(last + k); gt.Add(last + (k + 1) % SIDES); gt.Add(tip); }
            }
            growMesh.Clear();
            if (gv.Count > 65000) growMesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            growMesh.SetVertices(gv); growMesh.SetNormals(gn); growMesh.SetTriangles(gt, 0);
            growMesh.RecalculateBounds();
        }
        // 잎: 잎 단계에서 안쪽 가지 끝부터 퐁퐁 피어남
        foreach (var lt in tufts)
        {
            if (!lt.t) continue;
            float x = Mathf.Clamp01((lg - lt.start) / 0.35f);
            lt.t.localScale = lt.s * OutBack(x);
            lt.t.localRotation = lt.r * Quaternion.Euler((1f - x) * 25f, (1f - x) * 70f, 0);
        }
    }

    void SetStage(float rg, float tg, float lg)
    {
        rootG = Mathf.Clamp01(rg); trunkG = Mathf.Clamp01(tg); leafG = Mathf.Clamp01(lg);
        grow = rootG * 0.15f + trunkG * 0.5f + leafG * 0.35f;

        // 전체 크기·굵기: 줄기 단계에서 묘목 → 큰 세계수
        float e = Mathf.SmoothStep(0f, 1f, trunkG);
        float size = Mathf.Lerp(frailScale, grownScale, e);
        float thin = Mathf.Lerp(frailThickness, 1f, OutCubic(trunkG * 1.15f));
        tree.localScale = Vector3.Scale(treeBaseScale, new Vector3(size * thin, size, size * thin));
        // 묘목일 땐 뿌리·밑동이 땅 위로 드러나지 않게 살짝 땅에 묻힘 → 자라면서 올라옴
        tree.position = treeBase - Vector3.up * (frailSink * (1f - e));
        for (int i = 0; i < wideGroups.Count; i++)
            if (wideGroups[i]) wideGroups[i].localScale = Vector3.Scale(wideScales[i], new Vector3(1f / thin, 1f, 1f / thin));
        AnimateParts(trunkG, leafG);
        UpdateGrowTree(trunkG, leafG);

        // 색: 병든 잿빛 → 원래 색. 뿌리는 ①에서 민트빛으로 차오름
        float fade = frailFade * (1f - grow);
        for (int k = 0; k < treeRends.Count; k++)
        {
            var r = treeRends[k];
            if (!r) continue;
            var cols = treeCols[k];
            bool isRoot = rootRends.Contains(r);
            for (int i = 0; i < cols.Length; i++)
            {
                if (cols[i].r < 0) continue;
                Color c = cols[i];
                float gr = c.r * .3f + c.g * .59f + c.b * .11f;
                Color dull = new Color(gr * 1.05f, gr * .95f, gr * .85f, c.a) * 0.7f;     // 병든 잿빛
                Color col = Color.Lerp(c, dull, fade);
                // 뿌리·밑동도 나무 색 그대로 (빛은 '뿌리 빛' 조명으로만 표현)
                col.a = c.a;
                r.GetPropertyBlock(block, i);
                block.SetColor(BaseColorId, col);
                r.SetPropertyBlock(block, i);
            }
        }
        if (lifeLight) lifeLight.intensity = Mathf.Lerp(0f, 9f, grow);
    }

    // ───────────────────────────── 마지막 조각: 세계수 깨우기
    protected override void OnResourcesReady()
    {
        rustle = GilchadaSounds.Noise("바스락", 1.6f, 0.2f, 0.3f, 1.2f, false, 21);
    }

    protected override IEnumerator FinalChallenge(Shard last)
    {
        finalCollectable = false;
        last.t.gameObject.SetActive(false);                        // 하늘에 숨겨 둠
        if (!tree) { last.t.gameObject.SetActive(true); last.t.position = Cam.position + Cam.forward * 6f; finalCollectable = true; yield break; }

        // ① 세계수 공터에 들어올 때까지
        // 입구 연출(GilchadaWalk)이 다 끝난 뒤에 시작 (두 연출이 동시에 카메라를 움직이지 않게)
        while (Flat(Cam.position - treeBase).magnitude > startRadius || (ec && (!ec.enabled || !ec.MovementEnabled))) yield return null;
        yield return new WaitForSeconds(0.8f);

        // ② 조작을 멈추고, 숲 분위기를 넘겨받아 밝은 민트빛 안개로
        var walk = FindAnyObjectByType<GilchadaWalk>();
        if (walk) walk.enabled = false;
        if (ec) ec.enabled = false;
        cameraCollision = false;                                    // 충돌로 카메라를 밀어내면 덜덜 떨림 → 연출 중엔 끔
        atmo = FindAnyObjectByType<ForestAtmosphere>();
        if (atmo) atmo.enabled = false;
        float sky = 0f;                                             // 0 = 지금 분위기, 1 = 밝게 열린 공터
        var cam = Cam;
        var camC = cam.GetComponent<Camera>();
        float fov0 = camC ? camC.fieldOfView : 60f;

        float hFinal = treeHeight * grownScale;
        float h0 = treeHeight * frailScale;                         // 묘목 높이
        Vector3 back = Flat(cam.position - treeBase); back = back.sqrMagnitude > 1e-3f ? back.normalized : Vector3.back;
        float angle0 = Mathf.Atan2(back.x, back.z) * Mathf.Rad2Deg;
        float near = Mathf.Max(7f, h0 * 1.3f);                      // 묘목 가까이
        float far = clearingEdge - 2.5f;                            // 공터 안쪽 끝
        float CurH() => treeHeight * Mathf.Lerp(frailScale, grownScale, Mathf.SmoothStep(0f, 1f, trunkG));

        // 카메라 자리: ① 묘목 앞 땅 가까이 → ② 나무가 자라는 만큼 뒤로 + 위로 → ③ 꼭대기 위에서 내려다봄
        Vector3 CamAt(float yaw)
        {
            float outT = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.5f, trunkG));
            float upT = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, 1f, trunkG));
            Vector3 dir = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            Vector3 p = treeBase + dir * Mathf.Lerp(near, far, outT);
            float ground = SmoothGround(p.x, p.z);
            p.y = Mathf.Lerp(ground + 1.4f, treeBase.y + hFinal * camHeight, upT);
            return p;
        }
        Vector3 LookAt()
        {
            float upT = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, 1f, trunkG));
            float low = Mathf.Lerp(h0 * 0.35f, CurH() * 0.6f, trunkG);   // 처음엔 뿌리·묘목, 자랄수록 위쪽
            return treeBase + Vector3.up * Mathf.Lerp(low, hFinal * lookHeight, upT);
        }

        // 묘목 앞으로 (짧게)
        Vector3 camTo = CamAt(angle0), look = LookAt();
        Quaternion rotTo = Quaternion.LookRotation(look - camTo, Vector3.up);
        Vector3 p0 = cam.position; Quaternion r0 = cam.rotation;
        CollectOccluderCandidates();
        for (float t = 0; t < 2.2f; t += Time.deltaTime)
        {
            float e = EaseInOut(t / 2.2f);
            cam.position = Vector3.Lerp(p0, camTo, e);
            cam.rotation = Quaternion.Slerp(r0, rotTo, e);
            MarkCam();
            if (camC) camC.fieldOfView = Mathf.Lerp(fov0, camFov, e);
            sky = Mathf.Max(sky, e * 0.6f); DriveSky(sky);
            HideOccluders(cam.position, look);
            yield return null;
        }
        MakeLife();
        EnsureHandTracker();
        ShowCamView(true);
        float ang = angle0, idle = 0f, ringCool = 0f, soundCool = 0f, vel = 0f;

        // ── ① 뿌리: 손바닥을 앞으로 내밀고 있기
        ShowMessage("손바닥을 앞으로 내밀어\n뿌리에 빛을 채워 주세요", 999f);
        float rootGoal = 0f;
        while (rootG < 0.995f)
        {
            bool push = HandPushed() || DebugKey();
            if (push) { rootGoal = Mathf.Min(1f, rootGoal + Time.deltaTime / Mathf.Max(0.5f, rootSeconds)); idle = 0f; }
            else idle += Time.deltaTime;
            if (idle > idleHelpSeconds) rootGoal = Mathf.Min(1f, rootGoal + Time.deltaTime * 0.15f);
            float rg = Mathf.SmoothDamp(rootG, rootGoal, ref vel, 0.4f);
            if (rootGoal >= 1f && rg > 0.99f) rg = 1f;
            SetStage(rg, 0f, 0f);
            if (push) { ringCool -= Time.deltaTime; if (ringCool <= 0f) { StartCoroutine(GroundRing(0.6f)); ringCool = 0.8f; } }
            if (rootLight) rootLight.intensity = rootG * 6f;
            SetSpiral(push ? 50f : 5f, 0f);
            Stay(cam, ang, CamAt(ang), LookAt()); DriveSky(sky);
            yield return null;
        }
        Burst(treeBase + Vector3.up * 0.8f, 2f, 120);
        Play(collectClip, 0.8f, 0.9f);

        // ── ② 줄기: 손을 천천히 위로 올리면 빛이 줄기를 타고 올라가며 자람
        ShowMessage("이제 손을 천천히 위로 올려 보세요", 999f);
        float trunkGoal = 0f; vel = 0f; idle = 0f;
        while (trunkG < 0.995f)
        {
            float hh = HandHeight();                                   // 0 = 아래, 1 = 위 (손이 없으면 -1)
            bool key = DebugKey();
            float before = trunkGoal;
            if (hh >= 0f) trunkGoal = Mathf.Max(trunkGoal, Mathf.Min(hh, trunkGoal + Time.deltaTime * 0.6f));   // 올린 만큼만, 너무 빠르진 않게
            if (key) trunkGoal = Mathf.Min(1f, trunkGoal + Time.deltaTime / Mathf.Max(0.5f, trunkSeconds));
            if (trunkGoal > before + 1e-4f) idle = 0f; else idle += Time.deltaTime;
            if (idle > idleHelpSeconds) trunkGoal = Mathf.Min(1f, trunkGoal + Time.deltaTime * 0.08f);
            if (trunkGoal > 0.97f) trunkGoal = 1f;
            float tg = Mathf.SmoothDamp(trunkG, trunkGoal, ref vel, 0.7f);
            if (trunkGoal >= 1f && tg > 0.99f) tg = 1f;
            bool moving = tg > trunkG + 1e-4f;
            SetStage(1f, tg, 0f);
            ClimbLight(tg, CurH());
            if (moving) { soundCool -= Time.deltaTime; if (soundCool <= 0f) { Play(rustle, 0.6f, Random.Range(0.85f, 1.1f)); soundCool = 1.4f; } }
            SetSpiral(moving ? 140f : 10f, tg);
            sky = Mathf.Max(sky, 0.6f + 0.25f * trunkG); DriveSky(sky);
            ang += Time.deltaTime * (moving ? 2f : 0.6f);
            Stay(cam, ang, CamAt(ang), LookAt());
            yield return null;
        }
        ClimbLight(-1f, 0f);
        Burst(treeBase + Vector3.up * hFinal * 0.85f, hFinal * 0.15f, 120);

        // ── ③ 잎: 손을 펴고 흔들면 가지 끝마다 잎이 피어남
        ShowMessage("손을 작게 살랑살랑 흔들어\n잎을 틔워 주세요", 999f);
        float leafGoal = 0f; vel = 0f; idle = 0f; ringCool = 0f;
        Vector2 lastPalm = new Vector2(-1f, -1f);
        while (leafG < 0.995f)
        {
            var h = SeenHand();
            float wave = 0f;
            if (h != null)
            {
                Vector2 palm = h[9];                                    // 손바닥 가운데
                if (lastPalm.x >= 0f) wave = Mathf.Min(Vector2.Distance(palm, lastPalm), 0.1f);   // 한 번에 너무 크게 튄 건 무시
                lastPalm = palm;
            }
            else lastPalm = new Vector2(-1f, -1f);
            float before = leafGoal;
            leafGoal = Mathf.Min(1f, leafGoal + wave / Mathf.Max(0.5f, waveAmount));
            if (DebugKey()) leafGoal = Mathf.Min(1f, leafGoal + Time.deltaTime / Mathf.Max(0.5f, leafSeconds));
            if (leafGoal > before + 1e-4f) idle = 0f; else idle += Time.deltaTime;
            if (idle > idleHelpSeconds) leafGoal = Mathf.Min(1f, leafGoal + Time.deltaTime * 0.1f);
            if (leafGoal > 0.97f) leafGoal = 1f;
            float lg = Mathf.SmoothDamp(leafG, leafGoal, ref vel, 0.5f);
            if (leafGoal >= 1f && lg > 0.99f) lg = 1f;
            bool blooming = lg > leafG + 1e-4f;
            SetStage(1f, 1f, lg);
            if (blooming)
            {
                ringCool -= Time.deltaTime;
                if (ringCool <= 0f) { LeafPuffs(4); ringCool = 0.25f; }
                soundCool -= Time.deltaTime; if (soundCool <= 0f) { Play(rustle, 0.5f, Random.Range(1.0f, 1.3f)); soundCool = 1.1f; }
            }
            SetSpiral(blooming ? 60f : 12f, 1f);
            sky = Mathf.Max(sky, 0.85f + 0.15f * leafG); DriveSky(sky);
            ang += Time.deltaTime * 0.8f;
            Stay(cam, ang, CamAt(ang), LookAt());
            yield return null;
        }

        ShowCamView(false);
        // 다 자람: 빛 고리 크게, 잎빛이 흩날림
        StartCoroutine(GroundRing(2.2f));
        Burst(treeBase + Vector3.up * hFinal * 0.75f, hFinal * 0.25f, 220);
        SetSpiral(25f, 1f);
        if (fallLeaves) fallLeaves.Play();
        Play(collectClip, 1f, 0.7f);
        ShowMessage("세계수가 깨어났어요", 4f);
        for (float t = 0; t < 1.8f; t += Time.deltaTime) { Stay(cam, ang, CamAt(ang), LookAt()); DriveSky(1f); yield return null; }   // 잠깐 멈춰서 감상

        // ④ 땅으로 내려와 다 자란 세계수를 올려다보는 자리에서 화면 고정
        //    (원래 서 있던 자리는 커진 뿌리 속일 수 있어서, 뿌리 바깥 같은 방향으로)
        float endDist = far;                                            // 공터 끝 (둘레 숲 나무 사이로 나가지 않게)
        Vector3 endP = treeBase + back * endDist; endP.y = SmoothGround(endP.x, endP.z) + 5f;
        Vector3 endLook = treeBase + Vector3.up * hFinal * 0.5f;
        Quaternion endR = Quaternion.LookRotation(endLook - endP, Vector3.up);
        // 이어서 움직이지 않고, 화면이 살짝 깜빡이는 사이에 바로 플레이어 시점으로
        yield return FadeScreen(Color.black, 0.25f, 0.15f, 0.35f, () =>
        {
            cam.SetPositionAndRotation(endP, endR);
            MarkCam();
            lookAtEnd = endLook;
            HideNearIncludingTree(endP, 14f);                      // 눈앞을 가리는 뿌리 이끼·버섯 덩어리 숨기기
            if (camC) camC.fieldOfView = Mathf.Max(fov0 + 18f, 78f);   // 넓게 → 수관까지 한눈에
            HideOccluders(endP, endLook);
            DriveSky(1f);
        });
        cam.SetPositionAndRotation(endP, endR);
        MarkCam();
        HideOccluders(endP, endLook);
        yield return new WaitForSeconds(0.4f);

        // ⑤ 눈앞에 마지막 조각이 뿅 나타나서 쏙 들어옴
        Vector3 front = cam.position + cam.forward * 2.6f - cam.up * 0.6f;   // 나무를 가리지 않게 화면 아래쪽
        last.t.position = front;
        last.t.gameObject.SetActive(true);
        if (last.beam) last.beam.gameObject.SetActive(false);
        Burst(front, 1.2f, 120);
        Play(collectClip, 1f, 1.2f);
        for (float t = 0; t < 0.45f; t += Time.deltaTime)
        {
            float x = t / 0.45f;
            last.t.localScale = Vector3.one * 0.7f * OutBack(x);
            DriveSky(1f);
            yield return null;
        }
        last.t.localScale = Vector3.one * 0.7f;
        yield return new WaitForSeconds(0.7f);
        finalCollectable = true;                                   // 바로 앞이라 쏙 흡수됨
    }

    // 연출 중엔 카메라 위치를 이 스크립트가 마지막에 확정 (다른 스크립트가 건드려 덜덜 떨리지 않게)
    bool camDrive; Vector3 camPos; Quaternion camRot;
    void MarkCam() { var c = Cam; if (!c) return; camDrive = true; camPos = c.position; camRot = c.rotation; }
    ForestAtmosphere atmoRef; bool skyOpened;
    protected override void LateUpdate()
    {
        base.LateUpdate();
        var c = Cam;
        // 입구 연출 대신: 공터에 들어서면 하늘이 열리기 시작
        if (!skyOpened && c && tree && atmoRef && Flat(c.position - treeBase).magnitude < startRadius + 4f) { atmoRef.Reveal(); skyOpened = true; }
        if (camDrive && c) c.SetPositionAndRotation(camPos, camRot);
        UpdateCamView();
    }

    // 카메라를 목표 자리로 부드럽게 (멀미 나지 않게 느리게 따라감)
    void Stay(Transform cam, float ang, Vector3 cp, Vector3 lk)
    {
        // 다른 스크립트가 이번 프레임에 카메라를 움직였어도, 내가 지난번에 정한 자리에서 이어감 (떨림 방지)
        Vector3 from = camDrive ? camPos : cam.position;
        Quaternion fromR = camDrive ? camRot : cam.rotation;
        Vector3 pos = Vector3.Lerp(from, cp, Time.deltaTime * 1.6f);
        Quaternion rot = Quaternion.Slerp(fromR, Quaternion.LookRotation(lk - pos, Vector3.up), Time.deltaTime * 1.6f);
        cam.SetPositionAndRotation(pos, rot);
        MarkCam();
        HideOccluders(pos, lk);
    }

    // ② 줄기를 타고 올라가는 빛 (손 높이만큼)
    Transform climb; Light climbLight;
    void ClimbLight(float t, float h)
    {
        if (t < 0f) { if (climb) StartCoroutine(FadeOutClimb()); return; }
        if (!climb)
        {
            climb = Part(transform, "줄기 타고 오르는 빛", quadMesh, glowMat, Vector3.one * 3f);
            SetGlow(climb.GetComponent<Renderer>(), new Color(0.55f, 1f, 0.85f) * 3f, radialTex);
            climbLight = climb.gameObject.AddComponent<Light>();
            climbLight.type = LightType.Point; climbLight.color = new Color(0.55f, 1f, 0.85f); climbLight.range = 18f; climbLight.intensity = 5f; climbLight.shadows = LightShadows.None;
            var tr = climb.gameObject.AddComponent<TrailRenderer>();
            tr.time = 1.2f; tr.minVertexDistance = 0.1f; tr.widthMultiplier = 1.4f;
            tr.widthCurve = new AnimationCurve(new Keyframe(0, 1), new Keyframe(1, 0));
            tr.sharedMaterial = partMat;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(new Color(0.6f, 1f, 0.9f), 0), new GradientColorKey(shardColor, 1) },
                      new[] { new GradientAlphaKey(0.9f, 0), new GradientAlphaKey(0, 1) });
            tr.colorGradient = g;
        }
        // 줄기 둘레를 휘감으며 위로
        float y = Mathf.Lerp(0.5f, h * 0.92f, t);
        float a = t * 9f;
        float r = treeRadius * 0.12f * Mathf.Lerp(frailThickness, 1f, t) * Mathf.Lerp(1f, 0.6f, t);
        climb.position = treeBase + new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
        var cam = Cam; if (cam) Billboard(climb, cam, false);
        climb.localScale = Vector3.one * Mathf.Lerp(2f, 4f, t) * (1f + 0.1f * Mathf.Sin(Time.time * 6f));
    }

    IEnumerator FadeOutClimb()
    {
        var c = climb; climb = null;
        var l = climbLight;
        for (float t = 0; t < 0.8f && c; t += Time.deltaTime)
        {
            c.localScale *= 0.96f;
            if (l) l.intensity = 5f * (1f - t / 0.8f);
            yield return null;
        }
        if (c) Destroy(c.gameObject);
    }

    // ③ 잎이 피어날 때 수관 곳곳에서 퐁퐁 터지는 잎빛
    void LeafPuffs(int n)
    {
        float hNow = treeHeight * grownScale;
        float rad = treeRadius * grownScale * 0.6f * Mathf.Lerp(0.5f, 1f, leafG);
        for (int i = 0; i < n; i++)
        {
            Vector2 c = Random.insideUnitCircle * rad;
            Vector3 p = treeBase + new Vector3(c.x, hNow * Random.Range(0.72f, 0.95f), c.y);
            Burst(p, 0.6f, 14);
        }
    }

    void SetSpiral(float rate, float t)
    {
        if (!spiral) return;
        var em = spiral.emission; em.rateOverTime = rate;
        var vel = spiral.velocityOverLifetime;
        float h = treeHeight * Mathf.Lerp(frailScale, grownScale, Mathf.SmoothStep(0f, 1f, trunkG));
        vel.y = new ParticleSystem.MinMaxCurve(h / 5f, h / 3.5f);
        var sh = spiral.shape; sh.radius = Mathf.Max(1f, treeRadius * 0.3f * Mathf.Lerp(frailScale, grownScale, trunkG));
    }

    // 숲 분위기: 공터의 밝은 안개빛으로 + 자랄수록 안개가 걷히고 환해짐
    ForestAtmosphere atmo;
    void DriveSky(float k)
    {
        if (!atmo) return;
        atmo.Apply(1f, Time.time);                                   // 밝게 열린 공터 분위기
        RenderSettings.fogDensity *= Mathf.Lerp(1f, 0.45f, grow);   // 자랄수록 안개가 걷힘
        float boost = Mathf.Lerp(1f, 1.35f, grow);
        RenderSettings.ambientSkyColor *= boost;
        RenderSettings.ambientEquatorColor *= boost;
        if (atmo.spiritLight) atmo.spiritLight.intensity *= Mathf.Lerp(1f, 3f, grow);
        if (atmo.warmLights != null) foreach (var w in atmo.warmLights) if (w) w.intensity *= Mathf.Lerp(0.7f, 1.4f, grow);
    }

    // 땅에서 퍼지는 민트빛 고리
    Texture2D ringTex;
    IEnumerator GroundRing(float size = 1f)
    {
        if (!ringTex)
        {
            const int N = 128;
            ringTex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float u = (x + .5f) / N * 2 - 1, v = (y + .5f) / N * 2 - 1, r = Mathf.Sqrt(u * u + v * v);
                    float a = Mathf.Exp(-Mathf.Pow((r - .8f) / .07f, 2)) + .3f * Mathf.Exp(-Mathf.Pow((r - .8f) / .2f, 2));
                    ringTex.SetPixel(x, y, new Color(1, 1, 1, r > 1 ? 0 : Mathf.Clamp01(a)));
                }
            ringTex.Apply();
        }
        var q = Part(transform, "빛 고리", quadMesh, glowMat, Vector3.one);
        q.position = treeBase + Vector3.up * 0.3f;
        q.rotation = Quaternion.Euler(90, 0, 0);
        var rr = q.GetComponent<Renderer>();
        Color c = new Color(0.45f, 1f, 0.85f);
        float r0 = treeRadius * 0.3f, r1 = (treeRadius * grownScale + 10f) * size;
        for (float t = 0; t < 2.2f; t += Time.deltaTime)
        {
            float u = t / 2.2f;
            q.localScale = Vector3.one * Mathf.Lerp(r0, r1, 1 - (1 - u) * (1 - u)) * 2f;
            SetGlow(rr, c * (2.2f * (1 - u)), ringTex);
            yield return null;
        }
        Destroy(q.gameObject);
    }

    // ───────────────────────────── 카메라 앞을 가리는 나무·덤불 잠깐 숨기기
    readonly List<Renderer> occCand = new List<Renderer>();
    readonly HashSet<Renderer> hidden = new HashSet<Renderer>();

    void CollectOccluderCandidates()
    {
        occCand.Clear();
        foreach (var root in gameObject.scene.GetRootGameObjects())
            foreach (var r in root.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled || r is ParticleSystemRenderer || r is TrailRenderer) continue;
                if (r.transform.IsChildOf(transform)) continue;              // 빛 조각
                if (tree && r.transform.IsChildOf(tree)) continue;           // 세계수 자신
                var b = r.bounds.size;
                if (b.x > 150f || b.z > 150f) continue;                      // 땅·하늘
                occCand.Add(r);
            }
    }

    // 마지막 화면: 카메라 가까이 있는 건 세계수 조각(뿌리 이끼·버섯 등)이어도 숨김 (몸통은 남김)
    Vector3 lookAtEnd;
    void HideNearIncludingTree(Vector3 at, float radius)
    {
        if (!tree) return;
        foreach (var r in tree.GetComponentsInChildren<Renderer>())
        {
            if (!r.enabled || r is ParticleSystemRenderer) continue;
            if (r.name == "몸통" || r.name == "자라는 가지") continue;
            if (growRoot && r.transform.IsChildOf(growRoot)) continue;           // 새로 피어난 잎은 숨기지 않음
            var b = r.bounds;
            float hit;
            bool onLine = b.IntersectRay(new Ray(at, (lookAtEnd - at).normalized), out hit) && hit < Vector3.Distance(at, lookAtEnd) * 0.6f;
            if (b.SqrDistance(at) < radius * radius || onLine) { r.enabled = false; hidden.Add(r); }
        }
        foreach (var r in occCand)
            if (r && r.enabled && r.bounds.SqrDistance(at) < radius * radius) HideWhole(r);
    }

    // 나무 한 그루의 일부만 숨기면 잎 없는 버섯 모양처럼 이상해 보여서, 그 나무(덤불) 통째로 숨김
    static readonly string[] wholeNames = { "고목", "활엽수", "침엽수", "덤불", "고사리 (흔들림)" };
    void HideWhole(Renderer r)
    {
        Transform t = r.transform, top = null;
        for (var x = t; x; x = x.parent)
            if (System.Array.IndexOf(wholeNames, x.name) >= 0) { top = x; break; }
        if (top)
        {
            foreach (var rr in top.GetComponentsInChildren<Renderer>())
                if (rr.enabled) { rr.enabled = false; hidden.Add(rr); }
        }
        else { r.enabled = false; hidden.Add(r); }
    }

    void HideOccluders(Vector3 from, Vector3 to)
    {
        Vector3 d = to - from; float len = d.magnitude;
        if (len < 0.01f) return;
        var ray = new Ray(from, d / len);
        foreach (var r in occCand)
        {
            if (!r || hidden.Contains(r)) continue;
            var b = r.bounds;
            b.Expand(1.5f);
            float hit;
            bool near = b.SqrDistance(from) < 49f;                           // 카메라 바로 옆 7m 안
            if (near || (b.IntersectRay(ray, out hit) && hit < len - treeRadius * 0.5f))
                HideWhole(r);
        }
    }

    // 손 인식은 세계수 깨우기가 시작될 때 이 씬에서 켬
    // (씬이 시작될 때 켜면, 넘어오는 중인 별우주 손 인식과 웹캠이 겹쳐서 인식이 안 될 수 있음)
    void EnsureHandTracker()
    {
        if (!autoHandTracker || HandTracker.Instance) return;
        var go = new GameObject("[실행 중] 손 인식");
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, gameObject.scene);
        go.AddComponent<HandTracker>().showPreview = showHandPreview;
    }

    // 오른쪽 아래 웹캠 화면 (다른 단어 공간과 같은 자리)
    GameObject camView; RawImage camImg; Text camText;
    void ShowCamView(bool on)
    {
        if (!on) { if (camView) camView.SetActive(false); return; }
        if (!camView)
        {
            camView = new GameObject("오른쪽 아래 웹캠", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            camView.transform.SetParent(transform, false);
            var cv = camView.GetComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 95;
            var sc = camView.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 0.5f;
            var frame = new GameObject("테두리", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            frame.SetParent(camView.transform, false);
            frame.anchorMin = frame.anchorMax = frame.pivot = new Vector2(1, 0);
            frame.anchoredPosition = new Vector2(-28, 70); frame.sizeDelta = new Vector2(336, 252);
            frame.GetComponent<Image>().color = new Color(0.02f, 0.05f, 0.04f, 0.6f);
            camImg = new GameObject("웹캠", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            var ir = camImg.rectTransform; ir.SetParent(frame, false);
            ir.anchorMin = Vector2.zero; ir.anchorMax = Vector2.one; ir.offsetMin = new Vector2(4, 4); ir.offsetMax = new Vector2(-4, -4);
            camImg.uvRect = new UnityEngine.Rect(1, 0, -1, 1);                     // 거울처럼 좌우 뒤집기
            camImg.raycastTarget = false;
            camText = new GameObject("상태", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            var tr = camText.rectTransform; tr.SetParent(camView.transform, false);
            tr.anchorMin = tr.anchorMax = tr.pivot = new Vector2(1, 0);
            tr.anchoredPosition = new Vector2(-28, 30); tr.sizeDelta = new Vector2(336, 36);
            camText.font = Font.CreateDynamicFontFromOSFont("Malgun Gothic", 22); camText.fontSize = 22;
            camText.alignment = TextAnchor.MiddleCenter; camText.color = new Color(0.85f, 1f, 0.92f); camText.raycastTarget = false;
        }
        camView.SetActive(true);
    }

    void UpdateCamView()
    {
        if (!camView || !camView.activeSelf) return;
        var tex = HandTracker.CameraTexture;
        camImg.texture = tex;
        camImg.color = tex ? Color.white : new Color(1, 1, 1, 0.1f);
        if (!tex) camText.text = "손 인식 준비 중… (스페이스바로도 돼요)";
        else if (SeenHand() == null) camText.text = "손을 웹캠에 보여 주세요";
        else camText.text = leafG > 0f || trunkG >= 0.995f ? "살랑살랑~ 좋아요" : rootG < 0.995f ? (HandPushed() ? "그대로! 빛이 차올라요" : "손바닥을 앞으로 내밀어요") : "천천히 위로~";
    }

    static Vector3[] SeenHand()
    {
        var h = HandTracker.Hand;
        if (h == null || h.Length < 21 || Time.time - HandTracker.LastSeen > 0.3f) return null;
        return h;
    }

    // 손가락을 펴고 있는지 (손끝이 마디보다 손목에서 멀리)
    static bool HandOpen(Vector3[] h)
    {
        int open = 0;
        int[] tips = { 8, 12, 16, 20 }, mcps = { 5, 9, 13, 17 };
        for (int i = 0; i < 4; i++)
        {
            float dt = Vector2.Distance(h[tips[i]], h[0]), dm = Vector2.Distance(h[mcps[i]], h[0]);
            if (dt > dm * 1.25f) open++;
        }
        return open >= 2;
    }

    // ① 손바닥을 앞으로 내밀었는지: 편 손이 화면에서 크게 보임
    bool HandPushed()
    {
        var h = SeenHand();
        if (h == null || !HandOpen(h)) return false;
        float size = Vector2.Distance(h[0], h[9]);          // 손목 ~ 가운뎃손가락 마디
        return size > pushSize;
    }

    // ② 손 높이 (0 = 아래, 1 = 위). 손이 안 보이면 -1
    float HandHeight()
    {
        var h = SeenHand();
        if (h == null) return -1f;
        return Mathf.Clamp01(Mathf.InverseLerp(raiseBottom, raiseTop, h[0].y));
    }

    static bool DebugKey()
    {
#if ENABLE_INPUT_SYSTEM
        var k = UnityEngine.InputSystem.Keyboard.current;
        if (k != null && k.spaceKey.isPressed) return true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKey(KeyCode.Space)) return true;
#endif
        return false;
    }

    // 세계수를 감싸는 생명의 빛 + 줄기를 휘감아 오르는 빛 + 다 자라면 흩날리는 잎빛
    ParticleSystem spiral, fallLeaves;
    Light rootLight;
    void MakeLife()
    {
        float hFinal = treeHeight * grownScale;
        var lgo = new GameObject("세계수 생명빛");
        lgo.transform.SetParent(transform, false);
        lgo.transform.position = treeBase + Vector3.up * hFinal * 0.6f;
        lifeLight = lgo.AddComponent<Light>();
        lifeLight.type = LightType.Point; lifeLight.color = new Color(0.6f, 1f, 0.85f);
        lifeLight.range = hFinal * 1.6f; lifeLight.intensity = 0f; lifeLight.shadows = LightShadows.None;

        // ① 뿌리에 차오르는 빛
        var rgo = new GameObject("뿌리 빛");
        rgo.transform.SetParent(transform, false);
        rgo.transform.position = treeBase + Vector3.up * 1.2f;
        rootLight = rgo.AddComponent<Light>();
        rootLight.type = LightType.Point; rootLight.color = new Color(0.45f, 1f, 0.85f);
        rootLight.range = 16f; rootLight.intensity = 0f; rootLight.shadows = LightShadows.None;

        // 줄기를 나선으로 휘감아 오르는 민트·연두 빛
        spiral = Particles("세계수 휘감는 빛", treeBase, 3000);
        var main = spiral.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(4f, 6f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.35f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.55f, 1f, 0.8f) * 2.2f, shardColor * 2.2f);
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        var sh = spiral.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = Mathf.Max(2f, treeRadius * 0.35f); sh.radiusThickness = 0.2f;
        sh.rotation = new Vector3(90, 0, 0);
        var vel = spiral.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.Local;
        vel.x = new ParticleSystem.MinMaxCurve(0f, 0f); vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
        vel.y = new ParticleSystem.MinMaxCurve(hFinal / 5f, hFinal / 3.5f);
        vel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f); vel.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f);
        vel.orbitalY = new ParticleSystem.MinMaxCurve(0.9f, 1.4f);
        vel.radial = new ParticleSystem.MinMaxCurve(0.1f, 0.2f);
        var em = spiral.emission; em.rateOverTime = 12f;
        spiral.Play();

        // 다 자라면 가지 끝에서 천천히 흩날리는 잎빛
        fallLeaves = Particles("흩날리는 잎빛", treeBase + Vector3.up * hFinal * 0.8f, 800);
        var fm = fallLeaves.main;
        fm.startLifetime = new ParticleSystem.MinMaxCurve(5f, 8f);
        fm.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.8f);
        fm.startSize = new ParticleSystem.MinMaxCurve(0.15f, 0.4f);
        fm.gravityModifier = 0.02f;
        fm.startColor = new ParticleSystem.MinMaxGradient(new Color(0.7f, 1f, 0.5f) * 1.8f, new Color(1f, 0.9f, 0.55f) * 1.8f);
        var fs = fallLeaves.shape; fs.shapeType = ParticleSystemShapeType.Sphere; fs.radius = treeRadius * grownScale * 0.8f;
        var fe = fallLeaves.emission; fe.rateOverTime = 40f;
        var noise = fallLeaves.noise; noise.enabled = true; noise.strength = 0.6f; noise.frequency = 0.3f;
        fallLeaves.Stop();
    }

    ParticleSystem Particles(string name, Vector3 at, int max)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        go.transform.position = at;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main; main.loop = true; main.maxParticles = max; main.playOnAwake = false;
        var col = ps.colorOverLifetime; col.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                     new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.15f), new GradientAlphaKey(1, 0.7f), new GradientAlphaKey(0, 1) });
        col.color = grad;
        var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = partMat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return ps;
    }

    protected override void OnFinalCollected()
    {
        if (tree && grow < 1f) SetStage(1f, 1f, 1f);
    }
}
