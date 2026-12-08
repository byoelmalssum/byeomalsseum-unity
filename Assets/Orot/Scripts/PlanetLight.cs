using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

// 행성 밝히기 (행성우주 씬)
// 글자별(별우주에서 쓰던 별 디자인)을 Word Star 칸에 넣으면:
//   꺼진 글자별 → 별빛 5개가 흡수 → 글자별이 켜짐 → 밝은 행성으로 바뀜
// 행성 모델에 붙이면 플레이할 때 상태에 따라:
//   · 아직 못 되찾은 행성  → 빛을 잃은 흑백 행성
//   · 방금 체험한 행성      → 모아 온 별빛들이 반짝 나타났다가 곡선을 그리며 슉슉 행성 속으로, 다 들어가면 불이 켜지며 번쩍 + 후광
//   · 전에 되찾은 행성      → 처음부터 빛나는 행성
// 어떤 단어를 체험했는지는 단어 공간에서 PlanetJourney.FinishWord("단어", 별빛개수) 로 알려줌
public class PlanetLight : MonoBehaviour
{
    [Header("이 행성의 단어")]
    [Tooltip("이 행성에 속한 단어들 (단어 공간 씬의 단어와 같게)")]
    public string[] words = { "길차다", "우북하다" };
    [Tooltip("행성우주 씬만 바로 플레이할 때, 이 행성을 '방금 되찾은 행성'으로 미리보기")]
    public bool previewAsLatest = false;
    [Tooltip("미리보기 때 날아올 별빛 개수")] public int previewLights = 5;

    [Header("글자별 (별우주에서 쓰던 별 디자인)")]
    [Tooltip("이 오브젝트의 자식으로 넣은 별 디자인. 비워 두면 행성만 흑백 → 색으로 바뀜")]
    public Transform wordStar;
    [Tooltip("글자별이 켜진 뒤 행성으로 바뀌는 시간 (초)")] public float morphSeconds = 1.8f;
    [Tooltip("글자별이 켜진 뒤 행성으로 바뀌기 전까지 (초)")] public float starHold = 0.8f;

    [Header("빛을 잃은 모습")]
    [Tooltip("빛을 잃었을 때 밝기 (0 = 깜깜, 1 = 원래 밝기)")] [Range(0, 1)] public float dimness = .35f;

    [Header("별빛이 날아와 밝히기")]
    [Tooltip("씬이 시작되고 몇 초 뒤에 별빛이 날아오기 시작할지")] public float startDelay = 1.5f;
    [Tooltip("별빛들이 화면 앞에 반짝 나타나 있는 시간 (초)")] public float appearSeconds = .9f;
    [Tooltip("별빛 하나가 행성까지 날아가는 시간 (초)")] public float flySeconds = .7f;
    [Tooltip("별빛들이 출발하는 간격 (초)")] public float interval = .22f;
    public Color starlightColor = new Color(1f, .92f, .66f);

    [Header("다 밝혀졌을 때")]
    [Tooltip("후광·빛 가루 색. 투명(A=0)이면 행성 재질 색을 자동으로 씀")] public Color planetColor = new Color(0, 0, 0, 0);
    public Color flashColor = new Color(1f, .93f, .7f);
    public float flashIntensity = 6f;
    [Tooltip("불이 켜진 뒤 행성 자체가 계속 빛나는 정도 (0 = 안 빛남)")] [Range(0, 2)] public float litGlow = .35f;
    [Tooltip("행성 뒤 후광 밝기")] [Range(0, 3)] public float auraStrength = .8f;
    [Tooltip("후광 크기 (행성 크기의 몇 배)")] [Range(1, 5)] public float auraSize = 2.6f;
    [Tooltip("별빛이 들어갈 때·번쩍일 때 행성 표면이 밝아지는 정도")] [Range(0, 2)] public float flashGlow = .5f;
    [Tooltip("행성이 도는 속도 (도/초)")] public float spin = 8f;
    public UnityEvent onLit;

