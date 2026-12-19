// =====================================================================
//  NonteulWalkAssist.cs — 걷기 도우미 + 글자 빛 테두리 + 전망 정자
//
//  지금까지 만든 것은 하나도 건드리지 않고 「공간」에 이 스크립트만 더 붙여요.
//
//  [버튼으로 만드는 것]
//   B) 글자 빛 테두리 : 땅에 눕혀진 자모 12개 둘레를 따라 낮게 빛나는 띠를 세워요.
//                      노을 속에서 눈높이로 봐도 글자 모양이 또렷해요.
//   A) 전망 정자      : 작은 정자와 가운데 빛 디딤판. 디딤판에 서면 하늘 높이 떠올라
//                      "논틀밭틀" 단어 전체를 내려다본 뒤 제자리로 내려와요.
//
//  [플레이할 때 저절로]
//   · 풀·덤불은 지나갈 수 있게 (돌담·집·나무 줄기는 그대로 막혀요)
//   · ㄹ 길 → 꽃길 → 계단 아래 흙길 구간에만 "살짝" 제한:
//     길 폭보다 조금 넓게는 자유롭게 걷고, 더 벗어나면 고무줄처럼 길 쪽으로 살살 당겨요.
//     계단을 다 내려와 마을에 들어서면 완전히 자유예요.
//  ※ ㄹ길·마을 스크립트의 "Lock To Path"(딱 붙잡기)는 플레이할 때 자동으로 꺼요.
// =====================================================================
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

[DefaultExecutionOrder(10010)]
public class NonteulWalkAssist : MonoBehaviour
{
    [Header("걷기 (플레이할 때)")]
    [Tooltip("풀·덤불·꽃은 지나갈 수 있게")] public bool grassPassable = true;
    [Tooltip("ㄹ 길과 이어지는 흙길에만 살짝 제한")] public bool softPath = true;
    [Tooltip("길 폭 밖으로 이만큼(m)까지는 자유롭게 걸어요")] [Range(0.3f, 4f)] public float freeMargin = 1.2f;
    [Tooltip("더 벗어나면 길 쪽으로 당기는 힘 (클수록 세게)")] [Range(1f, 20f)] public float pullBack = 6f;

    [Header("B) 글자 빛 테두리")]
    [Tooltip("빛 띠 높이 (m)")] [Range(0.1f, 1f)] public float glowHeight = 0.35f;
    [Tooltip("글자에서 띄우는 거리 (m)")] [Range(0f, 0.6f)] public float glowOffset = 0.15f;
    [ColorUsage(false, true)] public Color glowColor = new Color(1.6f, 1.15f, 0.55f, 1f);
    [Tooltip("플레이할 때 빛 밝기 (0 = 꺼짐, 1 = 만든 그대로) — 다시 만들 필요 없이 바로 적용")] [Range(0f, 1f)] public float glowStrength = 1f;
    [Tooltip("처음 글자 장면 동안은 빛을 꺼 두고, 걷기 시작하면 천천히 켜요")] public bool hideGlowAtIntro = true;
    [Tooltip("빛이 켜지는 데 걸리는 시간 (초)")] [Range(0.5f, 8f)] public float glowFadeIn = 3f;

    [Header("A) 전망 정자")]
    [Tooltip("정자 자리 (「공간」 기준 x, z) — 만든 뒤 Scene 창에서 끌어서 옮겨도 돼요")] public Vector2 lookoutPos = new Vector2(-6.5f, 25.5f);
    [Tooltip("떠오르는 높이 (m)")] [Range(10f, 60f)] public float viewHeight = 30f;
    [Tooltip("글자 가운데에서 뒤로 물러나는 거리 (m)")] [Range(0f, 50f)] public float viewBack = 24f;
    [Tooltip("내려다보는 방향을 돌리기 (도) — 글자가 거꾸로 보이면 180")] [Range(-180f, 180f)] public float viewYaw = 0f;
    [Tooltip("하늘에 머무는 시간 (초)")] [Range(2f, 12f)] public float holdSeconds = 4.5f;
    [Tooltip("하늘에서 단어와 뜻 글자를 띄울지 (기본: 안 띄움)")] public bool showWordText = false;

    [Header("처음 글자 장면")]
    [Tooltip("처음 글자 장면에서 자모를 스스로 빛나게 해서 또렷하게")] public bool brightenIntroLetters = true;
    [Tooltip("자모 밝기 (0 = 원래대로)")] [Range(0f, 3f)] public float introLetterGlow = 0.8f;
    [Tooltip("켜면 걷기 시작한 뒤에도 자모를 밝게 둬요")] public bool keepLettersBright = false;

    [Header("정자 안내 문구")]
    [Tooltip("정자에 가까워지면 화면에 안내 문구를 띄워요")] public bool lookoutHint = true;
    [Tooltip("정자에서 이 거리(m) 안으로 들어오면 문구가 떠요")] [Range(4f, 40f)] public float hintRadius = 14f;
    [Tooltip("ㄹ 길 → 꽃길 → 흙길 전체 중 어디쯤에서 문구를 띄울지 (0 = 시작, 0.5 = 중간, 1 = 끝)")] [Range(0f, 1f)] public float hintAtProgress = 0.5f;
    [Tooltip("문구가 떠 있는 시간 (초)")] [Range(2f, 15f)] public float hintSeconds = 6f;
    [TextArea(2, 4)] public string hintText = "왼쪽의 불을 따라가다 보면 보이는 정자로 가면\n논을 이루고 있는 자음·모음을 볼 수 있어요";

    [Header("정자 가는 길")]
    [Tooltip("계단 아래 흙길 끝에서 정자까지 흙길과 빛 디딤돌을 놓아요")] public bool lookoutPath = true;
    [Tooltip("길 반폭 (m)")] [Range(0.3f, 1.2f)] public float pathHalf = 0.6f;
    [Tooltip("빛 디딤돌 간격 (m)")] [Range(0.6f, 4f)] public float lightSpacing = 1.6f;

