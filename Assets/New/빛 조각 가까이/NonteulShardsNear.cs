// =====================================================================
//  NonteulShardsNear.cs — 빛 조각을 시작 지점 가까이, 걸어가는 길 위에 놓기
//
//  팀원이 만든 빛 조각 패키지(NonteulShards / NonteulShardsBase)는 하나도 고치지 않아요.
//  그 패키지의 "직접 놓은 자리" 기능을 써서, 조각 자리만 가까운 곳으로 정해 줘요.
//
//   - 조각 4개: 앞의 몇 개는 ㄹ 길 위에 (시작하자마자 보여서 자연스럽게 ㄹ 길을 걸어요),
//     나머지는 마을 길 곳곳(동쪽·서쪽)에 퍼뜨려요. ("퍼뜨리기"를 끄면 4개 모두 길 위)
//   - 마지막 조각: 계단을 내려와 바로 만나는 마을 길 위에 놓아요.
//     꼬불꼬불 논두렁 길 도전은 빼고, 가까이 가면 바로 얻어요 (NonteulShardsEasy).
//   - 「공간」에 이 컴포넌트를 붙이고 버튼만 누르면 돼요.
//   - 「되돌리기」를 누르면 놓은 자리를 지워서, 원래 팀원 패키지의 자동 배치로 돌아가요.
// =====================================================================
using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

public class NonteulShardsNear : MonoBehaviour
{
    [Header("조각 4개")]
    [Tooltip("켜면 앞의 몇 개만 ㄹ 길에, 나머지는 마을 곳곳에 퍼뜨려요 (ㄹ 길 고정을 껐을 때)")] public bool scatter = true;
    [Tooltip("ㄹ 길 위에 놓을 조각 수 (나머지는 마을에)")] [Range(0, 4)] public int routeShards = 2;
    [Tooltip("마을에 퍼뜨릴 방향 (도, 0 = 동쪽, 90 = 북쪽, 180 = 서쪽, 270 = 남쪽) — 마을 길 위에 놓여요")]
    public float[] villageAngles = { 180f, 0f };
    [Tooltip("시작 지점에서 첫 조각까지 (m, 길을 따라)")] public float firstAt = 7f;
    [Tooltip("조각 사이 간격 (m, 길을 따라)")] public float spacing = 9f;
    [Tooltip("조각을 길 가운데에서 양옆으로 살짝 엇갈리게 (m)")] [Range(0f, 1.2f)] public float zigzag = 0.6f;
    [Tooltip("땅에서 조각 높이 (m)")] public float shardHeight = 1.6f;

    [Header("마지막 조각 (계단 아래 마을 길)")]
    [Tooltip("마을 길에 닿은 곳에서 마지막 조각까지 (m)")] public float lastPathLength = 8f;

    [HideInInspector] public GameObject createdSettings;   // 이 스크립트가 새로 만든 설정 오브젝트 (되돌리기 때 지움)

