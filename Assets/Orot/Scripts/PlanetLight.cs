using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

// 행성 밝히기 (행성우주 씬)
// 행성 모델에 붙이면 플레이할 때 상태에 따라:
//   · 아직 못 되찾은 행성  → 빛을 잃은 흑백 행성
//   · 방금 체험한 행성      → 모아 온 별빛들이 하나씩 날아와 닿을 때마다 색과 빛이 돌아오고, 다 닿으면 번쩍
//   · 전에 되찾은 행성      → 처음부터 빛나는 행성
// 어떤 단어를 체험했는지는 단어 공간에서 PlanetJourney.FinishWord("단어", 별빛개수) 로 알려줌
public class PlanetLight : MonoBehaviour
{
    [Header("이 행성의 단어")]
    [Tooltip("이 행성에 속한 단어들 (단어 공간 씬의 단어와 같게)")]
    public string[] words = { "길차다", "우북하다" };
    [Tooltip("행성우주 씬만 바로 플레이할 때, 이 행성을 '방금 되찾은 행성'으로 미리보기")]
    public bool previewAsLatest = false;
    [Tooltip("미리보기 때 날아올 별빛 개수")] public int previewLights = 7;

    [Header("빛을 잃은 모습")]
    [Tooltip("빛을 잃었을 때 밝기 (0 = 깜깜, 1 = 원래 밝기)")] [Range(0, 1)] public float dimness = .35f;

    [Header("별빛이 날아와 밝히기")]
    [Tooltip("씬이 시작되고 몇 초 뒤에 별빛이 날아오기 시작할지")] public float startDelay = 1.5f;
    [Tooltip("별빛 하나가 날아가는 시간 (초)")] public float flySeconds = 1.6f;
    [Tooltip("별빛들이 출발하는 간격 (초)")] public float interval = .45f;
    public Color starlightColor = new Color(1f, .92f, .66f);

    [Header("다 밝혀졌을 때")]
    public Color flashColor = new Color(1f, .93f, .7f);
    public float flashIntensity = 6f;
    [Tooltip("행성이 도는 속도 (도/초)")] public float spin = 8f;
    public UnityEvent onLit;

    readonly List<MeshRenderer> rends = new List<MeshRenderer>();
    MaterialPropertyBlock mpb;
    float size = 1f, lit;          // lit: 0 = 흑백, 1 = 원래 색
    Vector3 center;
    static Material orbMat, trailMat, dustMat;

    void Start()
    {
        mpb = new MaterialPropertyBlock();
        rends.AddRange(GetComponentsInChildren<MeshRenderer>());
        if (rends.Count > 0)
        {
            Bounds b = rends[0].bounds;
            foreach (var r in rends) b.Encapsulate(r.bounds);
            size = Mathf.Max(b.size.x, b.size.y, b.size.z); center = b.center;
        }
        else center = transform.position;

        bool latest = PlanetJourney.IsLatest(words) || (previewAsLatest && string.IsNullOrEmpty(PlanetJourney.Latest));
        bool restoredBefore = PlanetJourney.IsRestored(words) && !latest;

        if (restoredBefore) { SetLit(1); return; }       // 이미 되찾은 행성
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
        int arrived = 0;
        for (int i = 0; i < n; i++)
        {
            Vector3 from = cam
                ? cam.position + cam.forward * 2.5f + cam.right * Random.Range(-2.5f, 2.5f) + cam.up * Random.Range(-1.6f, -.4f)
                : center + Random.onUnitSphere * size * 3f;
            StartCoroutine(Fly(from, () =>
            {
                arrived++;
                StartCoroutine(LitTo((float)arrived / n));
            }));
            yield return new WaitForSeconds(interval);
        }
        while (arrived < n) yield return null;
        yield return new WaitForSeconds(.3f);
        yield return Flash();
        onLit?.Invoke();
    }