    const string FOLDER = "Assets/논틀밭틀_생성";
    const string OUT = "Assets/논틀밭틀_생성/걷기도우미";
    const string ROOT_NAME = "논틀밭틀_빛 테두리·전망 정자 (자동 생성)";
    const string TERRACE_ROOT = "논틀밭틀_계단 다원 (자동 생성)";
    const string WORD = "논틀밭틀", MEANING = "논두렁이나 밭두렁을 따라 난 꼬불꼬불하고 좁은 길";

    // 자모 자리 (진짜 논 스크립트와 같은 값, 「공간」 기준)
    static readonly float[,] FINAL = {
        {-10f,-8f,0f,12f,18f,.8f},{-10f,-7.5f,0f,3.2f,2.4f,.45f},{-10f,-8f,180f,12f,18f,.8f},{9f,-12f,90f,10f,8f,.6f},
        {-4.3f,4.5f,90f,6f,1f,.75f},{0f,-11.5f,0f,5f,11f,1f},{-11f,9f,0f,9f,12f,.75f},{5.5f,17f,0f,3.5f,8f,.7f},
        {9f,-1f,90f,10f,8f,.6f},{9f,10f,90f,10f,8f,.6f},{-4.3f,11f,90f,6f,1f,.75f},{0f,.4f,0f,5f,11f,1f}};
    const string JAMO = "ㄴㅗㄴㅌㅡㄹㅂㅏㅌㅌㅡㄹ";
    static readonly float[,] ZONES = {
        {-16.6f, -3.7f, -17.6f, 1.25f, 4.5f}, {-16.1f, -3.7f, 1.25f, 15.6f, 6.5f}, {-3.7f, 4.6f, -17.6f, -5.55f, 1.5f},
        {-3.7f, 4.6f, -5.55f, 6.45f, 3.0f}, {-3.7f, 4.6f, 6.45f, 21.6f, 4.0f}, {4.6f, 13.6f, 15.05f, 21.6f, 4.0f},
        {4.6f, 13.6f, -17.6f, -6.5f, 2.5f}, {4.6f, 13.6f, -6.5f, 4.5f, 4.5f}, {4.6f, 13.6f, 4.5f, 15.05f, 6.0f} };
    static readonly Vector3 LETTER_CENTER = new Vector3(-1.5f, 0f, 2f);

    bool raised; float lvScale = 1f;
    void ReadLevels()
    {
        var tt = GetComponent<NonteulTeaTerrace>();
        raised = tt != null && tt.raiseLetters && transform.Find(TERRACE_ROOT) != null;
        lvScale = tt != null ? tt.levelScale : 1f;
    }
    float ZoneLevel(float x, float z)
    {
        if (!raised) return 0f;
        for (int i = 0; i < ZONES.GetLength(0); i++) if (x >= ZONES[i, 0] && x < ZONES[i, 1] && z >= ZONES[i, 2] && z < ZONES[i, 3]) return ZONES[i, 4] * lvScale;
        return 0f;
    }

    // ==================================================================
    //  버튼: 만들기 / 지우기
    // ==================================================================
#if UNITY_EDITOR
    public void Build()
    {
        // 정자를 Scene 창에서 옮겨 놓았으면 그 자리를 기억해요
        var oldRoot = transform.Find(ROOT_NAME);
        var oldPav = oldRoot ? oldRoot.Find("전망 정자") : null;
        if (oldPav) lookoutPos = new Vector2(oldPav.localPosition.x, oldPav.localPosition.z);
        Remove();
        ReadLevels();
        var root = new GameObject(ROOT_NAME).transform; root.SetParent(transform, false);
        BuildGlow(root);
        BuildLookout(root);
        if (lookoutPath) BuildLookoutPath(root);
        AssetDatabase.SaveAssets();
        EditorUtility.SetDirty(this); EditorSceneManager.MarkSceneDirty(gameObject.scene);
        Debug.Log("[걷기 도우미] 글자 빛 테두리와 전망 정자를 만들었어요. Ctrl+S로 저장하세요.");
    }
    public void Remove()
    {
        var old = transform.Find(ROOT_NAME); if (old) DestroyImmediate(old.gameObject);
        EditorUtility.SetDirty(this); EditorSceneManager.MarkSceneDirty(gameObject.scene);
    }

