using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// [길차다] 빛 조각 — 반딧불 씨앗
//  · 조각: 네 장의 잎이 달린 빛나는 씨앗이 천천히 맴돌며 떠 있음
//  · 마지막 조각: 숲 깊숙이 → 다가가면 더 깊은 곳으로 두 번 물러나고, 숲은 점점 어두워짐.
//    반딧불 길을 따라 끝까지 들어가야 얻음 (나무가 우거져 깊숙하다 / 알차게 길다)
//  · 자리 조절: '마지막 조각' 점 아래 '더 깊은 곳 1, 2' 점을 옮기면 물러나는 자리가 바뀜
[GilchadaShardsWord("길차다")]
public class GilchadaShards : GilchadaShardsBase
{
    [Header("마지막 조각: 깊은 숲으로")]
    [Tooltip("몇 번 더 깊이 물러날지")] [Range(0, 4)] public int deeperSteps = 2;
    [Tooltip("한 번에 세계수 둘레를 몇 도 돌아 물러날지 (직접 놓은 점이 없을 때)")] public float deeperDegrees = 75f;
    [Tooltip("이만큼(m) 다가가면 물러남")] public float approachRadius = 7f;
    [Tooltip("한 단계마다 숲이 어두워지는 정도")] public float darknessPerStep = 0.015f;
    [Tooltip("반딧불 수")] [Range(8, 80)] public int fireflies = 34;

    protected override void ApplyDefaults()
    {
        word = "길차다"; meaning = "나무가 우거져 깊숙하다";
        shardColor = new Color(0.78f, 1f, 0.45f, 1f);
        autoArea = AutoArea.시작_앞쪽_길; cameraCollision = false; shardHeight = 1.5f; minGap = 12f;
    }

    // ── 길차다 숲에 맞춘 자리: 숲길을 따라 4개, 마지막은 세계수 공터 안쪽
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

    protected override List<Vector3> AutoSpots(int count, out Vector3 last, bool log)
    {
        var rng = randomEachPlay && Application.isPlaying ? new System.Random() : new System.Random(seed);
        var list = new List<Vector3>();
        float z0 = -6f, z1 = GilchadaForest.TREE.z - clearingEdge - 4f;
        for (int i = 0; i < count; i++)
        {
            float u = count <= 1 ? 0.5f : (float)i / (count - 1);
            float z = Mathf.Lerp(z0, z1, u) + (float)(rng.NextDouble() * 2 - 1) * 3f;
            float x = GilchadaForest.PathX(z) + (float)(rng.NextDouble() * 2 - 1) * 1.8f;
            list.Add(W(x, z, shardHeight));
        }
        last = RingPoint(lastAngle);
        if (log) Debug.Log("[빛 조각] 길차다 숲길 자동 배치: " + count + "개 + 마지막 1개");
        return list;
    }

    [Tooltip("공터 안 마지막 조각 위치 (세계수 둘레 각도, 0 = 숲길 반대편)")] public float lastAngle = 40f;
    [Tooltip("세계수에서 마지막 조각까지 거리 (m)")] public float ringRadius = 16f;
    const float clearingEdge = 20f;

