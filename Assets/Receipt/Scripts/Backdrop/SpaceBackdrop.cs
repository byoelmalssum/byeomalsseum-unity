using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// [별말씀] 우주 배경 — 아주 먼 별가루 + 반짝이는 큰 별 + 은하수 띠(성운) + 가끔 별똥별
//  · '별우주' 씬이 열리면 알아서 붙음 → 씬 파일을 고칠 필요 없음 (다른 조원 씬과 안 부딪힘)
//  · 카메라에 붙어 따라다니므로 언제나 화면 뒤 멀리 있는 것처럼 보임
//  · 값을 바꾸고 싶으면: 씬에 빈 오브젝트를 만들고 이 컴포넌트를 직접 붙이면 그 설정을 씀 (자동으로 또 붙지 않음)
//  · 재질: Resources/SpaceBackdrop/별빛 (URP Particles/Unlit, 더하기 섞기) — Bloom이 켜져 있으면 밝은 별이 은은하게 번짐
public class SpaceBackdrop : MonoBehaviour
{
    [Tooltip("이 이름의 씬이 열리면 자동으로 붙음")]
    public static readonly string[] AutoScenes = { "별우주" };

    [Header("별가루 (아주 먼 작은 별)")]
    [Range(0, 12000)] public int dustCount = 6000;
    [Tooltip("크기 범위 (작을수록 멀어 보임)")] public Vector2 dustSize = new Vector2(0.7f, 1.9f);

    [Header("반짝이는 별")]
    [Range(0, 1000)] public int brightCount = 220;
    public Vector2 brightSize = new Vector2(1.6f, 3.6f);
    [Tooltip("밝기 (Bloom이 있으면 1보다 클 때 번짐)")] public float brightGlow = 2.4f;
    [Tooltip("반짝이는 빠르기")] public float twinkleSpeed = 1.6f;

    [Header("은하수 띠 (성운)")]
    public bool milkyWay = false;
    [Range(0, 3000)] public int bandStars = 1600;
    [Range(0, 200)] public int nebulaPuffs = 70;
    [Tooltip("띠의 기울기 (도)")] public float bandTilt = 28f;
    [Range(0f, 0.3f)] public float nebulaAlpha = 0.07f;

    [Header("움직임")]
    [Tooltip("하늘이 천천히 도는 빠르기 (도/초)")] public float rotateSpeed = 0.25f;
    public bool shootingStars = true;
    [Tooltip("별똥별 간격 (초)")] public Vector2 shootEvery = new Vector2(6f, 13f);

    const float Near = 320f, Far = 460f; // 카메라에서 거리 (far clip 1000 안쪽)

    static readonly Color[] StarTints =
    {
        new Color(1f, 1f, 1f), new Color(0.82f, 0.9f, 1f), new Color(1f, 0.95f, 0.82f),
        new Color(0.9f, 0.85f, 1f), new Color(1f, 0.86f, 0.92f),
    };
    static readonly Color[] NebulaTints =
    {
        new Color(0.55f, 0.45f, 1f), new Color(0.35f, 0.6f, 1f), new Color(1f, 0.55f, 0.8f), new Color(0.6f, 0.9f, 1f),
    };

    Transform root;
    Camera cam;
    Material mat, glowMat;
    ParticleSystem bright, shooter;
    ParticleSystem.Particle[] brightBuf;
    Color32[] brightBase;
    float[] brightPhase;
    float nextShoot;

