using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// [논틀밭틀] 빛 조각 — 벼 이삭
//  · 조각: 바람에 살랑이는 황금빛 벼 이삭
//  · 마지막 조각: 꼬불꼬불 좁은 논두렁 길 끝에 있음 → 빛나는 길 시작점에서부터 길을 벗어나지 않고 걸어가야 얻음
//    길에서 벗어나면 "논에 빠졌어요!" 하고 시작점으로 돌아감 (꼬불꼬불하고 좁은 논두렁 길)
//  · 자리 조절: '마지막 조각' 점 아래 '논두렁 길 시작' 점을 옮기면 길이 시작되는 곳이 바뀜
[NonteulShardsWord("논틀밭틀")]
public class NonteulShards : NonteulShardsBase
{
    [Header("마지막 조각: 꼬불꼬불 논두렁 길")]
    [Tooltip("길 길이 (m, 직접 놓은 시작점이 없을 때)")] public float pathLength = 38f;
    [Tooltip("길 폭의 절반 (m). 이보다 벗어나면 논에 빠짐")] public float pathHalfWidth = 2f;
    [Tooltip("꼬불거리는 횟수")] [Range(1, 6)] public int wiggles = 3;
    [Tooltip("꼬불거리는 폭 (m)")] public float wiggleAmp = 4.5f;

    protected override void ApplyDefaults()
    {
        word = "논틀밭틀"; meaning = "논두렁이나 밭두렁을 따라 난 꼬불꼬불하고 좁은 길";
        shardColor = new Color(1f, 0.78f, 0.38f, 1f);
        autoArea = AutoArea.공간_전체; cameraCollision = true; shardHeight = 1.6f;
    }

    protected override Mesh BuildShardMesh()
    {
        NonteulMeshKit.Begin();
        // 휘어진 줄기
        for (int i = 0; i < 6; i++)
        {
            float u = i / 6f;
            Vector3 p = new Vector3(Mathf.Sin(u * 1.4f) * 0.25f, -0.55f + u * 1.0f, 0);
            NonteulMeshKit.Ellipsoid(p, new Vector3(0.025f, 0.11f, 0.025f), Quaternion.Euler(0, 0, -u * 50f), 6);
        }
        // 낟알
        for (int i = 0; i < 11; i++)
        {
            float u = 0.45f + i * 0.05f;
            Vector3 p = new Vector3(Mathf.Sin(u * 1.4f) * 0.25f + 0.07f * ((i % 2) * 2 - 1), -0.55f + u * 1.0f, 0.03f * ((i % 3) - 1));
            NonteulMeshKit.Ellipsoid(p, new Vector3(0.055f, 0.1f, 0.055f), Quaternion.Euler(0, 0, -u * 50f + ((i % 2) * 2 - 1) * 30f), 8);
        }
        return NonteulMeshKit.End("빛 조각 (벼 이삭)", false);
    }

    protected override void AnimateShard(Shard s, Transform cam, float t)
    {
        s.core.localPosition = Vector3.up * Mathf.Sin(t * 1.4f + s.phase) * 0.12f;
        s.core.localRotation = Quaternion.Euler(0, t * 25f + s.phase * 40f, Mathf.Sin(t * 1.3f + s.phase) * 14f);
    }

    protected override string IntroMessage { get { return "논과 밭 사이 곳곳에 빛 조각이 숨어 있어요"; } }
    protected override string FinalMessage { get { return "마지막 조각은 꼬불꼬불 논두렁 길 끝에 있어요\n빛나는 길 시작점부터, 길을 벗어나지 말고 따라가 보세요"; } }
    protected override float ChimeBase { get { return 659.25f; } }

    readonly List<Vector3> path = new List<Vector3>();
    readonly List<Transform> steps = new List<Transform>();
    readonly List<int> stepIndex = new List<int>();
    Transform startBeacon;
    bool onPath, failing;
    int progress;
    AudioClip splash;

    protected override void OnResourcesReady()
    {
        splash = NonteulSounds.Noise("첨벙", 0.8f, 0.12f, 0.01f, 5f, false, 31);
    }

    Vector3 PathStart(Vector3 end)
    {
        var lastT = transform.Find(SpotsName + "/" + LastSpotName);
        if (lastT && lastT.childCount > 0) return lastT.GetChild(0).position;
        // 12방향 중 길이 막히지 않는(벽·언덕·물건이 없는) 방향을 고름. 비슷하면 시작 지점 쪽
        Vector3 toStart = Flat(startPos - end);
        toStart = toStart.sqrMagnitude > 1e-4f ? toStart.normalized : -StartForward();
        Vector3 best = end + toStart * pathLength; float bestScore = float.MaxValue;
        for (int k = 0; k < 12; k++)
        {
            Vector3 dir = Quaternion.Euler(0, k * 30f, 0) * toStart;
            Vector3 s = end + dir * pathLength;
            s.y = GroundY(s.x, s.z);
            BuildPath(s, end);
            float score = Vector3.Angle(dir, toStart) * 0.02f;
            float baseY = path[0].y;
            for (int i = 0; i < path.Count; i += 2)
            {
                Vector3 p = path[i];
                if (Physics.CheckSphere(p + Vector3.up * 1.3f, 0.6f, ~0, QueryTriggerInteraction.Ignore)) score += 10f;
                if (Mathf.Abs(p.y - baseY) > 3f) score += 3f;
                if (!area.Contains(new Vector3(p.x, area.center.y, p.z))) score += 10f;
            }
            if (score < bestScore) { bestScore = score; best = s; }
        }
        return best;
    }

