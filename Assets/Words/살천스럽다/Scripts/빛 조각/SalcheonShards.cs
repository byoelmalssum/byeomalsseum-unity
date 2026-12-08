using System.Collections;
using System.Collections.Generic;
using Byeolmalsseum;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// [살천스럽다] 빛 조각 모으기
//  ① 체험이 시작되면 공간 곳곳에 빛 조각이 흩어져 있음 (글자와는 별개, 게임 코인처럼 빙글빙글 빛남)
//  ② 빛 조각에 닿으면 → 나에게 쏙 흡수 (띠링 소리, 모을수록 음이 올라감)
//  ③ 마지막 한 조각은 매서운 눈보라 속에 나타남 → 바람에 밀리면서도 뚫고 나아가야 닿음 (살천스럽다 = 쌀쌀하고 매섭다)
//  ④ 다 모으면 → 별이 떠올라 빛남 → 잠시 뒤 첫인상(영수증)으로 넘어감
//
//  ※ 씬에 따로 붙일 필요 없음: '살천스럽다' 단어 공간 씬이 열리면 자동으로 붙음
//  ※ 숫자를 조절하고 싶으면: 메뉴 Tools > 별말씀 > 살천스럽다 > 빛 조각 설정 오브젝트 만들기 → 그 오브젝트에서 조절 (있으면 그걸 씀)
//  ※ 이 기능을 끄고 싶으면: 위 설정 오브젝트를 만들고 컴포넌트 체크 해제
[DefaultExecutionOrder(1000)]
public class SalcheonShards : MonoBehaviour
{
    [Header("단어")]
    public string word = "살천스럽다";
    public string meaning = "쌀쌀하고 매섭다";

    [Header("빛 조각")]
    [Tooltip("빛 조각 글자들. 맨 마지막 글자가 눈보라 속 조각")] public string shardLetters = "ㅅㅏㄹㅊㄴ";
    [ColorUsage(false, true)] public Color shardColor = new Color(0.55f, 0.85f, 1f, 1f);
    [Tooltip("빛 조각 밝기")] public float shardGlow = 4f;
    [Tooltip("이 거리(m) 안으로 가면 조각을 얻음")] public float collectRadius = 3.5f;
    [Tooltip("바닥에서 조각 높이 (m)")] public float shardHeight = 2.2f;
    [Tooltip("조각끼리 최소 이만큼(m) 떨어짐")] public float minGap = 14f;
    [Tooltip("글자(자모)나 시작 지점에서 이 거리(m) 안에만 둠 (구석에 숨지 않게)")] public float nearLetters = 28f;
    [Tooltip("숨는 자리를 정하는 번호. 바꾸면 다른 자리")] public int seed = 11;
    [Tooltip("켜면 체험할 때마다 숨는 자리가 바뀜")] public bool randomEachPlay = false;
    [Tooltip("조각 위로 빛 기둥 (멀리서도 찾기 쉬움)")] public bool beams = true;
    [Tooltip("화면에 가장 가까운 조각 방향 표시")] public bool showMarker = true;

    [Header("마지막 조각: 눈보라 뚫고 나아가기")]
    [Tooltip("이 거리(m) 안에서 바람이 밀어냄")] public float stormRadius = 16f;
    [Tooltip("평소 미는 세기 (m/초). 걷는 속도는 3")] public float pushBase = 1.6f;
    [Tooltip("돌풍이 몰아칠 때 더해지는 세기 (m/초)")] public float gustExtra = 3.4f;
    [Tooltip("돌풍 간격 (초)")] public Vector2 gustEvery = new Vector2(3.5f, 6f);
    [Tooltip("돌풍 길이 (초)")] public float gustSeconds = 1.4f;
    [Tooltip("비워 두면 자동으로 '시작 지점에서 먼 트인 곳'. 직접 정하려면 빈 오브젝트를 넣기")] public Transform lastSpot;

    [Header("충돌")]
    [Tooltip("켜면 산·나무·글자 등을 뚫고 지나가지 못함")] public bool cameraCollision = true;
    [Tooltip("체험자 몸 크기 (m)")] public float bodyRadius = 0.45f;

    [Header("끝")]
    [Tooltip("다 모은 뒤 첫인상 화면으로 넘어가기까지 (초)")] public float finaleSeconds = 7f;
    [Tooltip("다 모으기 전엔 ESC 메뉴의 '체험 종료'를 숨김")] public bool lockEndUntilComplete = true;

    [Header("소리 (비워 두면 코드로 만든 소리)")]
    public AudioClip collectClip;
    public AudioClip lightClip;
    public AudioClip shatterClip;
    public AudioClip windClip;
    public AudioClip finaleClip;
    [Range(0f, 1f)] public float volume = 0.7f;

    // 다른 씬(별우주 등)에서 쓸 수 있게: 이번 실행 중 빛을 되찾은 단어들
    public static readonly HashSet<string> LitWords = new HashSet<string>();
    public static event System.Action<string> Completed;

