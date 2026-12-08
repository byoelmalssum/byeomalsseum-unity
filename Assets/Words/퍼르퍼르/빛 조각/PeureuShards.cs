using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

// [퍼르퍼르] 빛 조각 — 꽃잎
//  · 조각: 바람에 하늘거리는 빛나는 꽃잎
//  · 마지막 조각: 다가가면 바람을 타고 퍼르르 날아가 버림 → 쫓아가서 잡아야 얻음.
//    한참 쫓으면 지쳐서 천천히 내려앉음 (얇은 것이 바람에 가볍게 날리는 모양)
[PeureuShardsWord("퍼르퍼르")]
public class PeureuShards : PeureuShardsBase
{
    [Header("마지막 조각: 바람 따라 날아가는 조각 쫓기")]
    [Tooltip("이 거리(m) 안으로 오면 날아감")] public float fleeRadius = 9f;
    [Tooltip("날아가는 빠르기 (m/초). 걷는 속도는 3")] public float fleeSpeed = 4.2f;
    [Tooltip("이만큼(초) 쫓기면 지쳐서 느려짐")] public float tireSeconds = 14f;
    [Tooltip("퍼르르 바람 간격 (초)")] public Vector2 gustEvery = new Vector2(0.7f, 1.5f);

    protected override void ApplyDefaults()
    {
        word = "퍼르퍼르"; meaning = "얇은 천이나 종이가 바람에 가볍게 날리는 모양";
        shardColor = new Color(1f, 0.78f, 0.9f, 1f);
        autoArea = AutoArea.공간_전체; cameraCollision = true; shardHeight = 1.8f;
    }

    // 살짝 휜 꽃잎 (앞뒤 둘 다 보이게)
    protected override Mesh BuildShardMesh()
    {
        PeureuMeshKit.Begin();
        const int NU = 12, NV = 6;
        var g = new Vector3[NU + 1, NV + 1];
        for (int i = 0; i <= NU; i++)
            for (int j = 0; j <= NV; j++)
            {
                float u = (float)i / NU, v = (float)j / NV * 2f - 1f;
                float w = Mathf.Pow(Mathf.Sin(u * Mathf.PI), 0.7f) * 0.32f * (1f - 0.35f * u) + 0.01f;
                g[i, j] = new Vector3(v * w, u * 1.0f - 0.5f, 0.12f * v * v + 0.1f * Mathf.Sin(u * Mathf.PI));
            }
        for (int i = 0; i < NU; i++)
            for (int j = 0; j < NV; j++)
            {
                Vector3 a = g[i, j], b = g[i + 1, j], c = g[i, j + 1], d = g[i + 1, j + 1];
                PeureuMeshKit.Tri(a, b, c, Vector3.forward); PeureuMeshKit.Tri(b, d, c, Vector3.forward);
                PeureuMeshKit.Tri(a, b, c, Vector3.back); PeureuMeshKit.Tri(b, d, c, Vector3.back);
            }
        return PeureuMeshKit.End("빛 조각 (꽃잎)", false);
    }

    protected override void AnimateShard(Shard s, Transform cam, float t)
    {
        s.core.localPosition = new Vector3(Mathf.Sin(t * 0.9f + s.phase) * 0.3f, Mathf.Sin(t * 2f + s.phase) * 0.3f, Mathf.Cos(t * 0.8f + s.phase) * 0.3f);
        s.core.localRotation = Quaternion.Euler(Mathf.Sin(t * 4.3f + s.phase) * 30f, t * 70f + s.phase * 50f, Mathf.Cos(t * 3.7f + s.phase) * 25f);
    }

    protected override string IntroMessage { get { return "바람 부는 언덕 곳곳에 빛 조각이 날리고 있어요"; } }
    protected override string FinalMessage { get { return "마지막 조각이 바람을 타고 퍼르르 날아다녀요\n쫓아가서 잡아 보세요!"; } }
    protected override float ChimeBase { get { return 1046.5f; } }

    Vector3 vel;
    float chase, nextGust;
    bool tired;
    ParticleSystem petals;
    AudioClip flutter;