    // ---------------- B) 글자 빛 테두리 ----------------
    struct Box { public float cx, cz, hw, hd, yaw; }
    void BuildGlow(Transform root)
    {
        var mb = new MB();
        for (int j = 0; j < 12; j++)
        {
            float X = FINAL[j, 0], Z = FINAL[j, 1], yaw = FINAL[j, 2] * Mathf.Deg2Rad, fw = FINAL[j, 3], fh = FINAL[j, 4], T = FINAL[j, 5];
            float c = Mathf.Cos(yaw), s = Mathf.Sin(yaw);
            var boxes = new List<Box>();
            foreach (var st in Jamo2D(JAMO[j], -fw / 2, fw / 2, -fh / 2, fh / 2, T))
                boxes.Add(new Box { cx = X + c * st.x + s * st.y, cz = Z - s * st.x + c * st.y, hw = st.z / 2, hd = st.w / 2, yaw = yaw });
            if (boxes.Count == 0) continue;
            // 이 자모 둘레를 따라 선을 구해요 (마칭 스퀘어)
            float pad = glowOffset + 0.4f, ext = Mathf.Max(fw, fh) * 0.75f + pad;
            float x0 = X - ext, z0 = Z - ext, h = 0.08f; int n = Mathf.CeilToInt(2 * ext / h);
            var f = new float[n + 1, n + 1];
            for (int i = 0; i <= n; i++) for (int k = 0; k <= n; k++) f[i, k] = Sdf(boxes, x0 + i * h, z0 + k * h) - glowOffset;
            for (int i = 0; i < n; i++)
                for (int k = 0; k < n; k++)
                {
                    float a = f[i, k], b = f[i + 1, k], cc = f[i + 1, k + 1], d = f[i, k + 1];
                    int code = (a < 0 ? 1 : 0) | (b < 0 ? 2 : 0) | (cc < 0 ? 4 : 0) | (d < 0 ? 8 : 0);
                    if (code == 0 || code == 15) continue;
                    float px = x0 + i * h, pz = z0 + k * h;
                    Vector2 eB = new Vector2(px + h * T0(a, b), pz), eR = new Vector2(px + h, pz + h * T0(b, cc)),
                            eT = new Vector2(px + h * T0(d, cc), pz + h), eL = new Vector2(px, pz + h * T0(a, d));
                    switch (code)
                    {
                        case 1: case 14: Seg(mb, eL, eB); break;
                        case 2: case 13: Seg(mb, eB, eR); break;
                        case 3: case 12: Seg(mb, eL, eR); break;
                        case 4: case 11: Seg(mb, eR, eT); break;
                        case 6: case 9: Seg(mb, eB, eT); break;
                        case 7: case 8: Seg(mb, eL, eT); break;
                        case 5: Seg(mb, eL, eT); Seg(mb, eB, eR); break;
                        case 10: Seg(mb, eL, eB); Seg(mb, eR, eT); break;
                    }
                }
        }
        var mat = GlowMat("빛_글자테두리", glowColor);
        Emit(root, "글자 빛 테두리", mb, mat, "글자빛테두리");
    }
    static float T0(float a, float b) { float d = a - b; return Mathf.Abs(d) < 1e-6f ? 0.5f : Mathf.Clamp01(a / d); }
    void Seg(MB mb, Vector2 a, Vector2 b)
    {
        var m = (a + b) * 0.5f; float y = ZoneLevel(m.x, m.y) + 0.02f;
        int k = mb.v.Count;
        mb.v.Add(new Vector3(a.x, y, a.y)); mb.v.Add(new Vector3(b.x, y, b.y));
        mb.v.Add(new Vector3(b.x, y + glowHeight, b.y)); mb.v.Add(new Vector3(a.x, y + glowHeight, a.y));
        mb.uv.Add(new Vector2(0, 0)); mb.uv.Add(new Vector2(1, 0)); mb.uv.Add(new Vector2(1, 1)); mb.uv.Add(new Vector2(0, 1));
        for (int i = 0; i < 4; i++) mb.n.Add(Vector3.up);
        mb.idx.Add(k); mb.idx.Add(k + 2); mb.idx.Add(k + 1); mb.idx.Add(k); mb.idx.Add(k + 3); mb.idx.Add(k + 2);
    }
    static float Sdf(List<Box> bs, float x, float z)
    {
        float best = 99f;
        foreach (var r in bs)
        {
            float dx = x - r.cx, dz = z - r.cz, c = Mathf.Cos(r.yaw), s = Mathf.Sin(r.yaw);
            float lx = Mathf.Abs(c * dx - s * dz) - r.hw, lz = Mathf.Abs(s * dx + c * dz) - r.hd;
            float ox = Mathf.Max(lx, 0), oz = Mathf.Max(lz, 0);
            best = Mathf.Min(best, Mathf.Sqrt(ox * ox + oz * oz) + Mathf.Min(Mathf.Max(lx, lz), 0));
        }
        return best;
    }
    static List<Vector4> Jamo2D(char ch, float x0, float x1, float y0, float y1, float T)
    {
        var S = new List<Vector4>(); float m = (y0 + y1) / 2;
        void hb(float y, float a, float b) => S.Add(new Vector4((a + b) / 2, y, b - a, T));
        void vb(float x, float a, float b) => S.Add(new Vector4(x, (a + b) / 2, T, b - a));
        switch (ch)
        {
            case 'ㄴ': vb(x0 + T / 2, y0, y1); hb(y0 + T / 2, x0, x1); break;
            case 'ㅗ': vb((x0 + x1) / 2, y0 + T, y1); hb(y0 + T / 2, x0, x1); break;
            case 'ㅡ': hb(m, x0, x1); break;
            case 'ㅌ': hb(y1 - T / 2, x0, x1); hb(m, x0, x1); hb(y0 + T / 2, x0, x1); vb(x0 + T / 2, y0, y1); break;
            case 'ㄹ': hb(y1 - T / 2, x0, x1); vb(x1 - T / 2, m, y1); hb(m, x0, x1); vb(x0 + T / 2, y0, m); hb(y0 + T / 2, x0, x1); break;
            case 'ㅂ': vb(x0 + T / 2, y0, y1); vb(x1 - T / 2, y0, y1); hb(m, x0, x1); hb(y0 + T / 2, x0, x1); break;
            case 'ㅏ': vb(x0 + T / 2, y0, y1); hb(m, x0 + T, x1); break;
        }
        return S;
    }