    // ───────────────────────────── 자동 설치
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Hook()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    // 'Play 할 때 씬 다시 불러오기'가 꺼져 있으면 위 신호가 안 옴 → 이미 열려 있는 씬도 직접 확인
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void ScanOpenScenes()
    {
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            var sc = SceneManager.GetSceneAt(i);
            if (sc.isLoaded) OnSceneLoaded(sc, LoadSceneMode.Additive);
        }
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        WordSpace found = null;
        foreach (var root in scene.GetRootGameObjects())
        {
            if (root.GetComponentInChildren<SalcheonShards>(true)) return; // 직접 둔 게 있으면 그걸 씀 (꺼져 있으면 기능 끔)
            var w = root.GetComponentInChildren<WordSpace>(true);
            if (w && w.word == "살천스럽다") found = w;
        }
        if (!found) return;
        var go = new GameObject("[실행 중] 빛 조각 모으기");
        SceneManager.MoveGameObjectToScene(go, scene);
        go.AddComponent<SalcheonShards>().ws = found;
        Debug.Log("[살천스럽다] 빛 조각 모으기 자동으로 붙음");
    }

    // ───────────────────────────── 상태
    class Shard
    {
        public Transform t, core, halo, beam;
        public string letter;
        public Light light;
        public Vector3 spot;
        public bool collected, last, ready;
        public float bobPhase;
    }

    [HideInInspector] public WordSpace ws;
    ExperienceCamera ec;
    readonly List<Shard> shards = new List<Shard>();
    Shard lastShard;
    int collected;
    bool running, stormOn, finale;
    MaterialPropertyBlock block;
    Material coreMat, glowMat, trailMat, partMat;
    Texture2D radialTex, beamTex;
    Mesh crystalMesh, quadMesh;
    AudioSource sfx, wind;
    Volume gustVolume;
    ParticleSystem storm;
    float fogExtra, gustK, gustNext, gustUntil;
    Vector3 shakeOffset;
    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    // HUD
    Text counter, message, title, subtitle, markerDist;
    RectTransform marker, canvasRt;
    Coroutine messageCo;

    void Start()
    {
        if (!ws) ws = FindAnyObjectByType<WordSpace>();
        if (!ws) { enabled = false; return; }
        ec = ws.experienceCamera;
        block = new MaterialPropertyBlock();
        StartCoroutine(Main());
    }

    Transform Cam { get { return ec ? ec.transform : (Camera.main ? Camera.main.transform : null); } }
    bool Paused { get { return ec && ec.Paused; } }

    IEnumerator Main()
    {
        while ((int)ws.CurrentPhase < (int)WordSpace.Phase.체험) yield return null;
        if (ws.CurrentPhase == WordSpace.Phase.종료) yield break;

        Debug.Log("[살천스럽다] 빛 조각 모으기 시작");
        MakeResources();
        BuildHud();
        if (lockEndUntilComplete) LockEnd(true);

        if (cameraCollision) AddColliders();
        var letters = new List<string>();
        foreach (char ch in shardLetters) if (!char.IsWhiteSpace(ch)) letters.Add(ch.ToString());
        if (letters.Count == 0) letters.Add("ㅅ");
        int shardCount = letters.Count;
        Vector3 stormSpot;
        var spots = PickSpots(shardCount - 1, out stormSpot);
        for (int i = 0; i < shardCount; i++)
        {
            var s = MakeShard(i, letters[i]);
            s.last = i == shardCount - 1;
            s.spot = s.last ? stormSpot : spots[i];
            s.t.position = s.spot;
            shards.Add(s);
            if (s.last) { lastShard = s; s.t.gameObject.SetActive(false); s.ready = true; } // 마지막 조각은 나중에 눈보라 속에
            else StartCoroutine(Appear(s, i * 0.05f));
        }
        running = true;
        UpdateCounter();
        ShowMessage("공간 곳곳에 흩어진 빛 조각을 모아 주세요", 5f);
    }

    // 반짝 하고 나타남
    IEnumerator Appear(Shard s, float delay)
    {
        s.t.localScale = Vector3.zero;
        yield return new WaitForSeconds(delay);
        for (float t = 0; t < 0.6f; t += Time.deltaTime)
        {
            float x = t / 0.6f;
            s.t.localScale = Vector3.one * (1f + 2.2f * Mathf.Pow(x - 1f, 3) + 1.2f * Mathf.Pow(x - 1f, 2));
            yield return null;
        }
        s.t.localScale = Vector3.one;
        s.ready = true;
    }

    // ───────────────────────────── 숨는 자리 고르기
    List<Vector3> PickSpots(int count, out Vector3 stormSpot)
    {
        var rng = randomEachPlay ? new System.Random() : new System.Random(seed);
        Bounds area;
        var lim = ws.ComputeMoveBounds();
        if (lim.HasValue) area = lim.Value;
        else
        {
            area = new Bounds(Cam.position, Vector3.one * 40f);
            foreach (var p in ws.Pieces) if (p && p.visual) { var r = p.visual.GetComponent<Renderer>(); if (r) area.Encapsulate(r.bounds); }
        }

        float y = ws.floorHeight + shardHeight;
        if (lim.HasValue) y = Mathf.Clamp(y, lim.Value.min.y + 0.5f, lim.Value.max.y - 0.5f);

        // 가로막는 것들 (나무·바위·눈사람·자모 …)
        var blocks = new List<Bounds>();
        foreach (var root in ws.gameObject.scene.GetRootGameObjects())
            foreach (var r in root.GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
                var b = r.bounds;
                if (b.size.y < 4f && (b.size.x > 60f || b.size.z > 60f)) continue; // 납작하고 넓은 것 = 땅
                if (r.transform.IsChildOf(transform)) continue;
                if (b.max.y < y - 0.6f || b.min.y > y + 1.6f) continue;   // 조각 높이와 안 겹침
                b.Expand(new Vector3(1.6f, 0, 1.6f));
                blocks.Add(b);
            }

        Vector3 start = Cam.position;
        Vector3 fwd = Cam.forward; fwd.y = 0; fwd = fwd.sqrMagnitude > 1e-4f ? fwd.normalized : Vector3.forward;

        // 사람이 돌아다니는 곳 = 시작 지점과 글자(자모)들 근처
        var interest = new List<Vector3> { start };
        foreach (var p in ws.Pieces) if (p && p.visual) { var r = p.visual.GetComponent<Renderer>(); if (r) interest.Add(r.bounds.center); }

        var cand = new List<Vector3>();
        for (int i = 0; i < 4000 && cand.Count < 800; i++)
        {
            var p = new Vector3(Mathf.Lerp(area.min.x, area.max.x, (float)rng.NextDouble()), y, Mathf.Lerp(area.min.z, area.max.z, (float)rng.NextDouble()));
            if (Flat(p - start).magnitude < 6f) continue;
            bool hit = false;
            foreach (var b in blocks)
                if (p.x > b.min.x && p.x < b.max.x && p.z > b.min.z && p.z < b.max.z) { hit = true; break; }
            if (hit) continue;
            if (cameraCollision && Physics.CheckSphere(p, 2f, ~0, QueryTriggerInteraction.Ignore)) continue; // 무언가와 겹치면 빼기
            float near = float.MaxValue;
            foreach (var q in interest) near = Mathf.Min(near, Flat(p - q).magnitude);
            if (near > nearLetters) continue; // 글자·시작 지점에서 너무 먼 구석은 빼기
            cand.Add(p);
        }
        if (cand.Count < count + 2) // 너무 빽빽하면 가로막는 것 무시하고라도 채움
            for (int i = 0; i < count + 40; i++)
            {
                var q = interest[rng.Next(interest.Count)];
                cand.Add(new Vector3(q.x + (float)(rng.NextDouble() * 2 - 1) * 20f, y, q.z + (float)(rng.NextDouble() * 2 - 1) * 20f));
            }

        // 눈보라 자리: 직접 정했으면 그곳, 아니면 시작 지점에서 먼 쪽 중 주변이 트인 곳
        if (lastSpot) stormSpot = new Vector3(lastSpot.position.x, y, lastSpot.position.z);
        else
        {
            float bestScore = float.MinValue; stormSpot = cand[0];
            foreach (var p in cand)
            {
                int near = 0;
                foreach (var b in blocks) if ((Flat(b.center - p)).magnitude < 8f) near++;
                float score = Flat(p - start).magnitude - near * 6f;
                if (score > bestScore) { bestScore = score; stormSpot = p; }
            }
        }

        var chosen = new List<Vector3>();
        // 첫 조각: 시작하자마자 눈앞에 보이게 (정면 10~14m)
        {
            Vector3 want = start + fwd * 12f; float bd = float.MaxValue; Vector3 pick = want;
            foreach (var p in cand) { float d = Flat(p - want).magnitude; if (d < bd) { bd = d; pick = p; } }
            if (bd > 8f) pick = new Vector3(want.x, y, want.z);
            chosen.Add(pick);
        }
        // 나머지: 섞어서 하나씩, 서로 gap 이상 떨어지게 (모자라면 간격을 줄여 가며)
        for (int i = cand.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); var tmp = cand[i]; cand[i] = cand[j]; cand[j] = tmp; }
        for (float gap = minGap; chosen.Count < count && gap > 2f; gap *= 0.75f)
            foreach (var p in cand)
            {
                if (chosen.Count >= count) break;
                if (Flat(p - stormSpot).magnitude < stormRadius + 4f) continue; // 눈보라 구역 안엔 안 숨김
                bool ok = true;
                foreach (var c in chosen) if (Flat(p - c).magnitude < gap) { ok = false; break; }
                if (ok) chosen.Add(p);
            }
        while (chosen.Count < count) chosen.Add(cand[rng.Next(cand.Count)]);
        float nearest = float.MaxValue, farthest = 0f;
        foreach (var c in chosen) { float d = Flat(c - start).magnitude; nearest = Mathf.Min(nearest, d); farthest = Mathf.Max(farthest, d); }
        Debug.Log("[살천스럽다] 빛 조각 " + count + "개 + 눈보라 조각 1개 배치 (시작 지점에서 " + Mathf.RoundToInt(nearest) + "~" + Mathf.RoundToInt(farthest) + "m)");
        return chosen;
    }

    // ───────────────────────────── 조각 만들기
    Shard MakeShard(int index, string letter)
    {
        var s = new Shard { bobPhase = Random.value * 6.28f, letter = letter };
        var go = new GameObject("빛 조각 " + (index + 1) + " (" + letter + ")");
        go.transform.SetParent(transform, false);
        s.t = go.transform;

        Mesh shape = null;
        foreach (var p in ws.Pieces)
            if (p && p.jamo == letter && p.points != null)
            {
                shape = StrokeMeshBuilder.Build(p.Strokes, p.pivot, ws.strokeThickness * 1.6f, ws.strokeDepth * 0.8f);
                shape.name = "빛 조각 " + letter;
                break;
            }
        s.core = Part(s.t, "조각 " + letter, shape ? shape : crystalMesh, coreMat, Vector3.one * (shape ? 1.3f : 0.8f));
        s.halo = Part(s.t, "빛무리", quadMesh, glowMat, Vector3.one * 3.6f);
        if (beams)
        {
            s.beam = Part(s.t, "빛 기둥", quadMesh, glowMat, new Vector3(0.9f, 40f, 1f));
            s.beam.localPosition = new Vector3(0, 20f, 0);
            SetGlow(s.beam.GetComponent<Renderer>(), shardColor * 0.5f, beamTex);
        }
        SetGlow(s.core.GetComponent<Renderer>(), shardColor * shardGlow, null);
        SetGlow(s.halo.GetComponent<Renderer>(), shardColor * 1.2f, radialTex);

        s.light = go.AddComponent<Light>();
        s.light.type = LightType.Point; s.light.color = shardColor; s.light.range = 9f; s.light.intensity = 3f; s.light.shadows = LightShadows.None;

        return s;
    }

    Transform Part(Transform parent, string name, Mesh mesh, Material mat, Vector3 scale)
    {
        var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(parent, false);
        go.transform.localScale = scale;
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        var r = go.GetComponent<MeshRenderer>();
        r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
        return go.transform;
    }

    void SetGlow(Renderer r, Color c, Texture tex)
    {
        r.GetPropertyBlock(block);
        block.SetColor(BaseColorId, c);
        if (tex) block.SetTexture("_BaseMap", tex);
        r.SetPropertyBlock(block);
    }

    // ───────────────────────────── 매 프레임
    void Update()
    {
        if (!running) return;
        var cam = Cam;
        if (!cam) return;
        float t = Time.time;

        foreach (var s in shards)
        {
            if (s.collected || !s.ready || !s.t.gameObject.activeSelf) continue;
            // 둥실둥실 · 빙글
            s.core.localPosition = Vector3.up * Mathf.Sin(t * 1.6f + s.bobPhase) * 0.18f;
            Billboard(s.core, cam, true);
            s.core.rotation *= Quaternion.Euler(0, 30f * Mathf.Sin(t * 1.1f + s.bobPhase), 5f * Mathf.Sin(t * 1.7f + s.bobPhase)); // 글자가 나를 향해 살랑
            s.halo.position = s.core.position;
            Billboard(s.halo, cam, false);
            if (s.beam) Billboard(s.beam, cam, true);
            float tw = 0.85f + 0.15f * Mathf.Sin(t * 3.1f + s.bobPhase);
            s.light.intensity = 3f * tw;

            if (!Paused && !finale && Vector3.Distance(cam.position, s.core.position) < collectRadius)
                StartCoroutine(Collect(s));
        }
        UpdateMarker(cam);
    }

    void LateUpdate()
    {
        var cam = Cam;
        if (!cam) return;
        // 지난 프레임 흔들림 되돌리기
        cam.position -= shakeOffset; shakeOffset = Vector3.zero;
        if (!stormOn || lastShard == null) { SetStormFx(0f); PushOut(cam); return; }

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
            PushOut(cam);
            shakeOffset = Random.insideUnitSphere * 0.05f * (close + gustK);
            cam.position += shakeOffset;
            if (message && !message.gameObject.activeSelf) ShowMessage("매서운 눈보라! W를 꾹 누르고, Shift로 힘껏 나아가세요", 3f);
        }
        else PushOut(cam);
        SetStormFx(fx);
    }

    // ───────────────────────────── 충돌
    SphereCollider body;
    readonly Collider[] overlaps = new Collider[32];

    // 씬의 모양들에 충돌체 붙이기 (플레이 중에만, 씬 파일은 안 바뀜)
    void AddColliders()
    {
        int n = 0;
        foreach (var root in ws.gameObject.scene.GetRootGameObjects())
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>())
            {
                var mesh = mf.sharedMesh;
                if (!mesh || !mesh.isReadable) continue;
                if (mf.GetComponent<Collider>() || mf.transform.IsChildOf(transform)) continue;
                if (mf.name == "까마귀") continue; // 날아가는 것들
                var r = mf.GetComponent<Renderer>();
                if (!r || !r.enabled) continue;
                mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mesh;
                n++;
            }
        var go = new GameObject("체험자 몸 (충돌용)");
        go.transform.SetParent(transform, false);
        go.transform.position = new Vector3(0, -10000f, 0);
        body = go.AddComponent<SphereCollider>();
        body.radius = bodyRadius; body.isTrigger = true;
        Physics.SyncTransforms();
        Debug.Log("[살천스럽다] 충돌체 " + n + "개 붙임");
    }

    // 무언가에 파고들었으면 바깥으로 밀어냄 (벽을 따라 미끄러짐)
    void PushOut(Transform cam)
    {
        if (!cameraCollision || !body) return;
        for (int iter = 0; iter < 3; iter++)
        {
            int count = Physics.OverlapSphereNonAlloc(cam.position, bodyRadius, overlaps, ~0, QueryTriggerInteraction.Ignore);
            bool moved = false;
            for (int i = 0; i < count; i++)
            {
                var c = overlaps[i];
                if (!c || c == body || c.transform.IsChildOf(transform)) continue;
                Vector3 dir; float dist;
                if (Physics.ComputePenetration(body, cam.position, Quaternion.identity, c, c.transform.position, c.transform.rotation, out dir, out dist))
                {
                    cam.position += dir * (dist + 0.001f);
                    moved = true;
                }
            }
            if (!moved) break;
        }
    }

    float lastFx;
    void SetStormFx(float k)
    {
        if (k <= 0f && lastFx <= 0f && !stormOn) return; // 눈보라와 상관없을 땐 안 건드림 (찬바람 구역 돌풍과 안 겹치게)
        lastFx = k;
        float extra = 0.035f * k;
        RenderSettings.fogDensity += extra - fogExtra;
        fogExtra = extra;
        if (gustVolume) gustVolume.weight = Mathf.Max(k, 0f);
        if (wind) wind.volume = volume * k;
        if (storm)
        {
            var em = storm.emission;
            em.rateOverTimeMultiplier = stormOn ? 300f + 1500f * k : 0f;
        }
    }

    // ───────────────────────────── 흡수
    IEnumerator Collect(Shard s)
    {
        s.collected = true;
        if (s.last)
        {
            // 눈보라가 뚝 멎음 → 정적
            stormOn = false;
            if (storm) storm.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            SetStormFx(0f);
            yield return new WaitForSeconds(0.6f);
        }
        Play(collectClip, 1f, 1f + collected * 0.06f); // 모을수록 음이 올라감
        if (s.beam) s.beam.gameObject.SetActive(false);

        // 나(카메라)에게 쏙 빨려 들어옴
        Vector3 a = s.t.position;
        float dur = s.last ? 0.6f : 0.28f;
        for (float t = 0; t < dur; t += Time.deltaTime)
        {
            float e = Mathf.Pow(t / dur, 2f);
            var cam = Cam;
            Vector3 b = cam.position + cam.forward * 0.6f - cam.up * 0.25f;
            s.t.position = Vector3.Lerp(a, b, e);
            s.t.localScale = Vector3.one * Mathf.Lerp(1f, 0.15f, e);
            yield return null;
        }
        s.t.gameObject.SetActive(false);
        Burst(Cam.position + Cam.forward * 1.2f, 1f);
        collected++;
        UpdateCounter();
        if (counter) StartCoroutine(Pop(counter.transform));
        if (collected == shards.Count - 1 && lastShard != null && !lastShard.collected) RevealLast();
        else if (collected == shards.Count) StartCoroutine(Finale());
    }

    IEnumerator Pop(Transform t)
    {
        for (float x = 0; x < 0.25f; x += Time.deltaTime)
        {
            t.localScale = Vector3.one * (1f + 0.25f * Mathf.Sin(x / 0.25f * Mathf.PI));
            yield return null;
        }
        t.localScale = Vector3.one;
    }

    void RevealLast()
    {
        lastShard.t.gameObject.SetActive(true);
        if (lastShard.beam) SetGlow(lastShard.beam.GetComponent<Renderer>(), shardColor * 1.2f, beamTex);
        stormOn = true;
        gustNext = Time.time + 2f;
        MakeStorm(lastShard.t.position);
        if (wind) wind.Play();
        ShowMessage("마지막 조각은 매서운 눈보라 속에 있어요\n쌀쌀하고 매서운 바람을 뚫고 나아가세요", 6f);
    }

    // ───────────────────────────── 다 모았을 때
    IEnumerator Finale()
    {
        finale = true;
        LitWords.Add(word);
        if (Completed != null) Completed(word);
        if (marker) marker.gameObject.SetActive(false);
        Play(finaleClip, 1f, 1f);

        // 모든 자모가 차례로 환하게 (가까운 것부터)
        Vector3 center = Vector3.zero; float top = 0f; int nj = 0;
        foreach (var p in ws.Pieces)
        {
            if (!p || !p.visual) continue;
            var r = p.visual.GetComponent<Renderer>();
            if (!r) continue;
            center += r.bounds.center; top = Mathf.Max(top, r.bounds.max.y); nj++;
        }
        center = nj > 0 ? center / nj : Cam.position + Cam.forward * 30f;

        // 별이 떠오름
        var star = new GameObject("빛나는 별").transform;
        star.SetParent(transform, false);
        star.position = center;
        var core = Part(star, "별", crystalMesh, coreMat, Vector3.one * 1.6f);
        var halo = Part(star, "별빛", quadMesh, glowMat, Vector3.one * 14f);
        SetGlow(core.GetComponent<Renderer>(), Color.Lerp(shardColor, Color.white, 0.6f) * 10f, null);
        SetGlow(halo.GetComponent<Renderer>(), shardColor * 2f, radialTex);
        var sl = star.gameObject.AddComponent<Light>();
        sl.type = LightType.Point; sl.color = shardColor; sl.range = 120f; sl.intensity = 0f; sl.shadows = LightShadows.None;

        title.text = word; subtitle.text = meaning + "\n\n별이 다시 빛나기 시작했어요";
        StartCoroutine(FadeText(title, 0f, 1f, 1.5f, 1f));
        StartCoroutine(FadeText(subtitle, 0f, 0.9f, 1.5f, 1.8f));

        float baseFog = RenderSettings.fogDensity;
        Vector3 from = center, to = new Vector3(center.x, top + 25f, center.z);
        for (float t = 0; t < finaleSeconds; t += Time.deltaTime)
        {
            float x = Mathf.Clamp01(t / 3.5f);
            star.position = Vector3.Lerp(from, to, EaseInOut(x));
            core.Rotate(0, 90f * Time.deltaTime, 0, Space.World);
            Billboard(halo, Cam, false);
            float tw = 1f + 0.12f * Mathf.Sin(t * 9f) * Mathf.Sin(t * 3.7f);
            sl.intensity = Mathf.Lerp(0f, 6f, x) * tw;
            halo.localScale = Vector3.one * Mathf.Lerp(6f, 18f, x) * tw;
            RenderSettings.fogDensity = Mathf.Lerp(baseFog, baseFog * 0.6f, x); // 매서운 안개가 조금 걷힘
            yield return null;
        }

        if (lockEndUntilComplete) LockEnd(false);
        ws.FinishExperience();
    }

    // ───────────────────────────── ESC 메뉴 '체험 종료' 잠그기
    void LockEnd(bool on)
    {
        ws.endButtonDelay = on ? 1e7f : 0f;
        foreach (var tx in FindObjectsByType<Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (tx.text == "조금 더 둘러본 뒤에 체험을 끝낼 수 있어요" || tx.text == "빛 조각을 모두 모으면 체험을 끝낼 수 있어요")
                tx.text = on ? "빛 조각을 모두 모으면 체험을 끝낼 수 있어요" : "조금 더 둘러본 뒤에 체험을 끝낼 수 있어요";
    }

    // ───────────────────────────── 화면 표시 (HUD)
    void BuildHud()
    {
        var font = Resources.Load<Font>("Fonts/Pretendard-SemiBold");
        if (!font) font = Font.CreateDynamicFontFromOSFont("Malgun Gothic", 32);
        var go = new GameObject("[실행 중] 빛 조각 화면", typeof(Canvas), typeof(CanvasScaler));
        go.transform.SetParent(transform, false);
        var cv = go.GetComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 90;
        var sc = go.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 0.5f;
        canvasRt = go.GetComponent<RectTransform>();

        counter = HudText(go.transform, font, 30, new Vector2(0.5f, 1f), new Vector2(0, -60), new Vector2(600, 50));
        message = HudText(go.transform, font, 30, new Vector2(0.5f, 0.5f), new Vector2(0, -230), new Vector2(1400, 120));
        message.gameObject.SetActive(false);
        title = HudText(go.transform, font, 96, new Vector2(0.5f, 0.5f), new Vector2(0, 60), new Vector2(1400, 140));
        subtitle = HudText(go.transform, font, 34, new Vector2(0.5f, 0.5f), new Vector2(0, -70), new Vector2(1400, 160));
        title.color = subtitle.color = new Color(1, 1, 1, 0);

        if (showMarker)
        {
            marker = new GameObject("가까운 조각 표시", typeof(RectTransform)).GetComponent<RectTransform>();
            marker.SetParent(go.transform, false);
            marker.sizeDelta = new Vector2(22, 22);
            var dot = new GameObject("마름모", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            dot.SetParent(marker, false);
            dot.sizeDelta = new Vector2(22, 22);
            dot.localRotation = Quaternion.Euler(0, 0, 45f);
            var img = dot.GetComponent<Image>(); img.color = new Color(shardColor.r, shardColor.g, shardColor.b, 0.9f); img.raycastTarget = false;
            markerDist = HudText(marker, font, 20, new Vector2(0.5f, 0.5f), new Vector2(0, -34), new Vector2(160, 30));
            marker.gameObject.SetActive(false);
        }
    }

    Text HudText(Transform parent, Font font, int size, Vector2 anchor, Vector2 pos, Vector2 box)
    {
        var go = new GameObject("글자", typeof(RectTransform), typeof(Text), typeof(Shadow));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor; rt.anchoredPosition = pos; rt.sizeDelta = box;
        var t = go.GetComponent<Text>();
        t.font = font; t.fontSize = size; t.alignment = TextAnchor.MiddleCenter; t.color = Color.white; t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
        go.GetComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.6f);
        return t;
    }

    void UpdateCounter()
    {
        if (!counter) return;
        var sb = new System.Text.StringBuilder();
        foreach (var sh in shards)
            sb.Append(sh.collected && !sh.t.gameObject.activeSelf ? "<color=#E6F6FF>" : "<color=#FFFFFF38>").Append(sh.letter).Append("</color>  ");
        counter.text = sb.ToString().TrimEnd();
    }

    void ShowMessage(string s, float seconds)
    {
        if (!message) return;
        if (messageCo != null) StopCoroutine(messageCo);
        message.text = s;
        messageCo = StartCoroutine(FadeText(message, 0f, 0.95f, 0.5f, 0f, seconds));
    }

    IEnumerator FadeText(Text t, float from, float to, float fade, float delay, float hold = -1f)
    {
        t.gameObject.SetActive(true);
        Color c = t.color;
        t.color = new Color(c.r, c.g, c.b, from);
        if (delay > 0) yield return new WaitForSeconds(delay);
        for (float x = 0; x < fade; x += Time.deltaTime) { t.color = new Color(c.r, c.g, c.b, Mathf.Lerp(from, to, x / fade)); yield return null; }
        t.color = new Color(c.r, c.g, c.b, to);
        if (hold < 0) yield break;
        yield return new WaitForSeconds(hold);
        for (float x = 0; x < fade; x += Time.deltaTime) { t.color = new Color(c.r, c.g, c.b, Mathf.Lerp(to, 0f, x / fade)); yield return null; }
        t.gameObject.SetActive(false);
    }

    void UpdateMarker(Transform cam)
    {
        if (!marker) return;
        Shard target = null; float best = float.MaxValue;
        foreach (var s in shards)
        {
            if (s.collected || !s.ready || !s.t.gameObject.activeSelf) continue;
            float d = Vector3.Distance(cam.position, s.t.position);
            if (s.last) d *= 0.01f; // 마지막 조각이 나타나면 그것만 가리킴
            if (d < best) { best = d; target = s; }
        }
        var c = ec ? ec.Cam : Camera.main;
        if (target == null || Paused || finale || !c) { marker.gameObject.SetActive(false); return; }
        marker.gameObject.SetActive(true);

        Vector3 sp = c.WorldToScreenPoint(target.core.position);
        bool behind = sp.z < 0;
        if (behind) sp = new Vector3(Screen.width - sp.x, Screen.height - sp.y, 0);
        Vector2 center = new Vector2(Screen.width, Screen.height) * 0.5f;
        Vector2 dir = (Vector2)sp - center;
        float m = 70f * Screen.height / 1080f;
        bool off = behind || sp.x < m || sp.x > Screen.width - m || sp.y < m || sp.y > Screen.height - m;
        if (off)
        {
            if (dir.sqrMagnitude < 1e-3f) dir = Vector2.down;
            float sx = (center.x - m) / Mathf.Max(Mathf.Abs(dir.x), 1e-3f), sy = (center.y - m) / Mathf.Max(Mathf.Abs(dir.y), 1e-3f);
            sp = center + dir * Mathf.Min(sx, sy);
        }
        Vector2 local;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRt, sp, null, out local);
        marker.anchoredPosition = local;
        markerDist.text = Mathf.RoundToInt(Vector3.Distance(cam.position, target.t.position)) + "m";
        float pulse = 1f + 0.15f * Mathf.Sin(Time.time * 4f);
        marker.localScale = Vector3.one * (off ? 1.2f : 0.9f) * pulse;
    }

    // ───────────────────────────── 이펙트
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

    void Burst(Vector3 at, float size)
    {
        var go = new GameObject("불 켜짐");
        go.transform.SetParent(transform, false);
        go.transform.position = at;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = false; main.duration = 0.2f; main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.6f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 8f + size * 0.15f); main.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.35f);
        main.startColor = shardColor * 2f; main.gravityModifier = -0.05f; main.maxParticles = 300;
        main.stopAction = ParticleSystemStopAction.Destroy;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = Mathf.Clamp(size * 0.3f, 0.5f, 12f);
        var em = ps.emission; em.rateOverTime = 0; em.SetBursts(new[] { new ParticleSystem.Burst(0f, 160) });
        var sol = ps.sizeOverLifetime; sol.enabled = true; sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, 1), new Keyframe(1, 0)));
        var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = partMat; r.shadowCastingMode = ShadowCastingMode.Off;
        ps.Play();
    }

    static void Billboard(Transform t, Transform cam, bool upright)
    {
        Vector3 d = t.position - cam.position;
        if (upright) d.y = 0;
        if (d.sqrMagnitude < 1e-6f) return;
        t.rotation = Quaternion.LookRotation(d.normalized, Vector3.up);
    }

    // ───────────────────────────── 재질 · 모양 · 소리 준비
    void MakeResources()
    {
        coreMat = Res("빛 조각", "Universal Render Pipeline/Unlit", false);
        glowMat = Res("빛 무리", "Universal Render Pipeline/Unlit", true);
        partMat = Res("빛 입자", "Universal Render Pipeline/Particles/Unlit", true);
        trailMat = partMat ? new Material(partMat) { name = "빛 꼬리" } : new Material(glowMat);
        if (trailMat.HasProperty("_BaseMap")) trailMat.SetTexture("_BaseMap", null);
        radialTex = MakeTex(64, false);
        beamTex = MakeTex(64, true);
        if (partMat && partMat.HasProperty("_BaseMap")) { partMat = new Material(partMat); partMat.SetTexture("_BaseMap", radialTex); }

        crystalMesh = Crystal();
        quadMesh = Quad();

        sfx = gameObject.AddComponent<AudioSource>(); sfx.playOnAwake = false; sfx.spatialBlend = 0f;
        wind = gameObject.AddComponent<AudioSource>(); wind.playOnAwake = false; wind.loop = true; wind.spatialBlend = 0f; wind.volume = 0f;
        wind.clip = windClip ? windClip : SalcheonSounds.Wind();
        if (!collectClip) collectClip = SalcheonSounds.Chime(880f, 1.4f);
        if (!lightClip) lightClip = SalcheonSounds.Chime(1318.5f, 2.2f);
        if (!shatterClip) shatterClip = SalcheonSounds.Shatter();
        if (!finaleClip) finaleClip = SalcheonSounds.Arpeggio();

        foreach (var v in FindObjectsByType<Volume>(FindObjectsSortMode.None))
            if (v.name.Contains("돌풍")) { gustVolume = v; break; }
    }

    static Material Res(string name, string shader, bool additive)
    {
        var m = Resources.Load<Material>("살천 빛 조각/" + name);
        if (m) return m;
        // 패키지 재질이 없을 때 대비
        var sh = Shader.Find(shader);
        if (!sh) sh = Shader.Find("Sprites/Default");
        m = new Material(sh) { name = name };
        if (additive)
        {
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 2f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.One);
            m.SetFloat("_ZWrite", 0f); m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = (int)RenderQueue.Transparent;
        }
        return m;
    }

    static Texture2D MakeTex(int n, bool beam)
    {
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = beam ? "빛 기둥" : "빛 무리" };
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
                float a = beam ? Mathf.Pow(1f - Mathf.Abs(u), 2.2f) * Mathf.Pow(1f - Mathf.Abs(v), 1.2f)
                               : Mathf.Pow(Mathf.Clamp01(1f - Mathf.Sqrt(u * u + v * v)), 2.4f);
                tex.SetPixel(x, y, new Color(1, 1, 1, a));
            }
        tex.Apply();
        return tex;
    }

    static Mesh Crystal()
    {
        // 위아래로 뾰족한 얼음 결정 (팔면체를 길게)
        var v = new List<Vector3>(); var tri = new List<int>();
        Vector3 top = new Vector3(0, 1f, 0), bot = new Vector3(0, -0.8f, 0);
        var ring = new Vector3[6];
        for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3f; ring[i] = new Vector3(Mathf.Cos(a) * 0.38f, 0.1f * (i % 2), Mathf.Sin(a) * 0.38f); }
        for (int i = 0; i < 6; i++)
        {
            Vector3 a = ring[i], b = ring[(i + 1) % 6];
            AddTri(v, tri, top, b, a);
            AddTri(v, tri, bot, a, b);
        }
        var m = new Mesh { name = "빛 조각" };
        m.SetVertices(v); m.SetTriangles(tri, 0); m.RecalculateNormals(); m.RecalculateBounds();
        return m;
    }

    static void AddTri(List<Vector3> v, List<int> t, Vector3 a, Vector3 b, Vector3 c)
    {
        int i = v.Count; v.Add(a); v.Add(b); v.Add(c); t.Add(i); t.Add(i + 1); t.Add(i + 2);
    }

    static Mesh Quad()
    {
        var m = new Mesh { name = "빛 판" };
        m.vertices = new[] { new Vector3(-0.5f, -0.5f, 0), new Vector3(0.5f, -0.5f, 0), new Vector3(-0.5f, 0.5f, 0), new Vector3(0.5f, 0.5f, 0) };
        m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
        m.triangles = new[] { 0, 2, 1, 2, 3, 1 };
        m.RecalculateNormals(); m.RecalculateBounds();
        return m;
    }

    void Play(AudioClip c, float vol, float pitch)
    {
        if (!c || !sfx) return;
        sfx.pitch = pitch;
        sfx.PlayOneShot(c, vol * volume);
    }

    void OnDestroy()
    {
        RenderSettings.fogDensity -= fogExtra; fogExtra = 0f;
        if (gustVolume) gustVolume.weight = 0f;
    }

    static Vector3 Bezier(Vector3 a, Vector3 c, Vector3 b, float e) { return (1 - e) * (1 - e) * a + 2 * (1 - e) * e * c + e * e * b; }
    static float EaseInOut(float x) { x = Mathf.Clamp01(x); return x < 0.5f ? 4 * x * x * x : 1 - Mathf.Pow(-2 * x + 2, 3) / 2; }
    static Vector3 Flat(Vector3 v) { return new Vector3(v.x, 0, v.z); }