    // ───────────────────────────── 자동으로 붙기
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Hook()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (System.Array.IndexOf(AutoScenes, scene.name) < 0) return;
        foreach (var r in scene.GetRootGameObjects())
            if (r.GetComponentInChildren<SpaceBackdrop>(true)) return; // 직접 붙여 둔 게 있으면 그걸 씀
        var go = new GameObject("[실행 중] 우주 배경");
        SceneManager.MoveGameObjectToScene(go, scene);
        go.AddComponent<SpaceBackdrop>();
    }

    // ───────────────────────────── 만들기
    void Start()
    {
        cam = Camera.main;
        if (!cam) { Debug.LogWarning("[우주 배경] Main Camera를 못 찾았어요"); enabled = false; return; }

        mat = Resources.Load<Material>("SpaceBackdrop/별빛");
        if (!mat)
        {
            var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (sh) mat = new Material(sh);
            Debug.LogWarning("[우주 배경] Resources/SpaceBackdrop/별빛 재질이 없어서 임시 재질을 써요");
        }

        // 밝은 별·별똥별은 HDR 색 재질로 (파티클 색은 1까지밖에 안 돼서 Bloom이 잘 안 먹음)
        if (mat)
        {
            glowMat = new Material(mat) { name = "별빛 (밝게)" };
            var hdr = Color.white * Mathf.Max(1f, brightGlow);
            if (glowMat.HasProperty("_BaseColor")) glowMat.SetColor("_BaseColor", hdr);
            if (glowMat.HasProperty("_Color")) glowMat.SetColor("_Color", hdr);
        }

        // 카메라 위치만 따라감 (방향은 세상 기준 → 고개를 돌리면 하늘이 자연스럽게 지나감)
        root = new GameObject("우주 배경").transform;
        root.SetParent(transform, false);
        root.position = cam.transform.position;

        var rnd = new System.Random(20261208);
        Quaternion band = Quaternion.Euler(bandTilt, 35f, 0f);

        // 1) 별가루
        var dust = MakeSystem("별가루", dustCount + (milkyWay ? bandStars : 0), mat);
        for (int i = 0; i < dustCount; i++)
            Emit(dust, RandomDir(rnd) * Lerp(rnd, Near, Far), Lerp(rnd, dustSize.x, dustSize.y),
                 Tint(rnd, StarTints, Lerp(rnd, 0.3f, 0.88f)));
        if (milkyWay)
            for (int i = 0; i < bandStars; i++)
                Emit(dust, band * BandDir(rnd, 0.16f) * Lerp(rnd, Near, Far), Lerp(rnd, dustSize.x * 0.7f, dustSize.y * 0.9f),
                     Tint(rnd, StarTints, Lerp(rnd, 0.3f, 0.85f)));

        // 2) 은하수 성운 (크고 흐린 빛 덩어리)
        if (milkyWay && nebulaPuffs > 0)
        {
            var neb = MakeSystem("은하수 성운", nebulaPuffs, mat);
            for (int i = 0; i < nebulaPuffs; i++)
            {
                var c = NebulaTints[rnd.Next(NebulaTints.Length)];
                c.a = nebulaAlpha * Lerp(rnd, 0.5f, 1.2f);
                Emit(neb, band * BandDir(rnd, 0.09f) * (Far + 20f), Lerp(rnd, 70f, 160f), c);
            }
        }

        // 3) 반짝이는 별 (밝기만 바꿔 가며 반짝)
        bright = MakeSystem("반짝이는 별", brightCount, glowMat ? glowMat : mat);
        brightBase = new Color32[brightCount];
        brightPhase = new float[brightCount];
        for (int i = 0; i < brightCount; i++)
        {
            Vector3 d = (milkyWay && rnd.NextDouble() < 0.3) ? band * BandDir(rnd, 0.14f) : RandomDir(rnd);
            Emit(bright, d * Lerp(rnd, Near, Far - 40f), Lerp(rnd, brightSize.x, brightSize.y), Tint(rnd, StarTints, 1f));
            brightPhase[i] = Lerp(rnd, 0f, 100f);
        }
        brightBuf = new ParticleSystem.Particle[brightCount];
        int n = bright.GetParticles(brightBuf);
        for (int i = 0; i < n; i++) brightBase[i] = brightBuf[i].startColor;

        // 4) 별똥별
        if (shootingStars) MakeShooter();
        nextShoot = Time.time + Lerp(rnd, 2f, 5f);
    }

    ParticleSystem MakeSystem(string name, int max, Material m)
    {
        var go = new GameObject(name);
        go.transform.SetParent(root, false);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = false; main.playOnAwake = false;
        main.startLifetime = 1e6f; main.startSpeed = 0f;
        main.maxParticles = Mathf.Max(1, max);
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        var em = ps.emission; em.enabled = false;
        var shape = ps.shape; shape.enabled = false;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = m;
        r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
        r.sortingFudge = 50f; // 다른 반투명 효과보다 뒤에 그려지게
        r.maxParticleSize = 0.5f;
        ps.Play();
        return ps;
    }

    static void Emit(ParticleSystem ps, Vector3 pos, float size, Color color)
    {
        var e = new ParticleSystem.EmitParams
        {
            position = pos, startSize = size, startColor = color,
            startLifetime = 1e6f, velocity = Vector3.zero, applyShapeToPosition = false,
        };
        ps.Emit(e, 1);
    }

    void MakeShooter()
    {
        var go = new GameObject("별똥별");
        go.transform.SetParent(root, false);
        shooter = go.AddComponent<ParticleSystem>();
        shooter.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = shooter.main;
        main.loop = false; main.playOnAwake = false;
        main.startLifetime = 0.9f; main.maxParticles = 8;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        var em = shooter.emission; em.enabled = false;
        var shape = shooter.shape; shape.enabled = false;
        var col = shooter.colorOverLifetime; col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.8f, 0.9f, 1f), 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
        col.color = new ParticleSystem.MinMaxGradient(g);
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = glowMat ? glowMat : mat;
        r.renderMode = ParticleSystemRenderMode.Stretch;
        r.velocityScale = 0.12f; r.lengthScale = 2f;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.maxParticleSize = 0.5f;
        shooter.Play();
    }

    void ShootOne()
    {
        // 화면 위쪽 어딘가에서 비스듬히 아래로
        Vector3 fwd = Quaternion.Inverse(root.rotation) * cam.transform.forward;
        Vector3 right = Quaternion.Inverse(root.rotation) * cam.transform.right;
        Vector3 up = Quaternion.Inverse(root.rotation) * cam.transform.up;
        float side = Random.value < 0.5f ? -1f : 1f;
        Vector3 start = (fwd * 0.9f + up * Random.Range(0.25f, 0.5f) + right * Random.Range(-0.6f, 0.6f)).normalized * (Near - 20f);
        Vector3 vel = (-up * Random.Range(0.4f, 0.7f) + right * side).normalized * Random.Range(260f, 380f);
        var e = new ParticleSystem.EmitParams
        {
            position = start, velocity = vel, startSize = Random.Range(1.2f, 2f),
            startColor = Color.white, startLifetime = Random.Range(0.6f, 1f),
        };
        shooter.Emit(e, 1);
    }

    // ───────────────────────────── 매 프레임
    void LateUpdate()
    {
        if (!root || !cam) return;
        root.position = cam.transform.position;
        root.Rotate(Vector3.up, rotateSpeed * Time.deltaTime, Space.Self);

        if (bright && brightBuf != null)
        {
            int n = bright.GetParticles(brightBuf);
            float t = Time.time * twinkleSpeed;
            for (int i = 0; i < n; i++)
            {
                float k = 0.45f + 0.55f * (0.5f + 0.5f * Mathf.Sin(t * (0.7f + (brightPhase[i] % 1f)) + brightPhase[i]));
                var c = brightBase[i];
                brightBuf[i].startColor = new Color32(c.r, c.g, c.b, (byte)(c.a * k));
            }
            bright.SetParticles(brightBuf, n);
        }

        if (shooter && Time.time > nextShoot)
        {
            ShootOne();
            nextShoot = Time.time + Random.Range(shootEvery.x, shootEvery.y);
        }
    }

    void OnDestroy()
    {
        if (root) Destroy(root.gameObject);
        if (glowMat) Destroy(glowMat);
    }

    // ───────────────────────────── 도우미
    static float Lerp(System.Random r, float a, float b) { return a + (b - a) * (float)r.NextDouble(); }

    static Vector3 RandomDir(System.Random r)
    {
        float z = Lerp(r, -1f, 1f), a = Lerp(r, 0f, Mathf.PI * 2f), s = Mathf.Sqrt(1f - z * z);
        return new Vector3(s * Mathf.Cos(a), z, s * Mathf.Sin(a));
    }

    // 적도(XZ 평면) 근처에 몰린 방향 = 띠
    static Vector3 BandDir(System.Random r, float width)
    {
        float a = Lerp(r, 0f, Mathf.PI * 2f);
        float g = ((float)r.NextDouble() + (float)r.NextDouble() + (float)r.NextDouble() - 1.5f) / 1.5f; // 가운데로 몰림
        float y = g * width * (0.6f + 0.4f * Mathf.Sin(a * 3f + 1f));
        return new Vector3(Mathf.Cos(a), y, Mathf.Sin(a)).normalized;
    }

    static Color Tint(System.Random r, Color[] tints, float alpha)
    {
        var c = tints[r.Next(tints.Length)];
        c.a = alpha;
        return c;
    }
}