    IEnumerator Fly(Vector3 from, System.Action onArrive)
    {
        var orb = MakeOrb();
        orb.position = from;
        Vector3 to = center + Random.onUnitSphere * size * .35f;
        Vector3 mid = Vector3.Lerp(from, to, .5f) + Vector3.up * size * Random.Range(.4f, 1f) + Random.insideUnitSphere * size * .5f;
        for (float t = 0; t < flySeconds; t += Time.deltaTime)
        {
            float u = t / flySeconds;
            float e = u * u * (3 - 2 * u);
            Vector3 a = Vector3.Lerp(from, mid, e), b = Vector3.Lerp(mid, to, e);
            orb.position = Vector3.Lerp(a, b, e);                       // 휘어지는 길
            orb.localScale = Vector3.one * size * .06f * (1 - .5f * e);
            yield return null;
        }
        Destroy(orb.gameObject, .4f);
        orb.localScale = Vector3.zero;
        onArrive();
    }

    IEnumerator LitTo(float target)
    {
        float start = lit;
        for (float t = 0; t < .6f; t += Time.deltaTime)
        {
            SetLit(Mathf.Lerp(start, target, Mathf.SmoothStep(0, 1, t / .6f)));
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
        var tr = go.AddComponent<TrailRenderer>();
        tr.time = .45f; tr.startWidth = size * .04f; tr.endWidth = 0;
        tr.sharedMaterial = TrailMaterial();
        tr.startColor = starlightColor; tr.endColor = new Color(starlightColor.r, starlightColor.g, starlightColor.b, 0);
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
            foreach (var r in rends) SetGlow(r, flashColor * (2.5f * Mathf.Clamp01(k)));
            yield return null;
        }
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
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.2f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(size * .6f, size * 1.4f);
        main.startSize = new ParticleSystem.MinMaxCurve(size * .02f, size * .05f);
        main.startColor = flashColor;
        var em = ps.emission; em.rateOverTime = 0;
        em.SetBursts(new[] { new ParticleSystem.Burst(0, 120) });
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = size * .45f;
        var col = ps.colorOverLifetime; col.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                     new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) });
        col.color = grad;
        var limit = ps.limitVelocityOverLifetime; limit.enabled = true; limit.dampen = .08f; limit.limit = 0;
        go.GetComponent<ParticleSystemRenderer>().sharedMaterial = DustMaterial();
        ps.Play();
        Destroy(go, 4f);
    }

    // ───────────────────────────── 색 · 밝기 (재질 파일은 건드리지 않음)
    void SetLit(float k)
    {
        lit = k;
        if (k >= .999f) { foreach (var r in rends) r.SetPropertyBlock(null); return; }
        float bright = Mathf.Lerp(dimness, 1f, k);
        foreach (var r in rends)
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null) continue;
                r.GetPropertyBlock(mpb, i);
                if (mats[i].HasProperty("_BaseColor"))
                {
                    Color c = mats[i].GetColor("_BaseColor");
                    float g = c.r * .3f + c.g * .59f + c.b * .11f;   // 흑백
                    Color m = Color.Lerp(new Color(g, g, g), c, k) * bright;
                    mpb.SetColor("_BaseColor", new Color(m.r, m.g, m.b, c.a));
                }
                if (mats[i].HasProperty("_EmissionColor"))
                    mpb.SetColor("_EmissionColor", mats[i].GetColor("_EmissionColor") * k);
                r.SetPropertyBlock(mpb, i);
            }
        }
    }

    void SetGlow(MeshRenderer r, Color extra)
    {
        var mats = r.sharedMaterials;
        for (int i = 0; i < mats.Length; i++)
        {
            if (mats[i] == null || !mats[i].HasProperty("_EmissionColor")) continue;
            r.GetPropertyBlock(mpb, i);
            mpb.SetColor("_EmissionColor", mats[i].GetColor("_EmissionColor") + extra);
            r.SetPropertyBlock(mpb, i);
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
        var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        dustMat = sh ? new Material(sh) : new Material(Shader.Find("Sprites/Default"));
        return dustMat;
    }
}