    readonly List<MeshRenderer> rends = new List<MeshRenderer>();
    float starLit, starVis, planetVis = 1f;      // 글자별 밝기 · 글자별 보임 · 행성 보임 (0~1)
    Vector3 starBase; Vector3 starCenter;
    readonly List<Transform> planetKids = new List<Transform>();
    readonly List<Vector3> planetKidScales = new List<Vector3>();
    MaterialPropertyBlock mpb;
    float size = 1f, lit;          // lit: 0 = 흑백, 1 = 원래 색
    Vector3 center, baseScale;
    static Material orbMat, trailMat, dustMat;

    /// 이번에 별빛을 받아 불이 켜질 행성인지 (PlanetFinale가 확인)
    public bool WillRestore =>
        PlanetJourney.IsLatest(words) ||
        (previewAsLatest && string.IsNullOrEmpty(PlanetJourney.Latest) && PlanetJourney.Restored.Count == 0);   // 미리보기는 아무것도 체험 안 했을 때만
    /// 불 켜지는 연출이 다 끝났는지
    public bool Done { get; private set; }
    /// 행성 중심과 크기 (카메라 연출용)
    public Vector3 Center => center;
    public float Size => size;

    void Start()
    {
        mpb = new MaterialPropertyBlock();
        baseScale = transform.localScale;
        RefreshRenderers();
        var sc = GetComponentInChildren<SphereCollider>();           // 팀원 행성 프리팹은 구 콜라이더로 크기를 잼 (털 때문에 화면 크기가 부풀려지지 않게)
        if (sc != null)
        {
            center = sc.transform.TransformPoint(sc.center);
            Vector3 ls = sc.transform.lossyScale;
            size = sc.radius * 2f * Mathf.Max(ls.x, ls.y, ls.z);
        }
        else if (rends.Count > 0)
        {
            Bounds b = rends[0].bounds;
            foreach (var r in rends) b.Encapsulate(r.bounds);
            size = Mathf.Max(b.size.x, b.size.y, b.size.z); center = b.center;
        }
        else center = transform.position;

        bool latest = WillRestore;
        bool restoredBefore = PlanetJourney.IsRestored(words) && !latest;

        if (wordStar)
        {
            starBase = wordStar.localScale;
            foreach (Transform c in transform) if (c != wordStar) { planetKids.Add(c); planetKidScales.Add(c.localScale); }
            var srs = wordStar.GetComponentsInChildren<Renderer>();
            if (srs.Length > 0) { Bounds sb = srs[0].bounds; foreach (var r in srs) sb.Encapsulate(r.bounds); starCenter = sb.center; }
            else starCenter = wordStar.position;
            // 아직 못 되찾은 단어 = 꺼진 글자별, 되찾은 단어 = 밝은 행성
            starVis = restoredBefore ? 0f : 1f;
            planetVis = restoredBefore ? 1f : 0f;
            starLit = 0f;
        }

        if (restoredBefore) { SetLit(1); StartCoroutine(Aura()); Done = true; return; }       // 이미 되찾은 행성
        SetLit(0);                                       // 빛을 잃은 흑백 행성
        if (latest)
        {
            int n = !string.IsNullOrEmpty(PlanetJourney.Latest) ? PlanetJourney.LatestLights : previewLights;
            StartCoroutine(Restore(Mathf.Max(1, n)));
        }
    }

    void Update()
    {
        // 빛을 잃은 행성은 아주 느리게, 밝아질수록 원래 속도로
        transform.Rotate(Vector3.up, spin * Mathf.Lerp(.25f, 1f, lit) * Time.deltaTime, Space.World);
    }