    void BuildPath(Vector3 s, Vector3 e)
    {
        path.Clear();
        Vector3 d = Flat(e - s);
        Vector3 side = Vector3.Cross(Vector3.up, d.sqrMagnitude > 1e-4f ? d.normalized : Vector3.forward);
        int n = Mathf.Max(30, Mathf.RoundToInt(d.magnitude * 2.2f));
        for (int i = 0; i <= n; i++)
        {
            float u = (float)i / n;
            Vector3 p = Vector3.Lerp(s, e, u) + side * Mathf.Sin(u * Mathf.PI * wiggles) * wiggleAmp * Mathf.Sin(u * Mathf.PI);
            p.y = GroundY(p.x, p.z) + 0.06f;
            path.Add(p);
        }
    }

    protected override IEnumerator FinalChallenge(Shard last)
    {
        finalCollectable = false;
        Vector3 e = last.t.position, s = PathStart(e);
        BuildPath(s, new Vector3(e.x, 0, e.z));
        // 길 위 디딤 빛
        float acc = 0f;
        for (int i = 1; i < path.Count; i++)
        {
            acc += Vector3.Distance(path[i - 1], path[i]);
            if (acc < 0.9f) continue;
            acc = 0f;
            var q = Part(transform, "논두렁 빛", quadMesh, glowMat, Vector3.one * 0.8f);
            q.position = path[i];
            q.rotation = Quaternion.Euler(90f, 0, 0);
            SetGlow(q.GetComponent<Renderer>(), shardColor * 0.35f, radialTex);
            steps.Add(q); stepIndex.Add(i);
        }
        startBeacon = Part(transform, "길 시작점", quadMesh, glowMat, new Vector3(1.6f, 14f, 1f));
        startBeacon.position = path[0] + Vector3.up * 7f;
        SetGlow(startBeacon.GetComponent<Renderer>(), shardColor * 1.4f, beamTex);
        yield break;
    }

    protected override void FinalUpdate(Transform cam)
    {
        if (startBeacon) Billboard(startBeacon, cam, true);
        if (failing || path.Count == 0) return;
        Vector3 c = cam.position;

        if (!onPath)
        {
            if (Flat(c - path[0]).magnitude < 2.4f)
            {
                onPath = true; progress = 0;
                ShowMessage("좁은 논두렁이에요. 조심조심 따라가요", 3f);
            }
            else if (Flat(c - lastShard.t.position).magnitude < 8f && !MessageShowing)
                ShowMessage("논두렁 길로 와야 해요 — 빛나는 길 시작점부터!", 3f);
            return;
        }

        // 길에서 얼마나 벗어났나
        float best = float.MaxValue; int bi = 0;
        for (int i = 0; i + 1 < path.Count; i++)
        {
            Vector3 a = Flat(path[i]), b = Flat(path[i + 1]), p = Flat(c);
            Vector3 ab = b - a;
            float tt = ab.sqrMagnitude < 1e-6f ? 0 : Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude);
            float d = (p - (a + ab * tt)).magnitude;
            if (d < best) { best = d; bi = i; }
        }
        bool tooHigh = c.y - GroundY(c.x, c.z) > 4.5f;
        if (best > pathHalfWidth || tooHigh || bi > progress + 12) { Fail(cam, tooHigh); return; }
        progress = Mathf.Max(progress, bi);
        for (int k = 0; k < steps.Count; k++)
            SetGlow(steps[k].GetComponent<Renderer>(), shardColor * (stepIndex[k] <= progress ? 1.6f : 0.35f), radialTex);
        if (progress >= path.Count - 4 && !finalCollectable)
        {
            finalCollectable = true;
            ShowMessage("다 왔어요!", 2f);
        }
    }

    void Fail(Transform cam, bool flew)
    {
        failing = true; onPath = false;
        Play(splash, 1f, Random.Range(0.9f, 1.1f));
        ShowMessage(flew ? "날아가면 안 돼요! 처음부터 다시" : "앗, 논에 빠졌어요! 처음부터 다시", 3f);
        float eye = Mathf.Clamp(cam.position.y - GroundY(cam.position.x, cam.position.z), 1.2f, 2.5f);
        Vector3 back = path[0] + Vector3.up * eye;
        Vector3 look = Flat(path[Mathf.Min(6, path.Count - 1)] - path[0]);
        StartCoroutine(FadeScreen(new Color(0.05f, 0.08f, 0.06f), 0.25f, 0.25f, 0.5f, () =>
        {
            cam.position = back;
            if (look.sqrMagnitude > 1e-4f && ec) { ec.transform.rotation = Quaternion.LookRotation(look.normalized, Vector3.up); ec.enabled = false; ec.enabled = true; } // 다시 켜면 시선 각도를 새로 맞춤
            progress = 0;
            for (int k = 0; k < steps.Count; k++) SetGlow(steps[k].GetComponent<Renderer>(), shardColor * 0.35f, radialTex);
            failing = false;
        }));
    }

    protected override void OnFinalCollected()
    {
        foreach (var q in steps) if (q) { Burst(q.position, 0.2f, 4); Destroy(q.gameObject); }
        steps.Clear();
        if (startBeacon) Destroy(startBeacon.gameObject);
    }

#if UNITY_EDITOR
    protected override void EditorExtraMarkers(Transform lastMarker, Vector3 start)
    {
        var c = new GameObject("논두렁 길 시작").transform;
        c.SetParent(lastMarker, false);
        c.position = PathStart(lastMarker.position);
    }
#endif
}