    // ---------------- A) 전망 정자 ----------------
    void BuildLookout(Transform root)
    {
        var pav = new GameObject("전망 정자").transform; pav.SetParent(root, false);
        float gy = ZoneLevel(lookoutPos.x, lookoutPos.y);
        pav.localPosition = new Vector3(lookoutPos.x, gy, lookoutPos.y);
        var wood = AssetDatabase.LoadAssetAtPath<Material>(FOLDER + "/미로/집_나무.mat");
        var stone = AssetDatabase.LoadAssetAtPath<Material>(FOLDER + "/미로/집_돌.mat");
        var straw = AssetDatabase.LoadAssetAtPath<Material>(FOLDER + "/미로/집_초가.mat");
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        if (wood == null) wood = new Material(lit) { color = new Color(0.45f, 0.3f, 0.18f) };
        if (stone == null) stone = new Material(lit) { color = new Color(0.5f, 0.48f, 0.45f) };
        if (straw == null) straw = new Material(lit) { color = new Color(0.62f, 0.5f, 0.3f) };

        var mStone = new MB(); var mWood = new MB(); var mRoof = new MB(); var mPad = new MB();
        BoxMesh(mStone, new Vector3(0, 0.16f, 0), new Vector3(3.4f, 0.36f, 3.4f));       // 돌 기단
        BoxMesh(mStone, new Vector3(0, 0.08f, 2.05f), new Vector3(1.2f, 0.16f, 0.7f));    // 디딤돌
        const float P = 1.3f, H = 2.5f;
        foreach (var sx in new[] { -1f, 1f }) foreach (var sz in new[] { -1f, 1f })
                BoxMesh(mWood, new Vector3(sx * P, 0.34f + H / 2, sz * P), new Vector3(0.2f, H, 0.2f));   // 기둥
        BoxMesh(mWood, new Vector3(0, 0.34f + H, P), new Vector3(2 * P + 0.3f, 0.22f, 0.24f));
        BoxMesh(mWood, new Vector3(0, 0.34f + H, -P), new Vector3(2 * P + 0.3f, 0.22f, 0.24f));
        BoxMesh(mWood, new Vector3(P, 0.34f + H, 0), new Vector3(0.24f, 0.22f, 2 * P + 0.3f));
        BoxMesh(mWood, new Vector3(-P, 0.34f + H, 0), new Vector3(0.24f, 0.22f, 2 * P + 0.3f));
        // 난간 (앞쪽 가운데는 드나드는 곳이라 비워요)
        foreach (var side in new[] { 0, 1, 2 })
        {
            Vector3 c = side == 0 ? new Vector3(0, 0.75f, -P) : side == 1 ? new Vector3(P, 0.75f, 0) : new Vector3(-P, 0.75f, 0);
            Vector3 sz = side == 0 ? new Vector3(2 * P, 0.08f, 0.08f) : new Vector3(0.08f, 0.08f, 2 * P);
            BoxMesh(mWood, c, sz);
        }
        // 지붕: 처마가 살짝 들린 네모 지붕
        float ey = 0.34f + H + 0.2f, E = 2.1f, apex = ey + 1.35f;
        var A = new Vector3(0, apex, 0);
        Vector3[] cn = { new Vector3(-E, ey + 0.18f, -E), new Vector3(E, ey + 0.18f, -E), new Vector3(E, ey + 0.18f, E), new Vector3(-E, ey + 0.18f, E) };
        Vector3[] mid = { new Vector3(0, ey, -E), new Vector3(E, ey, 0), new Vector3(0, ey, E), new Vector3(-E, ey, 0) };
        for (int i = 0; i < 4; i++)
        {
            Vector3 a = cn[i], m = mid[i], b = cn[(i + 1) % 4];
            RoofTri(mRoof, a, m, A); RoofTri(mRoof, m, b, A);
        }
        // 빛 디딤판
        const int SEG = 40; int k0 = mPad.v.Count; float ry = 0.35f;
        mPad.v.Add(new Vector3(0, ry, 0)); mPad.n.Add(Vector3.up); mPad.uv.Add(new Vector2(0.5f, 0));
        for (int i = 0; i <= SEG; i++) { float t = i / (float)SEG * Mathf.PI * 2; mPad.v.Add(new Vector3(Mathf.Cos(t) * 0.85f, ry, Mathf.Sin(t) * 0.85f)); mPad.n.Add(Vector3.up); mPad.uv.Add(new Vector2(0.5f, 1)); }
        for (int i = 0; i < SEG; i++) { mPad.idx.Add(k0); mPad.idx.Add(k0 + 2 + i); mPad.idx.Add(k0 + 1 + i); }

        Emit(pav, "기단", mStone, stone, "정자_기단");
        Emit(pav, "기둥·난간", mWood, wood, "정자_나무");
        Emit(pav, "지붕", mRoof, straw, "정자_지붕");
        Emit(pav, "빛 디딤판", mPad, GlowMat("빛_전망디딤판", glowColor * 0.9f), "정자_디딤판");
    }
    // ---------------- 정자 가는 길 ----------------
    void BuildLookoutPath(Transform root)
    {
        var village = GetComponent<NonteulRiulVillage>();
        if (village == null || village.route == null || village.route.Count < 2) { Debug.LogWarning("[걷기 도우미] ㄹ길·마을의 길 정보가 없어서 정자 가는 길은 못 만들었어요."); return; }
        var r = village.route;
        Vector2 a = new Vector2(r[r.Count - 1].x, r[r.Count - 1].z);          // 계단 아래 흙길 끝
        Vector2 back = new Vector2(r[r.Count - 2].x, r[r.Count - 2].z);
        Vector2 dirIn = (a - back).normalized;                                    // 계단을 내려오는 방향
        Vector2 b = lookoutPos + (a - lookoutPos).normalized * 2.0f;             // 정자 디딤돌 앞 (기단 밖)
        // 부드러운 곡선: 계단에서 나온 방향으로 조금 가다가 정자로 꺾어요
        Vector2 c1 = a + dirIn * Mathf.Min(2.5f, Vector2.Distance(a, b) * 0.4f);
        var pts = new List<Vector2>();
        for (int i = 0; i <= 40; i++) { float t = i / 40f; pts.Add((1 - t) * (1 - t) * a + 2 * (1 - t) * t * c1 + t * t * b); }

        var dirt = AssetDatabase.LoadAssetAtPath<Material>(FOLDER + "/고퀄/고퀄_길_흙_1.00.mat");
        if (dirt == null) dirt = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(0.45f, 0.33f, 0.22f) };
        var mb = new MB(); var dots = new MB();
        float acc = 0, nextDot = 0.8f; int side = 1;
        for (int i = 0; i < pts.Count; i++)
        {
            var p = pts[i];
            var t = (pts[Mathf.Min(i + 1, pts.Count - 1)] - pts[Mathf.Max(i - 1, 0)]).normalized; var nrm = new Vector2(-t.y, t.x);
            if (i > 0) acc += Vector2.Distance(pts[i - 1], p);
            float w = pathHalf * (1f + 0.15f * Mathf.Sin(acc * 2.3f)) * (i == 0 ? 1.4f : 1f);
            float y0 = ZoneLevel(p.x, p.y);
            int k = mb.v.Count;
            foreach (float f in new[] { -1.2f, -1f, 0f, 1f, 1.2f })
            {
                var q = p + nrm * (f * w);
                float y = y0 + (Mathf.Abs(f) > 1.1f ? -0.01f : Mathf.Abs(f) > 0.5f ? 0.035f : 0.05f);
                mb.v.Add(new Vector3(q.x, y, q.y)); mb.n.Add(Vector3.up); mb.uv.Add(new Vector2(f * w, acc));
            }
            if (i > 0) for (int c = 0; c < 4; c++) { int s0 = k - 5 + c; mb.Tri(s0, s0 + 5, s0 + 6); mb.Tri(s0, s0 + 6, s0 + 1); }
            // 길 양옆으로 번갈아 작은 빛 디딤돌
            if (acc >= nextDot && i < pts.Count - 2)
            {
                nextDot += lightSpacing; side = -side;
                var d = p + nrm * (side * (w + 0.35f));
                Disc(dots, new Vector3(d.x, y0 + 0.04f, d.y), 0.17f);
            }
        }
        var holder = new GameObject("정자 가는 길").transform; holder.SetParent(root, false);
        Emit(holder, "흙길", mb, dirt, "정자길_흙");
        Emit(holder, "빛 디딤돌", dots, GlowMat("빛_정자길디딤돌", glowColor * 1.2f), "정자길_빛");
    }
    static void Disc(MB m, Vector3 c, float r)
    {
        const int S = 14; int k = m.v.Count;
        m.v.Add(c); m.n.Add(Vector3.up); m.uv.Add(new Vector2(0.5f, 0f));
        for (int i = 0; i <= S; i++) { float t = i / (float)S * Mathf.PI * 2; m.v.Add(c + new Vector3(Mathf.Cos(t) * r, 0, Mathf.Sin(t) * r)); m.n.Add(Vector3.up); m.uv.Add(new Vector2(0.5f, 0.6f)); }
        for (int i = 0; i < S; i++) m.Tri(k, k + 1 + i, k + 2 + i);
    }

    static void RoofTri(MB m, Vector3 a, Vector3 b, Vector3 c)
    {
        var nrm = Vector3.Cross(b - a, c - a).normalized; if (nrm.y < 0) nrm = -nrm;
        int k = m.v.Count;
        // 바깥면 + 안쪽면 (정자 안에서 올려다봐도 보이게)
        m.v.Add(a); m.v.Add(b); m.v.Add(c); m.n.Add(nrm); m.n.Add(nrm); m.n.Add(nrm);
        m.uv.Add(new Vector2(a.x, a.z) * 0.5f); m.uv.Add(new Vector2(b.x, b.z) * 0.5f); m.uv.Add(new Vector2(c.x, c.z) * 0.5f);
        m.Tri(k, k + 1, k + 2);
        k = m.v.Count;
        m.v.Add(a); m.v.Add(b); m.v.Add(c); m.n.Add(-nrm); m.n.Add(-nrm); m.n.Add(-nrm);
        m.uv.Add(new Vector2(a.x, a.z) * 0.5f); m.uv.Add(new Vector2(b.x, b.z) * 0.5f); m.uv.Add(new Vector2(c.x, c.z) * 0.5f);
        m.Tri(k, k + 1, k + 2);
    }
    static void BoxMesh(MB m, Vector3 c, Vector3 s)
    {
        Vector3 h = s * 0.5f;
        Vector3[] N = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
        foreach (var n in N)
        {
            Vector3 u = Mathf.Abs(n.y) > 0.5f ? Vector3.right : Vector3.up, w = Vector3.Cross(n, u);
            Vector3 fc = c + Vector3.Scale(n, h);
            Vector3 du = Vector3.Scale(u, h), dw = Vector3.Scale(w, h);
            int k = m.v.Count;
            Vector3[] q = { fc - du - dw, fc + du - dw, fc + du + dw, fc - du + dw };
            for (int i = 0; i < 4; i++) { m.v.Add(q[i]); m.n.Add(n); m.uv.Add(new Vector2(Vector3.Dot(q[i], u + w), Vector3.Dot(q[i], Vector3.up)) * 0.8f); }
            m.Tri(k, k + 1, k + 2); m.Tri(k, k + 2, k + 3);
        }
    }

    Material GlowMat(string name, Color col)
    {
        string path = OUT + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        var sh = Shader.Find("Universal Render Pipeline/Unlit"); if (sh == null) sh = Shader.Find("Unlit/Transparent");
        if (m == null) { m = new Material(sh) { name = name }; Folder(); AssetDatabase.CreateAsset(m, path); }
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(OUT + "/빛띠_그라데이션.asset");
        if (tex == null)
        {
            tex = new Texture2D(4, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "빛띠_그라데이션" };
            for (int y = 0; y < 64; y++) { float t = y / 63f; float a = Mathf.Pow(1f - t, 1.8f); for (int x = 0; x < 4; x++) tex.SetPixel(x, y, new Color(1, 1, 1, a)); }
            tex.Apply(); Folder(); AssetDatabase.CreateAsset(tex, OUT + "/빛띠_그라데이션.asset");
        }
        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
        if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
        if (m.HasProperty("_Surface"))
        {
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 2f);   // 2 = Additive
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.One);   // 더해지는 빛
            m.SetFloat("_ZWrite", 0f); m.SetFloat("_Cull", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)RenderQueue.Transparent;
        }
        EditorUtility.SetDirty(m);
        return m;
    }
    static void Folder()
    {
        if (!AssetDatabase.IsValidFolder(FOLDER)) AssetDatabase.CreateFolder("Assets", "논틀밭틀_생성");
        if (!AssetDatabase.IsValidFolder(OUT)) AssetDatabase.CreateFolder(FOLDER, "걷기도우미");
    }
    void Emit(Transform parent, string name, MB mb, Material mat, string file)
    {
        if (mb.v.Count == 0) return;
        var mesh = mb.ToMesh(name);
        Folder();
        string path = OUT + "/메시_" + file + ".asset";
        if (AssetDatabase.LoadMainAssetAtPath(path) != null) AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(mesh, path);
        var go = new GameObject(name); go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat;
        bool glow = mat != null && mat.name.StartsWith("빛");
        r.shadowCastingMode = glow ? ShadowCastingMode.Off : ShadowCastingMode.On;
    }