    // ───────────────────────────── 별빛이 날아와 밝히기
    IEnumerator Restore(int n)
    {
        yield return new WaitForSeconds(startDelay);
        var cam = Camera.main ? Camera.main.transform : null;
        float orbSize = size * .06f;

        // 1) 모아 온 별빛들이 화면 아래에 반짝 나타남
        var orbs = new List<Transform>();
        var homes = new List<Vector3>();
        for (int i = 0; i < n; i++)
        {
            float x = n == 1 ? 0 : Mathf.Lerp(-1f, 1f, i / (float)(n - 1));
            Vector3 p = cam
                ? cam.position + cam.forward * 3.2f + cam.right * x * 2.2f + cam.up * (-1.15f + .25f * (1 - x * x))
                : center + Random.onUnitSphere * size * 3f;
            var o = MakeOrb(); o.position = p; o.localScale = Vector3.zero;
            orbs.Add(o); homes.Add(p);
        }
        for (float t = 0; t < appearSeconds; t += Time.deltaTime)
        {
            for (int i = 0; i < n; i++)
            {
                float u = Mathf.Clamp01((t - i * .08f) / .35f);
                float pop = u < 1 ? Mathf.Sin(u * Mathf.PI * .5f) * (1 + .4f * Mathf.Sin(u * Mathf.PI)) : 1;
                float twinkle = 1 + .12f * Mathf.Sin(Time.time * 9f + i * 1.7f);
                orbs[i].localScale = Vector3.one * orbSize * pop * twinkle;
                orbs[i].position = homes[i] + Vector3.up * Mathf.Sin(Time.time * 2.2f + i) * .05f;
            }
            yield return null;
        }

        // 2) 하나씩 곡선을 그리며 슉 → 행성에 들어갈 때마다 통통 + 빛 고리
        int arrived = 0;
        for (int i = 0; i < n; i++)
        {
            float side = (i % 2 == 0 ? 1 : -1) * Mathf.Lerp(.6f, 1.2f, Random.value);
            StartCoroutine(Zip(orbs[i], orbSize, side, () => { arrived++; Hit(arrived, n); }));
            yield return new WaitForSeconds(interval);
        }
        while (arrived < n) yield return null;

        // 3) 다 들어가면 불이 켜짐
        yield return new WaitForSeconds(.2f);
        if (wordStar)
        {
            // 글자별이 먼저 켜지고 → 잠깐 빛나다가 → 밝은 행성으로 바뀜
            StartCoroutine(Ring(size * .3f, size * 1.4f, .9f, starlightColor * 2.5f));
            for (float t = 0; t < 1f; t += Time.deltaTime) { starLit = Mathf.SmoothStep(0, 1, t); glow = flashColor * (1.2f * Mathf.Sin(t * Mathf.PI)); yield return null; }
            starLit = 1f; glow = Color.clear;
            yield return new WaitForSeconds(starHold);
            yield return Morph();
            SetLit(1f);
        }
        else StartCoroutine(LitTo(1f, 1.1f));
        StartCoroutine(Ring(size * .5f, size * 2.6f, 1.4f, flashColor * 3f));
        StartCoroutine(Ring(size * .5f, size * 1.8f, 1.0f, starlightColor * 2f));
        StartCoroutine(Punch(.12f, .6f));
        yield return Flash();
        StartCoroutine(Aura());
        Done = true;
        onLit?.Invoke();
    }

    // 켜진 글자별이 빙글 돌며 작아지고, 그 자리에서 밝은 행성이 피어남
    IEnumerator Morph()
    {
        lit = 1f;
        Burst();
        StartCoroutine(Ring(size * .4f, size * 2.2f, 1.2f, flashColor * 3f));
        Quaternion r0 = wordStar.localRotation;
        for (float t = 0; t < morphSeconds; t += Time.deltaTime)
        {
            float u = t / morphSeconds;
            float s1 = Mathf.Clamp01(u / 0.55f), s2 = Mathf.Clamp01((u - 0.3f) / 0.7f);
            starVis = 1f - Mathf.SmoothStep(0, 1, s1);
            wordStar.localRotation = r0 * Quaternion.Euler(0, 540f * s1 * s1, 0);
            float x = s2;
            planetVis = x <= 0 ? 0 : 1f + 2.2f * Mathf.Pow(x - 1f, 3) + 1.2f * Mathf.Pow(x - 1f, 2);   // 퐁 피어남
            glow = flashColor * (1.5f * Mathf.Sin(u * Mathf.PI));
            yield return null;
        }
        starVis = 0f; planetVis = 1f; glow = Color.clear;
        wordStar.localRotation = r0;
    }