    Vector3 RingPoint(float deg)
    {
        float a = deg * Mathf.Deg2Rad;
        Vector3 c = GilchadaForest.TREE;
        return W(c.x + Mathf.Sin(a) * ringRadius, c.z + Mathf.Cos(a) * ringRadius, shardHeight);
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

    protected override string IntroMessage { get { return "우거진 숲 곳곳에 빛 조각이 숨어 있어요"; } }
    protected override string FinalMessage { get { return "마지막 조각은 숲 깊숙한 곳에 있어요\n반딧불을 따라 깊이, 더 깊이 들어가 보세요"; } }
    protected override float ChimeBase { get { return 783.99f; } }

    readonly List<Transform> flies = new List<Transform>();
    readonly List<Vector3> flyHome = new List<Vector3>();
    float fogAdded, baseAmbient = -1f;
    AudioClip whoosh;

    protected override void OnResourcesReady()
    {
        whoosh = GilchadaSounds.Noise("바스락", 0.9f, 0.25f, 0.05f, 4f, false, 21);
    }

    List<Vector3> DeepPoints(Vector3 last)
    {
        var list = new List<Vector3> { last };
        var lastT = transform.Find(SpotsName + "/" + LastSpotName);
        if (lastT && lastT.childCount > 0)
        {
            foreach (Transform c in lastT) list.Add(c.position);
            return list;
        }
        // 세계수 둘레를 따라 더 안쪽(뒤쪽)으로 돌아 들어감
        for (int i = 1; i <= deeperSteps; i++) list.Add(RingPoint(lastAngle + deeperDegrees * i));
        return list;
    }

    protected override IEnumerator FinalChallenge(Shard last)
    {
        finalCollectable = false;
        var points = DeepPoints(last.t.position);
        if (baseAmbient < 0f) baseAmbient = RenderSettings.ambientIntensity;
        for (int stage = 0; stage < points.Count; stage++)
        {
            Darken(stage + 1);
            SpawnFireflies(Cam.position, last.t.position);
            bool final = stage == points.Count - 1;
            if (final) { finalCollectable = true; yield break; }
            while (Vector3.Distance(Cam.position, last.t.position) > approachRadius) yield return null;
            // 다가가면 더 깊은 곳으로 물러남
            Play(whoosh, 1f, 1f);
            ShowMessage(stage == points.Count - 2 ? "더 깊숙이… 거의 다 왔어요" : "조각이 숲 더 깊은 곳으로 물러났어요", 3f);
            Vector3 a = last.t.position, b = points[stage + 1];
            Vector3 c = (a + b) * 0.5f + Vector3.up * 4f;
            for (float t = 0; t < 1.8f; t += Time.deltaTime)
            {
                last.t.position = Bezier(a, c, b, EaseInOut(t / 1.8f));
                yield return null;
            }
            last.t.position = b;
        }
        finalCollectable = true;
    }

    void Darken(int stage)
    {
        float want = darknessPerStep * stage;
        RenderSettings.fogDensity += want - fogAdded;
        fogAdded = want;
        RenderSettings.ambientIntensity = baseAmbient * Mathf.Clamp01(1f - 0.18f * stage);
    }

    void SpawnFireflies(Vector3 from, Vector3 to)
    {
        foreach (var f in flies) if (f) Destroy(f.gameObject);
        flies.Clear(); flyHome.Clear();
        Vector3 mid = (from + to) * 0.5f + Vector3.Cross(Vector3.up, Flat(to - from).normalized) * Random.Range(-6f, 6f);
        for (int i = 0; i < fireflies; i++)
        {
            float u = (i + 0.5f) / fireflies;
            Vector3 p = Bezier(from, mid, to, u) + Random.insideUnitSphere * 1.2f;
            p.y = GroundY(p.x, p.z) + Random.Range(0.6f, 2.4f);
            var f = Part(transform, "반딧불", quadMesh, glowMat, Vector3.one * Random.Range(0.25f, 0.45f));
            f.position = p;
            SetGlow(f.GetComponent<Renderer>(), new Color(0.9f, 1f, 0.5f) * 2.5f, radialTex);
            flies.Add(f); flyHome.Add(p);
        }
    }

    protected override void FinalUpdate(Transform cam)
    {
        float t = Time.time;
        for (int i = 0; i < flies.Count; i++)
        {
            var f = flies[i];
            if (!f) continue;
            f.position = flyHome[i] + new Vector3(Mathf.Sin(t * 0.8f + i), Mathf.Sin(t * 1.3f + i * 2f) * 0.4f, Mathf.Cos(t * 0.7f + i)) * 0.35f;
            Billboard(f, cam, false);
            float blink = Mathf.Clamp01(0.5f + 0.5f * Mathf.Sin(t * 2.2f + i * 1.7f));
            float near = Vector3.Distance(cam.position, f.position) < 5f ? 1.6f : 1f;
            f.localScale = Vector3.one * (0.15f + 0.3f * blink) * near;
        }
    }

    protected override void OnFinalCollected()
    {
        foreach (var f in flies) if (f) Burst(f.position, 0.3f, 6);
        foreach (var f in flies) if (f) Destroy(f.gameObject);
        flies.Clear();
        Darken(0);
    }

    void OnDestroy()
    {
        RenderSettings.fogDensity -= fogAdded; fogAdded = 0f;
        if (baseAmbient >= 0f) RenderSettings.ambientIntensity = baseAmbient;
    }

#if UNITY_EDITOR
    protected override void EditorExtraMarkers(Transform lastMarker, Vector3 start)
    {
        var pts = DeepPoints(lastMarker.position);
        for (int i = 1; i < pts.Count; i++)
        {
            var c = new GameObject("더 깊은 곳 " + i).transform;
            c.SetParent(lastMarker, false); c.position = pts[i];
        }
    }
#endif
}