    const string SETTINGS_NAME = "빛 조각 모으기 (설정)";

#if UNITY_EDITOR
    public void Place()
    {
        var ws = FindAnyObjectByType<Byeolmalsseum.WordSpace>();
        if (ws == null) { Debug.LogError("[가까운 빛 조각] 씬에 WordSpace가 없어요."); return; }
        var village = GetComponent<NonteulRiulVillage>();
        if (village == null) village = FindAnyObjectByType<NonteulRiulVillage>();
        if (village == null || village.route == null || village.route.Count < 2)
        { Debug.LogError("[가까운 빛 조각] ㄹ길·마을 스크립트의 걷는 길 정보가 없어요. 그 스크립트의 만들기 버튼을 먼저 눌러 주세요."); return; }

        // 1) 빛 조각 컴포넌트 찾기 (없으면 팀원 메뉴와 똑같은 자리에 만들어요)
        //    팀원 것(NonteulShards)이 있으면 같은 자리에서 "논두렁 길 도전 없는" NonteulShardsEasy로 바꿔요
        var comp = FindAnyObjectByType<NonteulShardsEasy>(FindObjectsInactive.Include);
        if (comp == null)
        {
            var plain = FindAnyObjectByType<NonteulShards>(FindObjectsInactive.Include);
            GameObject go;
            if (plain != null) go = plain.gameObject;
            else
            {
                go = new GameObject(SETTINGS_NAME);
                Undo.RegisterCreatedObjectUndo(go, "빛 조각 설정");
                var space = ws.transform.Find("공간 (소품·조명 등 여기에)");
                go.transform.SetParent(space ? space : ws.transform, false);
                createdSettings = go;
            }
            comp = Undo.AddComponent<NonteulShardsEasy>(go);
            if (plain != null)
            {
                comp.word = plain.word; comp.meaning = plain.meaning; comp.shardColor = plain.shardColor; comp.shardGlow = plain.shardGlow;
                comp.collectRadius = plain.collectRadius; comp.beams = plain.beams; comp.showMarker = plain.showMarker;
                comp.cameraCollision = plain.cameraCollision; comp.bodyRadius = plain.bodyRadius; comp.finaleSeconds = plain.finaleSeconds;
                comp.showMeaning = plain.showMeaning; comp.lockEndUntilComplete = plain.lockEndUntilComplete;
                comp.collectClip = plain.collectClip; comp.finaleClip = plain.finaleClip; comp.volume = plain.volume;
                Undo.DestroyObjectImmediate(plain);
            }
        }
        Undo.RecordObject(comp, "가까운 빛 조각");
        comp.ws = ws;
        if (string.IsNullOrEmpty(comp.word))   // 팀원 기본값과 같게
        {
            comp.word = "논틀밭틀"; comp.meaning = "논두렁이나 밭두렁을 따라 난 꼬불꼬불하고 좁은 길";
            comp.shardColor = new Color(1f, 0.78f, 0.38f, 1f); comp.cameraCollision = true;
        }
        comp.shardHeight = shardHeight;
        comp.shardCount = 5;
        EditorUtility.SetDirty(comp);

        // 2) 걷는 길(「공간」 기준 좌표)을 따라 거리 재기
        var vt = village.transform; var route = village.route;
        var cum = new float[route.Count];
        for (int i = 1; i < route.Count; i++) cum[i] = cum[i - 1] + Flat(route[i] - route[i - 1]);
        float total = cum[cum.Length - 1];

        // 3) 자리 오브젝트 다시 만들기
        var old = comp.transform.Find(NonteulShardsBase.SpotsName);
        if (old) Undo.DestroyObjectImmediate(old.gameObject);
        var rootT = new GameObject(NonteulShardsBase.SpotsName).transform;
        Undo.RegisterCreatedObjectUndo(rootT.gameObject, "빛 조각 자리");
        rootT.SetParent(comp.transform, false);

        string log = "";
        int onRoute = scatter ? Mathf.Clamp(routeShards, 0, 4) : 4;
        var roadAll = RoadLoop();
        for (int k = 0; k < 4; k++)
        {
            if (k >= onRoute)
            {
                // 마을 길 위 (정한 방향 쪽)
                float ang = villageAngles != null && villageAngles.Length > 0 ? villageAngles[(k - onRoute) % villageAngles.Length] : 180f;
                int ri = Mathf.RoundToInt(Mathf.Repeat(ang, 360f) / 360f * (roadAll.Count - 1));
                var rp = roadAll[ri];
                var wv = vt.TransformPoint(new Vector3(rp.x, shardHeight, rp.y));
                var cv = new GameObject("조각 " + (k + 1) + " (마을)").transform; cv.SetParent(rootT, false); cv.position = wv;
                log += " 마을" + Mathf.RoundToInt(ang) + "°";
                continue;
            }
            float s = Mathf.Min(firstAt + spacing * k, total - 2f);
            Vector3 p = AtDistance(route, cum, s, out Vector3 tan);
            var side = new Vector3(tan.z, 0, -tan.x) * ((k % 2 == 0 ? 1f : -1f) * zigzag);
            var w = vt.TransformPoint(p + side + Vector3.up * shardHeight);
            var c = new GameObject("조각 " + (k + 1)).transform; c.SetParent(rootT, false); c.position = w;
            log += " " + s.ToString("F0") + "m";
        }

        // 4) 마지막 조각: 계단 끝에서 가장 가까운 마을 길 → 집이 없는 쪽으로 길을 따라 lastPathLength 만큼
        var endL = route[route.Count - 1];
        var road = RoadLoop();
        int i0 = 0; float bd = float.MaxValue;
        for (int i = 0; i < road.Count; i++) { float d = (road[i] - new Vector2(endL.x, endL.z)).sqrMagnitude; if (d < bd) { bd = d; i0 = i; } }
        Vector2 a = Walk(road, i0, +1, lastPathLength), b = Walk(road, i0, -1, lastPathLength);
        Vector2 lastXZ = HouseClear(a) >= HouseClear(b) ? a : b;
        var lastW = vt.TransformPoint(new Vector3(lastXZ.x, shardHeight, lastXZ.y));
        var lt = new GameObject(NonteulShardsBase.LastSpotName).transform; lt.SetParent(rootT, false); lt.position = lastW;

        Selection.activeObject = rootT.gameObject;
        MarkDirty(this); EditorSceneManager.MarkSceneDirty(gameObject.scene);
        Debug.Log("[가까운 빛 조각] 조각 4개를 놓았어요 (" + log + " ), 마지막 조각은 계단 아래 마을 길에 놓았어요 (논두렁 길 도전 없이 바로 얻어요). Ctrl+S로 저장하세요.");
    }