    protected override void OnResourcesReady()
    {
        flutter = PeureuSounds.Noise("퍼르르", 0.5f, 0.35f, 0.02f, 7f, false, 41);
    }

    protected override IEnumerator FinalChallenge(Shard last)
    {
        finalCollectable = true;
        vel = Vector3.zero; chase = 0f; tired = false; nextGust = Time.time + 1f;
        MakePetals(last.t);
        yield break;
    }

    protected override void FinalUpdate(Transform cam)
    {
        if (Paused || lastShard == null) return;
        var t = lastShard.t;
        float dt = Time.deltaTime;
        Vector3 d = Flat(t.position - cam.position);
        float dist = d.magnitude;
        if (dist < fleeRadius)
        {
            chase += dt;
            if (!tired && chase > tireSeconds)
            {
                tired = true;
                ShowMessage("조각이 지쳤어요… 지금이에요!", 3f);
            }
            Vector3 away = dist > 0.01f ? d / dist : Random.onUnitSphere;
            vel += away * fleeSpeed * (tired ? 0.6f : 2.2f) * dt;
            if (Time.time > nextGust)
            {
                nextGust = Time.time + Random.Range(gustEvery.x, gustEvery.y);
                Vector3 r = Random.onUnitSphere; r.y = Mathf.Abs(r.y) * 0.6f;
                vel += r * (tired ? 1.2f : 4f);
                Play(flutter, 0.7f, Random.Range(0.9f, 1.25f));
            }
        }
        vel *= Mathf.Exp(-1.4f * dt);
        float cap = tired ? fleeSpeed * 0.3f : fleeSpeed;
        if (vel.magnitude > cap) vel = vel.normalized * cap;
        Vector3 p = t.position + vel * dt;

        // 범위 안, 땅 위 1~4.5m
        Vector3 min = area.min + new Vector3(area.size.x * 0.08f, 0, area.size.z * 0.08f), max = area.max - new Vector3(area.size.x * 0.08f, 0, area.size.z * 0.08f);
        if (p.x < min.x || p.x > max.x) { vel.x = -vel.x; p.x = Mathf.Clamp(p.x, min.x, max.x); }
        if (p.z < min.z || p.z > max.z) { vel.z = -vel.z; p.z = Mathf.Clamp(p.z, min.z, max.z); }
        float gy = GroundY(p.x, p.z);
        float lo = gy + (tired ? 0.8f : 1.2f), hi = gy + 4.5f;
        if (p.y < lo) { p.y = Mathf.Lerp(p.y, lo, 1f - Mathf.Exp(-4f * dt)); vel.y = Mathf.Max(vel.y, 0f); }
        if (p.y > hi) { p.y = Mathf.Lerp(p.y, hi, 1f - Mathf.Exp(-4f * dt)); vel.y = Mathf.Min(vel.y, 0f); }
        // 벽·나무 속으로는 안 들어감
        if (Physics.CheckSphere(p, 0.5f, ~0, QueryTriggerInteraction.Ignore)) { vel = -vel * 0.6f + Vector3.up * 0.5f; return; }
        t.position = p;
    }

    protected override void OnFinalCollected()
    {
        if (petals) petals.Stop(true, ParticleSystemStopBehavior.StopEmitting);
    }

    void MakePetals(Transform follow)
    {
        var go = new GameObject("꽃잎 흩날림");
        go.transform.SetParent(follow, false);
        petals = go.AddComponent<ParticleSystem>();
        petals.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = petals.main;
        main.loop = true; main.startLifetime = new ParticleSystem.MinMaxCurve(1f, 2.2f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 1.2f); main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.2f);
        main.startColor = shardColor * 1.5f; main.gravityModifier = -0.02f; main.maxParticles = 500;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var sh = petals.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.5f;
        var em = petals.emission; em.rateOverTime = 30f;
        var nz = petals.noise; nz.enabled = true; nz.strength = 0.8f; nz.frequency = 0.6f;
        var sol = petals.sizeOverLifetime; sol.enabled = true; sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, 1), new Keyframe(1, 0)));
        var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = partMat; r.shadowCastingMode = ShadowCastingMode.Off;
        petals.Play();
    }
}