    IEnumerator Zip(Transform orb, float orbSize, float side, System.Action onArrive)
    {
        var cam = Camera.main ? Camera.main.transform : null;
        Vector3 from = orb.position;
        Vector3 to = wordStar ? starCenter : center;
        Vector3 right = cam ? cam.right : Vector3.right;
        Vector3 mid = Vector3.Lerp(from, to, .45f) + right * side * size * 1.1f + Vector3.up * size * .5f;
        orb.GetComponent<TrailRenderer>().emitting = true;
        var sparkle = orb.GetComponentInChildren<ParticleSystem>();
        if (sparkle) sparkle.Play();

        for (float t = 0; t < flySeconds; t += Time.deltaTime)
        {
            float u = t / flySeconds;
            float e = u * u * (2.2f - 1.2f * u);                  // 살짝 머뭇 → 슉
            Vector3 a = Vector3.Lerp(from, mid, e), b = Vector3.Lerp(mid, to, e);
            orb.position = Vector3.Lerp(a, b, e);
            orb.localScale = Vector3.one * orbSize * Mathf.Lerp(1f, .5f, e);
            yield return null;
        }
        orb.localScale = Vector3.zero;
        if (sparkle) sparkle.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        var l = orb.GetComponent<Light>(); if (l) l.enabled = false;
        Destroy(orb.gameObject, 1f);
        onArrive();
    }

    // 별빛 하나가 들어갈 때: 행성이 통 튀고, 빛 고리가 퍼지고, 살짝 밝아짐
    void Hit(int k, int n)
    {
        StartCoroutine(Punch(.06f, .3f));
        StartCoroutine(Ring(size * .45f, size * 1.15f, .55f, starlightColor * 1.6f));
        StartCoroutine(GlowPulse(.35f + .4f * k / n));
        Sparks(18, size * .5f);
    }

    IEnumerator Punch(float amount, float sec)
    {
        Vector3 s0 = baseScale;
        for (float t = 0; t < sec; t += Time.deltaTime)
        {
            float u = t / sec;
            transform.localScale = s0 * (1 + amount * Mathf.Sin(u * Mathf.PI) * (1 - u));
            yield return null;
        }
        transform.localScale = s0;
    }

    IEnumerator GlowPulse(float strength)
    {
        for (float t = 0; t < .5f; t += Time.deltaTime)
        {
            float k = 1 - t / .5f;
            if (lit < .999f) glow = starlightColor * strength * k;
            yield return null;
        }
        glow = Color.clear;
    }

    // 퍼지는 빛 고리 (항상 카메라를 봄)
    IEnumerator Ring(float r0, float r1, float sec, Color c)
    {
        var q = Billboard("빛 고리", RingTex(), c);
        for (float t = 0; t < sec; t += Time.deltaTime)
        {
            float u = t / sec;
            float e = 1 - (1 - u) * (1 - u);
            Face(q);
            q.localScale = Vector3.one * Mathf.Lerp(r0, r1, e) * 2f;
            q.GetComponent<MeshRenderer>().material.SetColor("_BaseColor", c * (1 - u));
            yield return null;
        }
        Destroy(q.gameObject);
    }

    // 불이 켜진 뒤 행성 뒤에 남는 은은한 후광
    IEnumerator Aura()
    {
        var q = Billboard("후광", GlowTex(), Color.clear);
        var m = q.GetComponent<MeshRenderer>().material;
        Color c = Color.Lerp(PlanetColor(), starlightColor, .4f);
        q.localScale = Vector3.one * size * auraSize;
        for (float t = 0; ; t += Time.deltaTime)
        {
            Face(q, .2f);
            float fade = Mathf.Clamp01(t / 1.5f);
            float breathe = .8f + .2f * Mathf.Sin(t * 1.3f);
            bool shown = !Hidden;                                    // 행성이 숨겨져 있으면 후광도 숨김
            m.SetColor("_BaseColor", shown ? c * (auraStrength * fade * breathe) : Color.clear);
            yield return null;
        }
    }