    public void Remove()
    {
        if (createdSettings != null) { Undo.DestroyObjectImmediate(createdSettings); createdSettings = null; }
        else
        {
            var comp = FindAnyObjectByType<NonteulShardsBase>(FindObjectsInactive.Include);
            if (comp != null)
            {
                var old = comp.transform.Find(NonteulShardsBase.SpotsName); if (old) Undo.DestroyObjectImmediate(old.gameObject);
                if (comp is NonteulShardsEasy) { var go = comp.gameObject; Undo.DestroyObjectImmediate(comp); Undo.AddComponent<NonteulShards>(go); }
            }
        }
        MarkDirty(this); EditorSceneManager.MarkSceneDirty(gameObject.scene);
        Debug.Log("[가까운 빛 조각] 놓은 자리를 지웠어요. 이제 팀원 패키지의 원래 자동 배치로 돌아가요.");
    }

    void MarkDirty(Object o) { if (o != null) EditorUtility.SetDirty(o); }
#endif

    // ---------------- 도우미 ----------------
    static float Flat(Vector3 d) { d.y = 0; return d.magnitude; }

    static Vector3 AtDistance(List<Vector3> r, float[] cum, float s, out Vector3 tan)
    {
        int i = 1; while (i < r.Count - 1 && cum[i] < s) i++;
        float seg = Mathf.Max(1e-4f, cum[i] - cum[i - 1]); float t = Mathf.Clamp01((s - cum[i - 1]) / seg);
        tan = r[i] - r[i - 1]; tan.y = 0; tan = tan.sqrMagnitude > 1e-8f ? tan.normalized : Vector3.forward;
        return Vector3.Lerp(r[i - 1], r[i], t);
    }

    // ㄹ길·마을 스크립트의 마을 길과 같은 식 (「공간」 기준)
    static List<Vector2> RoadLoop()
    {
        var o = new List<Vector2>(); const int N = 900;
        for (int i = 0; i <= N; i++)
        {
            float th = i / (float)N * Mathf.PI * 2f, c = Mathf.Cos(th), s = Mathf.Sin(th), n = 3.5f;
            float r = 1f / Mathf.Pow(Mathf.Pow(Mathf.Abs(c / 21.5f), n) + Mathf.Pow(Mathf.Abs(s / 26f), n), 1f / n);
            r += 1.8f * Mathf.Sin(5f * th + 0.7f) + 0.8f * Mathf.Sin(9f * th);
            o.Add(new Vector2(-1.5f + c * r, 3f + s * r));
        }
        return o;
    }
    static Vector2 Walk(List<Vector2> road, int i0, int dir, float len)
    {
        int n = road.Count - 1; int i = i0; float acc = 0;
        while (acc < len) { int j = ((i + dir) % n + n) % n; acc += Vector2.Distance(road[i], road[j]); i = j; }
        return road[i];
    }
    static readonly Vector2[] HOUSES = { new Vector2(24.7f, 18.1f), new Vector2(-19.5f, 30.8f), new Vector2(-32.0f, 15.0f), new Vector2(-30.2f, 0.4f), new Vector2(-31.3f, -14.2f), new Vector2(25.0f, -6.7f) };
    static float HouseClear(Vector2 p) { float m = float.MaxValue; foreach (var h in HOUSES) m = Mathf.Min(m, Vector2.Distance(p, h)); return m; }
}

#if UNITY_EDITOR
[CustomEditor(typeof(NonteulShardsNear))]
public class NonteulShardsNearEditor : Editor
{
    public override void OnInspectorGUI()
    {
        var s = (NonteulShardsNear)target;
        EditorGUILayout.HelpBox("팀원의 빛 조각 패키지는 그대로 두고, 조각 자리만 시작 지점 가까이(걸어가는 길 위)로 정하고, 마지막 조각의 논두렁 길 도전은 빼요.\n버튼을 누른 뒤 Ctrl+S로 저장하세요.", MessageType.Info);
        GUILayout.Space(4);
        if (GUILayout.Button("⭐ 가까운 빛 조각 자리 놓기", GUILayout.Height(40))) s.Place();
        if (GUILayout.Button("되돌리기 (팀원 자동 배치로)", GUILayout.Height(24))) s.Remove();
        GUILayout.Space(8);
        DrawDefaultInspector();
    }
}
#endif