#endif

    class MB
    {
        public readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); public readonly List<Vector2> uv = new List<Vector2>(); public readonly List<int> idx = new List<int>();
        public void Tri(int a, int b, int c)
        {
            var face = Vector3.Cross(v[b] - v[a], v[c] - v[a]);
            if (Vector3.Dot(face, n[a] + n[b] + n[c]) >= 0) { idx.Add(a); idx.Add(b); idx.Add(c); } else { idx.Add(a); idx.Add(c); idx.Add(b); }
        }
        public Mesh ToMesh(string name)
        {
            var m = new Mesh { name = name, indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(idx, 0); m.RecalculateBounds();
            return m;
        }
    }

    // ==================================================================
    //  플레이 중
    // ==================================================================
    Byeolmalsseum.WordSpace ws; Byeolmalsseum.ExperienceCamera cam;
    NonteulRiulVillage village;
    float[] cum; bool railOn, railDone; float eye = 1.6f; float progressS;
    float sweepUntil, nextSweep;
    Transform pad;

    // 전망 비행
    int flyPhase; float flyT; bool padArmed = true;
    Vector3 savedPos; Quaternion savedRot; Vector3 viewPos; Quaternion viewRot;

    void Awake()
    {
        if (!Application.isPlaying) return;
        village = GetComponent<NonteulRiulVillage>();
        if (village != null && softPath) village.lockToPath = false;     // 딱 붙잡기는 끄고, 여기서 살짝만
        // 팀원 빛 조각의 "모든 물체에 충돌" 기능은 풀까지 막아서 꺼요 (돌담·집 충돌은 HillsAndBlock이 해요)
        if (grassPassable) foreach (var sb in FindObjectsByType<NonteulShardsBase>(FindObjectsInactive.Include, FindObjectsSortMode.None)) sb.cameraCollision = false;
    }

    void Start()
    {
        ReadLevels();
        ws = FindFirstObjectByType<Byeolmalsseum.WordSpace>();
        cam = ws != null ? ws.experienceCamera : FindFirstObjectByType<Byeolmalsseum.ExperienceCamera>();
        if (village != null) eye = village.eyeHeight;
        if (village != null && village.route != null && village.route.Count > 1)
        {
            var r = village.route; cum = new float[r.Count];
            for (int i = 1; i < r.Count; i++) cum[i] = cum[i - 1] + Flat(r[i] - r[i - 1]);
        }
        var root = transform.Find(ROOT_NAME);
        if (root) pad = root.Find("전망 정자");
        sweepUntil = 20f;   // 처음 20초 동안 다른 스크립트가 붙인 풀 충돌을 계속 걷어내요
        if (root)
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                if (r.sharedMaterial != null && r.sharedMaterial.name.StartsWith("빛")) glowRs.Add(r);
        glowK = hideGlowAtIntro ? 0f : 1f;
        ApplyGlow();
    }

    // ---------------- 빛 밝기 (처음엔 꺼 두었다가 걷기 시작하면 켜기) ----------------
    readonly List<Renderer> glowRs = new List<Renderer>();
    float glowK; MaterialPropertyBlock mpb;
    void ApplyGlow()
    {
        if (glowRs.Count == 0) return;
        if (mpb == null) mpb = new MaterialPropertyBlock();
        foreach (var r in glowRs)
        {
            if (r == null) continue;
            var baseCol = r.sharedMaterial.HasProperty("_BaseColor") ? r.sharedMaterial.GetColor("_BaseColor") : Color.white;
            r.GetPropertyBlock(mpb);
            mpb.SetColor("_BaseColor", baseCol * (glowStrength * glowK));
            r.SetPropertyBlock(mpb);
            r.enabled = glowK * glowStrength > 0.001f;
        }
    }

    static float Flat(Vector3 d) { d.y = 0; return d.magnitude; }

    void LateUpdate()
    {
        if (cam == null) return;
        float want = (!hideGlowAtIntro || cam.MovementEnabled) ? 1f : 0f;
        float nk = Mathf.MoveTowards(glowK, want, Time.deltaTime / Mathf.Max(0.1f, glowFadeIn));
        if (Mathf.Abs(nk - glowK) > 1e-4f || Time.frameCount % 30 == 0) { glowK = nk; ApplyGlow(); }
        if (grassPassable && Time.timeSinceLevelLoad < sweepUntil && Time.time >= nextSweep) { nextSweep = Time.time + 1f; SweepGrassColliders(); }
        UpdateHint();
        UpdateIntroLetters();
        if (Lookout()) return;
        if (softPath) SoftRail();
    }

    // ---------------- 풀은 지나가게 ----------------
    void SweepGrassColliders()
    {
        foreach (var mc in FindObjectsByType<MeshCollider>(FindObjectsSortMode.None))
        {
            var r = mc.GetComponent<Renderer>(); if (r == null) continue;
            foreach (var m in r.sharedMaterials)
            {
                if (m == null) continue; string n = m.name;
                // 풀잎(잎_…)·나뭇잎·덤불·들꽃만 — 언덕·땅(고퀄_풀 등)은 그대로 막아요
                if (n.StartsWith("잎_") || n.Contains("나뭇잎") || n.StartsWith("들꽃") || n.Contains("빛")) { Destroy(mc); break; }
            }
        }
    }

    // ---------------- ㄹ 길·흙길에만 살짝 ----------------
    void SoftRail()
    {
        if (village == null || cum == null || !cam.MovementEnabled || cam.Paused) return;
        var route = village.route; var half = village.routeHalf;
        var t = cam.transform; var lp = transform.InverseTransformPoint(t.position);

        int idx = Nearest(route, lp, out Vector3 q, out float s, out float lat, out Vector3 side);
        if (idx < 0) return;
        float total = cum[cum.Length - 1];
        float h = (half != null && idx < half.Count) ? half[idx] : 1.2f;
        float free = h + freeMargin;

        if (railDone) { if (s < 1.5f && Mathf.Abs(lat) < free) railDone = false; else return; }   // 처음 자리로 돌아오면 다시
        if (!railOn) { if (Mathf.Abs(lat) < free + 0.5f) railOn = true; else return; }          // 길 근처에 와야 시작
        progressS = s;
        if (s >= total - 1.0f) { railOn = false; railDone = true; return; }                      // 계단 아래까지 왔으면 자유
        if (Mathf.Abs(lat) > free + 8f) { railOn = false; return; }                              // 순간이동 등으로 멀어지면 놓아요

        float a = Mathf.Abs(lat), sign = Mathf.Sign(lat);
        if (a > free)
        {
            float keep = Mathf.Exp(-pullBack * Time.deltaTime);
            float na = Mathf.Min(free + (a - free) * keep, free + 0.9f);
            var np = q + side * (sign * na);
            lp.x = np.x; lp.z = np.z;
        }
        float targetY = q.y + eye;
        lp.y = Mathf.Lerp(lp.y, targetY, 1f - Mathf.Exp(-10f * Time.deltaTime));
        t.position = transform.TransformPoint(lp);
    }

    int Nearest(List<Vector3> r, Vector3 p, out Vector3 q, out float s, out float lat, out Vector3 side)
    {
        q = Vector3.zero; s = 0; lat = 0; side = Vector3.right; int bi = -1; float bd = float.MaxValue;
        for (int i = 0; i < r.Count - 1; i++)
        {
            Vector3 a = r[i], b = r[i + 1]; var ab = b - a; ab.y = 0; float l2 = ab.sqrMagnitude; if (l2 < 1e-8f) continue;
            var ap = p - a; ap.y = 0;
            float tt = Mathf.Clamp01(Vector3.Dot(ap, ab) / l2);
            var c = Vector3.Lerp(a, b, tt); var d = p - c; d.y = 0; float dist = d.sqrMagnitude;
            if (dist < bd)
            {
                bd = dist; bi = i; q = c; s = cum[i] + Mathf.Sqrt(l2) * tt;
                var dir = ab / Mathf.Sqrt(l2); side = new Vector3(dir.z, 0, -dir.x);
                lat = Vector3.Dot(d, side);
            }
        }
        return bi;
    }

    // ---------------- 전망 정자: 떠올라 내려다보기 ----------------
    bool Lookout()
    {
        if (pad == null) return false;
        var t = cam.transform;
        if (flyPhase == 0)
        {
            if (!cam.MovementEnabled || cam.Paused) return false;
            var lp = pad.InverseTransformPoint(t.position);
            bool on = new Vector2(lp.x, lp.z).magnitude < 0.9f;
            if (!on) { padArmed = true; return false; }
            if (!padArmed) return false;
            padArmed = false; flyPhase = 1; flyT = 0f;
            hintPending = false; hintShown = true; hintT = -1f;   // 정자에 올랐으면 안내 문구는 끝 (떠 있던 것도 바로 지워요)
            savedPos = t.position; savedRot = t.rotation;
            // 시작할 때 글자를 바라보던 방향으로 내려다봐요
            Vector3 fwd = cam.startPoint ? cam.startPoint.forward : t.forward; fwd.y = 0;
            if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.forward;
            fwd = Quaternion.Euler(0, viewYaw, 0) * fwd.normalized;
            var center = transform.TransformPoint(LETTER_CENTER + Vector3.up * ZoneLevel(LETTER_CENTER.x, LETTER_CENTER.z));
            viewPos = center - fwd * viewBack + Vector3.up * viewHeight;
            viewRot = Quaternion.LookRotation(center - viewPos, Vector3.up);
        }
        flyT += Time.deltaTime;
        const float UP = 2.6f, DOWN = 2.2f;
        if (flyPhase == 1)
        {
            float e = Ease(flyT / UP);
            t.position = Vector3.Lerp(savedPos, viewPos, e); t.rotation = Quaternion.Slerp(savedRot, viewRot, e);
            if (flyT >= UP) { flyPhase = 2; flyT = 0f; }
        }
        else if (flyPhase == 2)
        {
            t.position = viewPos; t.rotation = viewRot;
            if (flyT >= holdSeconds) { flyPhase = 3; flyT = 0f; }
        }
        else if (flyPhase == 3)
        {
            float e = Ease(flyT / DOWN);
            t.position = Vector3.Lerp(viewPos, savedPos, e); t.rotation = Quaternion.Slerp(viewRot, savedRot, e);
            if (flyT >= DOWN) { flyPhase = 0; t.position = savedPos; t.rotation = savedRot; }
        }
        return true;
    }
    static float Ease(float x) { x = Mathf.Clamp01(x); return x < 0.5f ? 4 * x * x * x : 1 - Mathf.Pow(-2 * x + 2, 3) / 2; }

    // ---------------- 처음 글자 장면: 자모 밝게 ----------------
    class Lit { public Renderer r; public Material[] orig, inst; public Color[] baseCol; }
    readonly List<Lit> lits = new List<Lit>();
    bool introSetup, introDone; float introK = 1f;
    void UpdateIntroLetters()
    {
        if (!brightenIntroLetters || introDone || ws == null) return;
        if (!introSetup)
        {
            introSetup = true;
            foreach (var p in ws.Pieces)
            {
                if (p == null || p.visual == null) continue;
                foreach (var r in p.visual.GetComponentsInChildren<Renderer>(true))
                {
                    var L = new Lit { r = r, orig = r.sharedMaterials };
                    L.inst = new Material[L.orig.Length]; L.baseCol = new Color[L.orig.Length];
                    for (int i = 0; i < L.orig.Length; i++)
                    {
                        if (L.orig[i] == null) continue;
                        var m = new Material(L.orig[i]) { name = L.orig[i].name + " (밝게)" };
                        if (m.HasProperty("_EmissionColor"))
                        {
                            m.EnableKeyword("_EMISSION");
                            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                            if (m.HasProperty("_EmissionMap") && m.HasProperty("_BaseMap")) m.SetTexture("_EmissionMap", m.GetTexture("_BaseMap"));
                        }
                        L.inst[i] = m;
                        L.baseCol[i] = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : (m.HasProperty("_Color") ? m.GetColor("_Color") : Color.white);
                    }
                    r.sharedMaterials = L.inst;
                    lits.Add(L);
                }
            }
            if (lits.Count == 0) { introSetup = false; return; }   // 아직 자모가 준비 안 됐으면 다음 프레임에 다시
        }
        // 걷기 시작하면 1.5초 동안 원래 밝기로 (keepLettersBright면 그대로)
        if (cam.MovementEnabled && !keepLettersBright) introK = Mathf.MoveTowards(introK, 0f, Time.deltaTime / 1.5f);
        foreach (var L in lits)
            for (int i = 0; i < L.inst.Length; i++)
                if (L.inst[i] != null && L.inst[i].HasProperty("_EmissionColor"))
                    L.inst[i].SetColor("_EmissionColor", L.baseCol[i] * (introLetterGlow * introK));
        if (introK <= 0f) RestoreLetters();
    }
    void RestoreLetters()
    {
        // 재질을 지우거나 바꿔 끼우면 유니티 6의 GPU Resident Drawer가 오류를 잔뜩 띄워요.
        // 그래서 플레이 중에는 빛만 0으로 끄고 재질은 그대로 둬요 (보이는 모습은 원래와 같아요).
        foreach (var L in lits)
            for (int i = 0; i < L.inst.Length; i++)
                if (L.inst[i] != null && L.inst[i].HasProperty("_EmissionColor")) L.inst[i].SetColor("_EmissionColor", Color.black);
        introDone = true;
    }

    // ---------------- 정자 안내 문구 ----------------
    bool hintShown; float hintT = -1f;
    bool hintPending; float walkStart = -1f;
    NonteulShardsBase shardsUI; System.Reflection.PropertyInfo msgProp; bool msgLookedUp;
    void UpdateHint()
    {
        if (!lookoutHint || pad == null || hintShown || !cam.MovementEnabled || cam.Paused) return;
        if (walkStart < 0f) walkStart = Time.time;
        // 이미 정자에 와 있으면 안내할 필요가 없어요
        var dp = cam.transform.position - pad.position; dp.y = 0;
        if (dp.magnitude < 3.5f) { hintPending = false; hintShown = true; return; }
        // 언제 띄울지: ㄹ 길 → 꽃길 → 계단 아래 흙길을 다 내려왔을 때 (길 정보가 없으면 정자 근처에서)
        if (!hintPending)
        {
            bool reachedPathEnd = softPath && cum != null && (railDone || (railOn && progressS >= cum[cum.Length - 1] * hintAtProgress));
            var d = cam.transform.position - pad.position; d.y = 0;
            bool near = ((!softPath || cum == null) && d.magnitude < hintRadius) || d.magnitude < hintRadius * 0.5f;   // 길을 안 거치고 정자 가까이 와도
            if ((reachedPathEnd || near) && Time.time - walkStart > 3f) hintPending = true;
            else return;
        }
        // 다른 문구(빛 조각 안내)가 떠 있거나 하늘을 나는 중이면 잠깐 기다렸다가 띄워요
        if (flyPhase != 0 || OtherMessageShowing()) return;
        hintPending = false; hintShown = true; hintT = 0f;
    }
    bool OtherMessageShowing()
    {
        if (!msgLookedUp)
        {
            msgLookedUp = true;
            shardsUI = FindFirstObjectByType<NonteulShardsBase>();
            msgProp = typeof(NonteulShardsBase).GetProperty("MessageShowing", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
        }
        if (shardsUI == null || msgProp == null) return false;
        try { return (bool)msgProp.GetValue(shardsUI); } catch { return false; }
    }
    GUIStyle hintStyle, hintShadow;
    void DrawHint()
    {
        if (hintT < 0f) return;
        if (Event.current.type == EventType.Repaint) hintT += Time.deltaTime;   // OnGUI는 한 프레임에 여러 번 불려서 그리기 때만 세요
        if (hintT > hintSeconds) { hintT = -1f; return; }
        float a = Mathf.Clamp01(hintT / 0.6f) * Mathf.Clamp01((hintSeconds - hintT) / 0.8f);
        if (hintStyle == null)
        {
            var font = Resources.Load<Font>("Fonts/Pretendard-SemiBold");
            if (font == null) font = Font.CreateDynamicFontFromOSFont("Malgun Gothic", 32);
            hintStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, font = font, fontSize = Mathf.RoundToInt(Screen.height * 0.032f), wordWrap = true };
            hintShadow = new GUIStyle(hintStyle);
        }
        var rect = new Rect(Screen.width * 0.1f, Screen.height * 0.56f, Screen.width * 0.8f, Screen.height * 0.14f);   // 빛 조각 안내 문구와 겹치지 않게 조금 위로
        var c = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.35f * a);
        GUI.DrawTexture(new Rect(rect.x + rect.width * 0.12f, rect.y, rect.width * 0.76f, rect.height), Texture2D.whiteTexture);
        GUI.color = new Color(0f, 0f, 0f, 0.8f * a);
        GUI.Label(new Rect(rect.x + 2, rect.y + 2, rect.width, rect.height), hintText, hintShadow);
        GUI.color = new Color(1f, 0.95f, 0.85f, a);
        GUI.Label(rect, hintText, hintStyle);
        GUI.color = c;
    }

    GUIStyle big, small;
    void OnGUI()
    {
        DrawHint();
        if (flyPhase == 0 || !showWordText) return;
        float a = flyPhase == 2 ? Mathf.Clamp01(flyT / 0.8f) * Mathf.Clamp01((holdSeconds - flyT) / 0.8f) : 0f;
        if (a <= 0.01f) return;
        if (big == null)
        {
            big = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(Screen.height * 0.07f) };
            small = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(Screen.height * 0.03f) };
        }
        var c = GUI.color; GUI.color = new Color(1f, 0.95f, 0.85f, a);
        GUI.Label(new Rect(0, Screen.height * 0.72f, Screen.width, Screen.height * 0.1f), WORD, big);
        GUI.Label(new Rect(0, Screen.height * 0.82f, Screen.width, Screen.height * 0.06f), MEANING, small);
        GUI.color = c;
    }
}

#if UNITY_EDITOR
[CustomEditor(typeof(NonteulWalkAssist))]
public class NonteulWalkAssistEditor : Editor
{
    public override void OnInspectorGUI()
    {
        var s = (NonteulWalkAssist)target;
        EditorGUILayout.HelpBox("지금까지 만든 것은 건드리지 않고 더해요.\n· 버튼: 글자 빛 테두리 + 전망 정자 + 정자 가는 길 만들기\n· 플레이: 풀은 지나가고, ㄹ 길·흙길에서만 살짝 길 쪽으로 당겨요", MessageType.Info);
        GUILayout.Space(4);
        if (GUILayout.Button("🌟 빛 테두리·전망 정자 만들기", GUILayout.Height(40))) s.Build();
        if (GUILayout.Button("지우기", GUILayout.Height(24))) s.Remove();
        GUILayout.Space(8);
        DrawDefaultInspector();
    }
}
#endif