    void Sparks(int count, float radius)
    {
        var go = new GameObject("반짝이");
        go.transform.position = center;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = false; main.duration = .5f; main.playOnAwake = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(.5f, 1.1f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(size * .4f, size * 1.1f);
        main.startSize = new ParticleSystem.MinMaxCurve(size * .025f, size * .06f);
        main.startColor = starlightColor * 2f;
        var em = ps.emission; em.rateOverTime = 0;
        em.SetBursts(new[] { new ParticleSystem.Burst(0, (short)count) });
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = radius;
        FadeOut(ps);
        var limit = ps.limitVelocityOverLifetime; limit.enabled = true; limit.dampen = .12f; limit.limit = 0;
        go.GetComponent<ParticleSystemRenderer>().sharedMaterial = DustMaterial();
        ps.Play();
        Destroy(go, 2f);
    }

    static void FadeOut(ParticleSystem ps)
    {
        var col = ps.colorOverLifetime; col.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                     new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) });
        col.color = grad;
        var sz = ps.sizeOverLifetime; sz.enabled = true;
        sz.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 1, 1, .2f));
    }

    IEnumerator LitTo(float target, float sec = .6f)
    {
        float start = lit;
        for (float t = 0; t < sec; t += Time.deltaTime)
        {
            SetLit(Mathf.Lerp(start, target, Mathf.SmoothStep(0, 1, t / sec)));
            yield return null;
        }
        SetLit(Mathf.Max(lit, target));
    }

    Transform MakeOrb()
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "별빛";
        Destroy(go.GetComponent<Collider>());
        go.GetComponent<MeshRenderer>().sharedMaterial = OrbMaterial(starlightColor);
        var l = go.AddComponent<Light>();
        l.type = LightType.Point; l.color = starlightColor; l.range = size * 1.2f; l.intensity = 2f; l.shadows = LightShadows.None;

        // 꼬리: 흰빛 → 별빛색 → 투명
        var tr = go.AddComponent<TrailRenderer>();
        tr.emitting = false;
        tr.time = .5f; tr.minVertexDistance = .02f;
        tr.widthCurve = new AnimationCurve(new Keyframe(0, 1), new Keyframe(1, 0));
        tr.widthMultiplier = size * .05f;
        tr.sharedMaterial = DustMaterial();
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(starlightColor, .4f), new GradientColorKey(starlightColor, 1) },
                  new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(.6f, .4f), new GradientAlphaKey(0, 1) });
        tr.colorGradient = g;

        // 지나가는 자리에 떨어지는 반짝이
        var sgo = new GameObject("반짝이 꼬리");
        sgo.transform.SetParent(go.transform, false);
        var ps = sgo.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.playOnAwake = false; main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(.4f, .9f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0, size * .08f);
        main.startSize = new ParticleSystem.MinMaxCurve(size * .015f, size * .035f);
        main.startColor = starlightColor * 2f;
        var em = ps.emission; em.rateOverTime = 0; em.rateOverDistance = 14f / Mathf.Max(.2f, size);
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = size * .03f;
        FadeOut(ps);
        sgo.GetComponent<ParticleSystemRenderer>().sharedMaterial = DustMaterial();
        return go.transform;
    }

    IEnumerator Flash()
    {
        var lgo = new GameObject("빛이 돌아옴");
        lgo.transform.position = center;
        var l = lgo.AddComponent<Light>();
        l.type = LightType.Point; l.color = flashColor; l.range = size * 4f; l.shadows = LightShadows.None;
        Burst();
        for (float t = 0; t < 1.8f; t += Time.deltaTime)
        {
            float k = t < .25f ? t / .25f : 1 - (t - .25f) / 1.55f;
            l.intensity = flashIntensity * Mathf.Clamp01(k);
            glow = flashColor * (2f * Mathf.Clamp01(k));
            yield return null;
        }
        glow = Color.clear;
        SetLit(1);
        Destroy(lgo);
    }

    void Burst()
    {
        var go = new GameObject("빛 가루");
        go.transform.position = center;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = false; main.duration = 1; main.playOnAwake = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.4f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(size * .5f, size * 1.3f);
        main.startSize = new ParticleSystem.MinMaxCurve(size * .02f, size * .06f);
        main.startColor = new ParticleSystem.MinMaxGradient(flashColor * 2f, PlanetColor() * 2f);
        var em = ps.emission; em.rateOverTime = 0;
        em.SetBursts(new[] { new ParticleSystem.Burst(0, 110) });
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = size * .45f;
        FadeOut(ps);
        var limit = ps.limitVelocityOverLifetime; limit.enabled = true; limit.dampen = .08f; limit.limit = 0;
        go.GetComponent<ParticleSystemRenderer>().sharedMaterial = DustMaterial();
        ps.Play();
        Destroy(go, 4f);
    }

    // ───────────────────────────── 빛 그림 (카메라를 보는 판)
    Transform Billboard(string name, Texture2D tex, Color c)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        go.name = name;
        Destroy(go.GetComponent<Collider>());
        go.transform.position = center;
        var mr = go.GetComponent<MeshRenderer>();
        mr.material = AdditiveMat(tex);
        mr.material.SetColor("_BaseColor", c);
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        Face(go.transform);
        return go.transform;
    }

    void Face(Transform q, float pushBack = 0)
    {
        var cam = Camera.main;
        if (!cam) return;
        Vector3 dir = (center - cam.transform.position).normalized;
        q.position = center + dir * size * pushBack;
        q.rotation = Quaternion.LookRotation(dir, cam.transform.up);
    }

    Color PlanetColor()
    {
        if (planetColor.a > 0) return new Color(planetColor.r, planetColor.g, planetColor.b, 1);
        foreach (var r in GetComponentsInChildren<MeshRenderer>(true))   // 꺼 둔 임시 공 색도 참고
            foreach (var m in r.sharedMaterials)
                if (m && m.HasProperty("_BaseColor")) return m.GetColor("_BaseColor");
        return starlightColor;
    }

    static Material AdditiveMat(Texture2D tex)
    {
        var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        var m = sh ? new Material(sh) : new Material(Shader.Find("Sprites/Default"));
        m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 2);
        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
        m.SetFloat("_ZWrite", 0);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = 3000;
        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
        m.mainTexture = tex;
        return m;
    }

    static Texture2D glowTex, ringTex;
    static Texture2D GlowTex()
    {
        if (glowTex) return glowTex;
        glowTex = MakeTex(r => Mathf.Pow(Mathf.Clamp01(1 - r), 2.2f));
        return glowTex;
    }
    static Texture2D RingTex()
    {
        if (ringTex) return ringTex;
        ringTex = MakeTex(r => Mathf.Exp(-Mathf.Pow((r - .82f) / .06f, 2)) + .25f * Mathf.Exp(-Mathf.Pow((r - .82f) / .18f, 2)));
        return ringTex;
    }
    static Texture2D MakeTex(System.Func<float, float> f)
    {
        const int N = 128;
        var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var px = new Color[N * N];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float dx = (x + .5f) / N * 2 - 1, dy = (y + .5f) / N * 2 - 1;
                float a = Mathf.Clamp01(f(Mathf.Sqrt(dx * dx + dy * dy)));
                px[y * N + x] = new Color(1, 1, 1, a);
            }
        t.SetPixels(px); t.Apply();
        return t;
    }

    // ───────────────────────────── 색 · 밝기 (재질 파일은 건드리지 않음)
    // 행성우주 연출에서 잠깐 숨길 때 (PlanetFinale)
    public bool Hidden { get; set; }
    Color glow = Color.clear;           // 잠깐 더해지는 빛 (흡수·번쩍)
    static readonly int LitAmountID = Shader.PropertyToID("_LitAmount");
    static readonly int LitBrightID = Shader.PropertyToID("_LitBright");
    static readonly int GlowColorID = Shader.PropertyToID("_GlowColor");

    void SetLit(float k) { lit = k; }

    // 처음부터 꺼 둔 렌더러(예: 모델을 자식으로 넣고 꺼 둔 임시 공)는 계속 꺼진 채로 둠
    readonly HashSet<Renderer> ignored = new HashSet<Renderer>();
    bool ignoredReady;

    void RefreshRenderers()
    {
        if (!ignoredReady)
        {
            foreach (var r in GetComponentsInChildren<MeshRenderer>(true)) if (!r.enabled) ignored.Add(r);
            ignoredReady = true;
        }
        rends.Clear();
        foreach (var r in GetComponentsInChildren<MeshRenderer>(true)) if (!ignored.Contains(r)) rends.Add(r);
    }

    // 매 프레임 끝에 색을 입힘
    // (팀원 행성 스크립트가 풀·털 메시를 나중에 만들거나 다시 만들어도 항상 따라가게)
    void LateUpdate()
    {
        if (mpb == null) return;
        RefreshRenderers();
        // 글자별 · 행성 보임 (크기로)
        if (wordStar)
        {
            wordStar.localScale = starBase * Mathf.Max(0f, starVis);
            for (int i = 0; i < planetKids.Count; i++)
                if (planetKids[i]) planetKids[i].localScale = planetKidScales[i] * Mathf.Max(0f, planetVis);
        }
        Color pc = PlanetColor();
        foreach (var r in rends)
        {
            if (r == null) continue;
            bool isStar = wordStar && r.transform.IsChildOf(wordStar);
            float lv = isStar ? starLit : lit;                          // 글자별과 행성은 따로 켜짐
            float bright = Mathf.Lerp(dimness, 1f, lv);
            Color keep = pc * (litGlow * lv);                           // 켜진 뒤 계속 빛나는 빛
            bool show = !Hidden && (!wordStar || (isStar ? starVis > 0.01f : (r.transform != transform || planetVis > 0.01f)));
            r.enabled = show;
            var mats = r.sharedMaterials;

            // ① 흑백 기능이 있는 셰이더 (팀원 행성: _LitAmount) → 렌더러 전체에 한 번
            bool custom = false;
            foreach (var m in mats) if (m && m.HasProperty(LitAmountID)) { custom = true; break; }
            if (custom)
            {
                r.GetPropertyBlock(mpb);                              // 팀원 스크립트가 넣은 값은 그대로 두고
                mpb.SetFloat(LitAmountID, lv);
                mpb.SetFloat(LitBrightID, bright);
                mpb.SetColor(GlowColorID, glow * flashGlow + keep * .5f);
                r.SetPropertyBlock(mpb);
                continue;
            }

            // ② 일반 URP Lit 재질 (임시 공 등)
            if (lv >= .999f && glow.maxColorComponent <= 0f && litGlow <= 0f) { r.SetPropertyBlock(null); continue; }
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null) continue;
                r.GetPropertyBlock(mpb, i);
                if (mats[i].HasProperty("_BaseColor"))
                {
                    Color c = mats[i].GetColor("_BaseColor");
                    float g = c.r * .3f + c.g * .59f + c.b * .11f;   // 흑백
                    Color m = Color.Lerp(new Color(g, g, g), c, lv) * bright;
                    mpb.SetColor("_BaseColor", new Color(m.r, m.g, m.b, c.a));
                }
                if (mats[i].HasProperty("_EmissionColor"))
                    mpb.SetColor("_EmissionColor", mats[i].GetColor("_EmissionColor") * lv + glow * flashGlow * 2f + keep);
                r.SetPropertyBlock(mpb, i);
            }
        }
    }

    // ───────────────────────────── 재질 (실행 중에만 만듦)
    public static Material OrbMaterial(Color c)
    {
        if (orbMat) return orbMat;
        var tmp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        orbMat = new Material(tmp.GetComponent<Renderer>().sharedMaterial);
        Destroy(tmp);
        if (orbMat.HasProperty("_BaseColor")) orbMat.SetColor("_BaseColor", c);
        orbMat.EnableKeyword("_EMISSION");
        if (orbMat.HasProperty("_EmissionColor")) orbMat.SetColor("_EmissionColor", c * 4f);   // 빛 번짐에 걸리도록 밝게
        return orbMat;
    }

    public static Material TrailMaterial()
    {
        if (trailMat) return trailMat;
        var sh = Shader.Find("Sprites/Default");
        trailMat = new Material(sh);
        return trailMat;
    }

    static Material DustMaterial()
    {
        if (dustMat) return dustMat;
        dustMat = AdditiveMat(GlowTex());
        return dustMat;
    }
}
