using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

// [살천스럽다] 빛 조각 — 얼음 결정
//  · 조각: 빙글빙글 도는 푸른 얼음 결정
//  · 마지막 조각: 매서운 눈보라 속 → 바람에 밀리면서도 뚫고 나아가야 닿음 (쌀쌀하고 매섭다)
[SalcheonShardsWord("살천스럽다")]
public class SalcheonShards : SalcheonShardsBase
{
    [Header("마지막 조각: 눈보라 뚫고 나아가기")]
    [Tooltip("이 거리(m) 안에서 바람이 밀어냄")] public float stormRadius = 16f;
    [Tooltip("평소 미는 세기 (m/초). 걷는 속도는 3")] public float pushBase = 1.6f;
    [Tooltip("돌풍이 몰아칠 때 더해지는 세기 (m/초)")] public float gustExtra = 3.4f;
    [Tooltip("돌풍 간격 (초)")] public Vector2 gustEvery = new Vector2(3.5f, 6f);
    [Tooltip("돌풍 길이 (초)")] public float gustSeconds = 1.4f;

    protected override void ApplyDefaults()
    {
        word = "살천스럽다"; meaning = "쌀쌀하고 매섭다";
        shardColor = new Color(0.55f, 0.85f, 1f, 1f);
        autoArea = AutoArea.공간_전체; cameraCollision = true; shardHeight = 1.8f;
    }

    protected override Mesh BuildShardMesh()
    {
        var m = SalcheonMeshKit.Crystal();
        var v = m.vertices;
        for (int i = 0; i < v.Length; i++) v[i] *= 0.8f;
        m.vertices = v; m.RecalculateBounds();
        return m;
    }

    protected override string FinalMessage { get { return "마지막 조각은 매서운 눈보라 속에 있어요\n쌀쌀하고 매서운 바람을 뚫고 나아가세요"; } }
    protected override float ChimeBase { get { return 987.8f; } }

    ParticleSystem storm;
    AudioSource wind;
    Volume gustVolume;
    float fogExtra, gustK, gustNext, gustUntil, lastFx;

    protected override void OnResourcesReady()
    {
        wind = gameObject.AddComponent<AudioSource>(); wind.playOnAwake = false; wind.loop = true; wind.spatialBlend = 0f; wind.volume = 0f;
        wind.clip = SalcheonSounds.Noise("눈보라", 4f, 0.08f, 0f, 0f, true, 5);
        foreach (var v in FindObjectsByType<Volume>(FindObjectsSortMode.None))
            if (v.name.Contains("돌풍")) { gustVolume = v; break; }
    }

    protected override IEnumerator FinalChallenge(Shard last)
    {
        gustNext = Time.time + 2f;
        MakeStorm(last.t.position);
        wind.Play();
        yield break;
    }

    protected override void FinalLateUpdate(Transform cam)
    {
        float t = Time.time;
        if (t > gustNext) { gustUntil = t + gustSeconds; gustNext = t + Random.Range(gustEvery.x, gustEvery.y); }
        float gTarget = t < gustUntil ? 1f : 0f;
        gustK = Mathf.MoveTowards(gustK, gTarget, Time.deltaTime * (gTarget > gustK ? 4f : 1.5f));

        Vector3 d = cam.position - lastShard.t.position; d.y = 0;
        float dist = d.magnitude;
        float close = dist < stormRadius ? 1f - Mathf.InverseLerp(collectRadius, stormRadius, dist) : 0f;
        float fx = Mathf.Clamp01(close * (0.55f + 0.45f * gustK) + (dist < stormRadius * 2f ? 0.15f : 0f));
        if (close > 0f && !Paused && dist > 0.01f)
        {
            float push = (pushBase + gustExtra * gustK) * Mathf.Lerp(0.5f, 1.1f, close);
            cam.position += d / dist * push * Time.deltaTime;
            shake = Random.insideUnitSphere * 0.05f * (close + gustK);
            if (!MessageShowing) ShowMessage("매서운 눈보라! W를 꾹 누르고, Shift로 힘껏 나아가세요", 3f);
        }
        SetFx(fx);
    }

    void SetFx(float k)
    {
        if (k <= 0f && lastFx <= 0f) return;
        lastFx = k;
        float extra = 0.035f * k;
        RenderSettings.fogDensity += extra - fogExtra;
        fogExtra = extra;
        if (gustVolume) gustVolume.weight = k;
        if (wind) wind.volume = volume * k;
        if (storm) { var em = storm.emission; em.rateOverTimeMultiplier = finalActive ? 300f + 1500f * k : 0f; }
    }

    protected override void OnFinalCollected()
    {
        if (storm) storm.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        SetFx(0f);
        if (wind) wind.Stop();
    }

    void OnDestroy()
    {
        RenderSettings.fogDensity -= fogExtra; fogExtra = 0f;
        if (gustVolume) gustVolume.weight = 0f;
    }

    void MakeStorm(Vector3 at)
    {
        var go = new GameObject("마지막 조각 눈보라");
        go.transform.SetParent(transform, false);
        go.transform.position = at;
        storm = go.AddComponent<ParticleSystem>();
        storm.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = storm.main;
        main.loop = true; main.startLifetime = 1.6f; main.startSpeed = new ParticleSystem.MinMaxCurve(10f, 16f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.09f); main.startColor = new Color(1f, 1f, 1f, 0.55f);
        main.maxParticles = 6000; main.simulationSpace = ParticleSystemSimulationSpace.World;
        var sh = storm.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 1.5f;
        var em = storm.emission; em.rateOverTime = 300f;
        var nz = storm.noise; nz.enabled = true; nz.strength = 1.5f; nz.frequency = 0.4f;
        var col = storm.colorOverLifetime; col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
        col.color = new ParticleSystem.MinMaxGradient(g);
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = partMat; r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.06f; r.lengthScale = 1f;
        r.shadowCastingMode = ShadowCastingMode.Off;
        storm.Play();
    }
}