#if UNITY_EDITOR
    [UnityEditor.MenuItem("Tools/별말씀/살천스럽다/빛 조각 설정 오브젝트 만들기")]
    static void CreateSettings()
    {
        var existing = FindAnyObjectByType<SalcheonShards>(FindObjectsInactive.Include);
        if (existing) { UnityEditor.Selection.activeObject = existing; return; }
        var w = FindAnyObjectByType<WordSpace>();
        var go = new GameObject("빛 조각 모으기 (설정)");
        UnityEditor.Undo.RegisterCreatedObjectUndo(go, "빛 조각 설정");
        if (w)
        {
            var space = w.transform.Find("공간 (소품·조명 등 여기에)");
            go.transform.SetParent(space ? space : w.transform, false);
        }
        var s = go.AddComponent<SalcheonShards>();
        s.ws = w;
        UnityEditor.Selection.activeObject = go;
    }
#endif
}

// 소리 파일이 없어도 되게, 코드로 만드는 짧은 소리들
public static class SalcheonSounds
{
    const int Rate = 22050;

    public static AudioClip Chime(float freq, float len)
    {
        int n = (int)(Rate * len);
        var d = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / Rate;
            float env = Mathf.Min(1f, t * 200f) * Mathf.Exp(-t * 3.2f);
            float s = Mathf.Sin(2 * Mathf.PI * freq * t) + 0.4f * Mathf.Sin(2 * Mathf.PI * freq * 2.01f * t) * Mathf.Exp(-t * 4f)
                    + 0.18f * Mathf.Sin(2 * Mathf.PI * freq * 3.98f * t) * Mathf.Exp(-t * 6f);
            d[i] = s * env * 0.35f;
        }
        return Make("차임 " + (int)freq, d);
    }

    public static AudioClip Arpeggio()
    {
        float[] notes = { 659.25f, 783.99f, 987.77f, 1318.5f, 1567.98f };
        float len = 4f; int n = (int)(Rate * len);
        var d = new float[n];
        for (int k = 0; k < notes.Length; k++)
        {
            int off = (int)(Rate * k * 0.22f);
            for (int i = 0; i + off < n; i++)
            {
                float t = (float)i / Rate;
                float env = Mathf.Min(1f, t * 150f) * Mathf.Exp(-t * 1.6f);
                d[i + off] += (Mathf.Sin(2 * Mathf.PI * notes[k] * t) + 0.3f * Mathf.Sin(2 * Mathf.PI * notes[k] * 2f * t)) * env * 0.16f;
            }
        }
        return Make("다 모음", d);
    }

    public static AudioClip Shatter()
    {
        int n = (int)(Rate * 1.2f);
        var d = new float[n];
        var r = new System.Random(3);
        float prev = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / Rate;
            float w = (float)r.NextDouble() * 2f - 1f;
            float hp = w - prev; prev = w;                       // 쨍한 소리만 남기기
            float env = Mathf.Exp(-t * 5f);
            float tink = Mathf.Sin(2 * Mathf.PI * (2400f + 600f * Mathf.Sin(t * 40f)) * t) * Mathf.Exp(-t * 9f);
            d[i] = (hp * 0.25f + tink * 0.2f) * env;
        }
        return Make("깨짐", d);
    }

    public static AudioClip Wind()
    {
        float len = 4f; int n = (int)(Rate * len);
        var d = new float[n];
        var r = new System.Random(5);
        float b = 0f, lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float w = (float)r.NextDouble() * 2f - 1f;
            b = Mathf.Clamp(b + w * 0.02f, -1f, 1f) * 0.998f;      // 낮게 웅웅거리는 바람
            lp += (w - lp) * 0.08f;                                // 쉭쉭거리는 눈발
            float t = (float)i / Rate;
            float howl = 0.6f + 0.4f * Mathf.Sin(2 * Mathf.PI * t / len * 2f);
            d[i] = (b * 0.9f + lp * 0.5f) * howl;
        }
        // 이음새가 안 튀게 앞뒤 섞기
        int fade = Rate / 4;
        for (int i = 0; i < fade; i++)
        {
            float k = (float)i / fade;
            d[i] = d[i] * k + d[n - fade + i] * (1f - k);
        }
        System.Array.Resize(ref d, n - fade);
        return Make("눈보라", d);
    }

    static AudioClip Make(string name, float[] d)
    {
        var c = AudioClip.Create(name, d.Length, 1, Rate, false);
        c.SetData(d, 0);
        return c;
    }
}
