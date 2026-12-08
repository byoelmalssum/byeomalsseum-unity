using System.Collections;
using System.Collections.Generic;
using Byeolmalsseum;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// [살천스럽다] 빛 조각 모으기 — 뼈대 (이 단어 폴더 전용 복사본)
//  ① 체험이 시작되면 공간 곳곳에 빛 조각이 나타남 (기본 5개 = 4개 + 마지막 1개)
//  ② 닿으면 나에게 쏙 흡수
//  ③ 4개를 모으면 마지막 조각이 나타나고, 단어의 뜻을 몸으로 겪어야 얻을 수 있음 (단어마다 다름)
//  ④ 다 모으면 별이 떠올라 빛나고 → 첫인상 화면으로
//
//  · 단어마다 이 스크립트를 물려받은 스크립트가 있음 (SalcheonShards, GilchadaShards …) — 디자인·마지막 체험만 다름
//  · 씬에 아무것도 안 해도 자동으로 붙음
//  · 자리를 직접 정하려면: 메뉴 Tools > 별말씀 > 살천스럽다 > 빛 조각 자리 놓기
//      → '빛 조각 모으기 (설정)' 아래 '빛 조각 자리'의 점들을 Scene 창에서 끌어서 옮기면 그 자리에 생김
public abstract class SalcheonShardsBase : MonoBehaviour
{
    public enum AutoArea { 공간_전체, 시작_앞쪽_길 }

    [Header("단어")]
    public string word = "";
    public string meaning = "";

    [Header("빛 조각")]
    [Tooltip("조각 수 (마지막 조각 포함)")] [Range(2, 12)] public int shardCount = 5;
    [ColorUsage(false, true)] public Color shardColor = new Color(0.55f, 0.85f, 1f, 1f);
    [Tooltip("빛 조각 밝기")] public float shardGlow = 4f;
    [Tooltip("이 거리(m) 안으로 가면 흡수")] public float collectRadius = 3.5f;
    [Tooltip("바닥에서 조각 높이 (m) — 자동 배치일 때")] public float shardHeight = 1.8f;
    [Tooltip("조각 위로 빛 기둥 (멀리서도 찾기 쉬움)")] public bool beams = true;
    [Tooltip("화면에 가장 가까운 조각 방향 표시")] public bool showMarker = true;

    [Header("자동 배치 (직접 놓은 자리가 없을 때)")]
    public AutoArea autoArea = AutoArea.공간_전체;
    [Tooltip("숨는 자리를 정하는 번호. 바꾸면 다른 자리")] public int seed = 11;
    [Tooltip("켜면 체험할 때마다 숨는 자리가 바뀜")] public bool randomEachPlay = false;
    [Tooltip("조각끼리 최소 이만큼(m) 떨어짐")] public float minGap = 14f;
    [Tooltip("글자(자모)나 시작 지점에서 이 거리(m) 안에만 둠")] public float nearLetters = 28f;

    [Header("충돌")]
    [Tooltip("켜면 산·나무·글자 등을 뚫고 지나가지 못함")] public bool cameraCollision = true;
    [Tooltip("체험자 몸 크기 (m)")] public float bodyRadius = 0.45f;

    [Header("끝")]
    [Tooltip("다 모은 뒤 첫인상 화면으로 넘어가기까지 (초)")] public float finaleSeconds = 7f;
    [Tooltip("다 모았을 때 화면에 단어 뜻도 띄울지")] public bool showMeaning = false;
    [Tooltip("켜면 ESC 메뉴가 일시정지가 되고, '체험 종료' 대신 '게임 재개' 버튼이 나옴 (빛 조각을 다 모으면 저절로 끝나니까)")] public bool escIsPause = true;
    [Tooltip("다 모으기 전엔 ESC 메뉴의 '체험 종료'를 숨김 (escIsPause가 꺼져 있을 때만)")] public bool lockEndUntilComplete = true;

    [Header("소리 (비워 두면 코드로 만든 소리)")]
    public AudioClip collectClip;
    public AudioClip finaleClip;
    [Range(0f, 1f)] public float volume = 0.7f;

    // 다른 씬(별우주 등)에서 쓸 수 있게: 이번 실행 중 빛을 되찾은 단어들
    public static readonly HashSet<string> LitWords = new HashSet<string>();
    public static event System.Action<string> Completed;

    public const string SpotsName = "빛 조각 자리";
    public const string LastSpotName = "마지막 조각";

    // ───────────────────────────── 단어마다 바꾸는 부분
    protected virtual void ApplyDefaults() { }                     // 처음 붙을 때 기본값
    protected abstract Mesh BuildShardMesh();                       // 조각 모양
    protected virtual void AnimateShard(Shard s, Transform cam, float t)   // 둥실거리는 모습
    {
        s.core.localPosition = Vector3.up * Mathf.Sin(t * 1.6f + s.phase) * 0.18f;
        s.core.Rotate(0, 140f * Time.deltaTime, 0, Space.World);
    }
    protected virtual string IntroMessage { get { return "공간 곳곳에 흩어진 빛 조각을 모아 주세요"; } }
    protected virtual string FinalMessage { get { return "마지막 조각이 나타났어요"; } }
    protected virtual float ChimeBase { get { return 880f; } }
    protected virtual IEnumerator FinalChallenge(Shard last) { yield break; } // 마지막 조각이 나타난 뒤 (얻을 때까지 계속)
    protected virtual void FinalUpdate(Transform cam) { }           // 마지막 조각 체험 중 매 프레임
    protected virtual void FinalLateUpdate(Transform cam) { }       // 카메라를 밀거나 할 때
    protected virtual void OnFinalCollected() { }                   // 마지막 조각을 얻은 순간 (정리)
    protected virtual Vector3 ExtraFinalSpot(Vector3 last, Vector3 start, int i) { return last; }
#if UNITY_EDITOR
    protected virtual void EditorExtraMarkers(Transform lastMarker, Vector3 start) { }
#endif

    // ───────────────────────────── 자동 설치
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Hook()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    // 'Play 할 때 씬 다시 불러오기'가 꺼져 있으면 위 신호가 안 옴 → 열려 있는 씬도 직접 확인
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
            if (root.GetComponentInChildren<SalcheonShardsBase>(true)) return; // 직접 둔 게 있으면 그걸 씀 (꺼져 있으면 기능 끔)
            var w = root.GetComponentInChildren<WordSpace>(true);
            if (w) found = w;
        }
        if (!found) return;
        var type = TypeFor(found.word);
        if (type == null) return;
        var go = new GameObject("[실행 중] 빛 조각 모으기");
        SceneManager.MoveGameObjectToScene(go, scene);
        var c = (SalcheonShardsBase)go.AddComponent(type);
        c.ws = found;
        c.ApplyDefaults();
        Debug.Log("[빛 조각] " + found.word + " 빛 조각 모으기 자동으로 붙음");
    }

    // 단어 → 그 단어의 빛 조각 스크립트
    public static System.Type TypeFor(string w)
    {
        foreach (var t in typeof(SalcheonShardsBase).Assembly.GetTypes())
        {
            if (t.IsAbstract || !typeof(SalcheonShardsBase).IsAssignableFrom(t)) continue;
            var a = (SalcheonShardsWordAttribute)System.Attribute.GetCustomAttribute(t, typeof(SalcheonShardsWordAttribute));
            if (a != null && a.word == w) return t;
        }
        return null;
    }

    // ───────────────────────────── 상태
    public class Shard
    {
        public Transform t, core, halo, beam;
        public Light light;
        public Vector3 spot;
        public bool collected, last, ready;
        public float phase;
    }

    [HideInInspector] public WordSpace ws;
    protected ExperienceCamera ec;
    protected readonly List<Shard> shards = new List<Shard>();
    protected Shard lastShard;
    protected int collected;
    protected bool running, finale, finalActive;
    protected bool finalCollectable = true;
    protected Bounds area;
    protected Vector3 startPos;
    protected Vector3 shake;
    protected MaterialPropertyBlock block;
    protected Material coreMat, glowMat, partMat, trailMat;
    protected Texture2D radialTex, beamTex;
    protected Mesh shardMesh, quadMesh, starMesh;
    protected AudioSource sfx;
    Vector3 shakeApplied;
    protected static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    // HUD
    Text message, title, subtitle, markerDist;
    RectTransform marker, canvasRt;
    readonly List<Image> pips = new List<Image>();
    Coroutine messageCo;
    Image fade;

    void Reset() { ApplyDefaults(); }

    protected virtual void Start()
    {
        if (!ws) ws = FindAnyObjectByType<WordSpace>();
        if (!ws) { enabled = false; return; }
        ec = ws.experienceCamera;
        block = new MaterialPropertyBlock();
        StartCoroutine(Main());
    }

    protected Transform Cam { get { return ec ? ec.transform : (Camera.main ? Camera.main.transform : null); } }
    protected bool Paused { get { return ec && ec.Paused; } }

    IEnumerator Main()
    {
        while ((int)ws.CurrentPhase < (int)WordSpace.Phase.체험) yield return null;
        if (ws.CurrentPhase == WordSpace.Phase.종료) yield break;
        Debug.Log("[빛 조각] " + word + " 빛 조각 모으기 시작");

        MakeResources();
        BuildHud();
        if (escIsPause) MakePauseMenu();
        else if (lockEndUntilComplete) LockEnd(true);
        if (cameraCollision) AddColliders();

        startPos = Cam.position;
        area = MoveArea();
        Vector3 last;
        var spots = GetSpots(out last);
        int n = spots.Count + 1;
        for (int i = 0; i < n; i++)
        {
            var s = MakeShard(i);
            s.last = i == n - 1;
            s.spot = s.last ? last : spots[i];
            s.t.position = s.spot;
            shards.Add(s);
            if (s.last) { lastShard = s; s.t.gameObject.SetActive(false); s.ready = true; }
            else StartCoroutine(Appear(s, i * 0.08f));
        }
        running = true;
        UpdateCounter();
        ShowMessage(IntroMessage, 5f);
    }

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

    // ───────────────────────────── 자리
    Bounds MoveArea()
    {
        var lim = ws.ComputeMoveBounds();
        if (lim.HasValue) return lim.Value;
        var b = new Bounds(Cam ? Cam.position : transform.position, Vector3.one * 60f);
        foreach (var p in ws.Pieces) if (p && p.visual) { var r = p.visual.GetComponent<Renderer>(); if (r) b.Encapsulate(r.bounds); }
        return b;
    }

    // 직접 놓은 자리('빛 조각 자리' 아래 점들)가 있으면 그것, 없으면 자동
    List<Vector3> GetSpots(out Vector3 last)
    {
        var root = transform.Find(SpotsName);
        if (root && root.childCount >= 2)
        {
            var list = new List<Vector3>();
            Transform lastT = root.Find(LastSpotName);
            foreach (Transform c in root) if (c != lastT && c.gameObject.activeSelf) list.Add(c.position);
            if (!lastT) { lastT = root.GetChild(root.childCount - 1); list.RemoveAt(list.Count - 1); }
            last = lastT.position;
            Debug.Log("[빛 조각] 직접 놓은 자리 사용: " + list.Count + "개 + 마지막 1개");
            return list;
        }
        return AutoSpots(shardCount - 1, out last, true);
    }

    // 높이: 아래로 쏴서 땅을 찾음 (단어마다 바꿀 수 있음)
    protected virtual float GroundY(float x, float z)
    {
        // 위에서 아래로 쏴서 가장 높은 곳 = 그 자리의 지면(산이면 산 꼭대기) (하늘 돔처럼 엄청 큰 것·조각 자신은 무시)
        float top = (Application.isPlaying ? startPos.y : area.center.y) + 300f;
        RaycastHit[] hits = Physics.RaycastAll(new Vector3(x, top, z), Vector3.down, 800f, ~0, QueryTriggerInteraction.Ignore);
        float best = float.MinValue;
        foreach (var h in hits)
        {
            if (h.collider.transform.IsChildOf(transform)) continue;
            var b = h.collider.bounds.size;
            if (b.x > 400f || b.z > 400f) continue;
            if (h.point.y > best) best = h.point.y;
        }
        return best > float.MinValue ? best : (ws ? ws.floorHeight : 0f);
    }

    protected virtual List<Vector3> AutoSpots(int count, out Vector3 last, bool log)
    {
        var rng = randomEachPlay && Application.isPlaying ? new System.Random() : new System.Random(seed);
        Vector3 start = startPos;
        Vector3 fwd = StartForward();

        // 가로막는 것들
        var blocks = new List<Bounds>();
        foreach (var root in ws.gameObject.scene.GetRootGameObjects())
            foreach (var r in root.GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
                if (r.transform.IsChildOf(transform)) continue;
                var b = r.bounds;
                if (b.size.y < 4f && (b.size.x > 60f || b.size.z > 60f)) continue; // 납작하고 넓은 것 = 땅
                if (b.size.x > 40f || b.size.z > 40f) continue;                    // 큰 것(땅·산·하늘)은 아래 높이 검사로 거름
                b.Expand(new Vector3(1.6f, 0, 1.6f));
                blocks.Add(b);
            }

        var interest = new List<Vector3> { start };
        foreach (var p in ws.Pieces) if (p && p.transform) interest.Add(p.transform.position);

        int rNear = 0, rHigh = 0, rBlock = 0, rOverlap = 0;
        float startGround = GroundY(start.x, start.z);
        var cand = new List<Vector3>();
        for (int i = 0; i < 5000 && cand.Count < 800; i++)
        {
            float x, z;
            if (autoArea == AutoArea.시작_앞쪽_길)
            {
                float d = Mathf.Lerp(10f, 110f, (float)rng.NextDouble());
                Vector3 side = Vector3.Cross(Vector3.up, fwd);
                Vector3 q = start + fwd * d + side * (float)(rng.NextDouble() * 2 - 1) * 2.5f;
                x = q.x; z = q.z;
            }
            else
            {
                x = Mathf.Lerp(area.min.x, area.max.x, (float)rng.NextDouble());
                z = Mathf.Lerp(area.min.z, area.max.z, (float)rng.NextDouble());
                float near = float.MaxValue;
                foreach (var q in interest) near = Mathf.Min(near, Flat(new Vector3(x, 0, z) - q).magnitude);
                if (near > nearLetters) continue;
            }
            var p = new Vector3(x, 0, z);
            if (Flat(p - start).magnitude < 6f) { rNear++; continue; }
            float gy = GroundY(x, z);
            if (gy > startGround + 4f) { rHigh++; continue; }   // 산·바위 위 (= 산 속) 은 안 됨
            p.y = gy + shardHeight;
            bool hit = false;
            foreach (var b in blocks)
                if (p.x > b.min.x && p.x < b.max.x && p.z > b.min.z && p.z < b.max.z && b.max.y > gy + 0.6f) { hit = true; break; }
            if (hit && autoArea == AutoArea.공간_전체) { rBlock++; continue; }
            if (Physics.CheckSphere(p, 0.8f, ~0, QueryTriggerInteraction.Ignore)) { rOverlap++; continue; }
            cand.Add(p);
        }
        int realCand = cand.Count;
        while (cand.Count < count + 2)
        {
            // 자리가 부족하면 시작 지점 둘레에 흩어 놓음 (한 줄로 서지 않게)
            float ang = (float)rng.NextDouble() * Mathf.PI * 2f, rad = Mathf.Lerp(10f, nearLetters, (float)rng.NextDouble());
            Vector3 q = start + new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang)) * rad;
            cand.Add(new Vector3(q.x, GroundY(q.x, q.z) + shardHeight, q.z));
        }

        // 마지막 조각: 시작 지점에서 먼 쪽 중 주변이 트인 곳
        float bestScore = float.MinValue; last = cand[0];
        foreach (var p in cand)
        {
            int near = 0;
            foreach (var b in blocks) if (Flat(b.center - p).magnitude < 8f) near++;
            float score = Mathf.Min(Flat(p - start).magnitude, 60f) - near * 6f - Mathf.Max(0f, Flat(p - start).magnitude - 60f) * 0.5f;
            if (score > bestScore) { bestScore = score; last = p; }
        }

        var chosen = new List<Vector3>();
        // 첫 조각: 시작하자마자 정면에 보이게
        {
            Vector3 want = start + fwd * 12f; float bd = float.MaxValue; Vector3 pick = want;
            foreach (var p in cand) { float d = Flat(p - want).magnitude; if (d < bd) { bd = d; pick = p; } }
            chosen.Add(pick);
        }
        cand.Sort((a, b) => Flat(a - start).sqrMagnitude.CompareTo(Flat(b - start).sqrMagnitude));
        if (cand.Count > 40) cand.RemoveRange(Mathf.Max(40, cand.Count * 2 / 3), cand.Count - Mathf.Max(40, cand.Count * 2 / 3));
        for (int i = cand.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); var tmp = cand[i]; cand[i] = cand[j]; cand[j] = tmp; }
        for (float gap = minGap; chosen.Count < count && gap > 2f; gap *= 0.75f)
            foreach (var p in cand)
            {
                if (chosen.Count >= count) break;
                if (Flat(p - last).magnitude < 14f) continue;
                bool ok = true;
                foreach (var c in chosen) if (Flat(p - c).magnitude < gap) { ok = false; break; }
                if (ok) chosen.Add(p);
            }
        while (chosen.Count < count) chosen.Add(cand[rng.Next(cand.Count)]);
        if (log)
        {
            string at = "";
            foreach (var c in chosen) at += " (" + Mathf.RoundToInt(c.x - start.x) + "," + Mathf.RoundToInt(c.z - start.z) + ")";
            Debug.Log("[빛 조각] 자동 배치: " + count + "개 + 마지막 1개 · 후보 " + realCand + "곳 (제외: 높음 " + rHigh + ", 물건 " + rBlock + ", 겹침 " + rOverlap + ") · 시작 기준 자리" + at + " · 마지막 (" + Mathf.RoundToInt(last.x - start.x) + "," + Mathf.RoundToInt(last.z - start.z) + ")");
        }
        return chosen;
    }

    protected Vector3 StartForward()
    {
        Transform st = ec ? (ec.startPoint ? ec.startPoint : ec.transform) : null;
        Vector3 f = st ? st.forward : Vector3.forward;
        f.y = 0;
        return f.sqrMagnitude > 1e-4f ? f.normalized : Vector3.forward;
    }

    // ───────────────────────────── 조각 만들기
    protected virtual Shard MakeShard(int index)
    {
        var s = new Shard { phase = Random.value * 6.28f };
        var go = new GameObject("빛 조각 " + (index + 1));
        go.transform.SetParent(transform, false);
        s.t = go.transform;
        s.core = Part(s.t, "조각", shardMesh, coreMat, Vector3.one);
        s.halo = Part(s.t, "빛무리", quadMesh, glowMat, Vector3.one * 3.4f);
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

    protected Transform Part(Transform parent, string name, Mesh mesh, Material mat, Vector3 scale)
    {
        var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(parent, false);
        go.transform.localScale = scale;
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        var r = go.GetComponent<MeshRenderer>();
        r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
        return go.transform;
    }

    protected void SetGlow(Renderer r, Color c, Texture tex)
    {
        r.GetPropertyBlock(block);
        block.SetColor(BaseColorId, c);
        if (tex) block.SetTexture("_BaseMap", tex);
        r.SetPropertyBlock(block);
    }

    // ───────────────────────────── 매 프레임
    protected virtual void Update()
    {
        if (!running) return;
        var cam = Cam;
        if (!cam) return;
        float t = Time.time;
        if (finalActive && !finale) FinalUpdate(cam);

        foreach (var s in shards)
        {
            if (s.collected || !s.ready || !s.t.gameObject.activeSelf) continue;
            AnimateShard(s, cam, t);
            s.halo.position = s.core.position;
            Billboard(s.halo, cam, false);
            if (s.beam) Billboard(s.beam, cam, true);
            s.light.intensity = 3f * (0.85f + 0.15f * Mathf.Sin(t * 3.1f + s.phase));

            if (s.last && !finalCollectable) continue;
            if (!Paused && !finale && Vector3.Distance(cam.position, s.core.position) < collectRadius)
                StartCoroutine(Collect(s));
        }
        UpdateMarker(cam);
    }

    protected virtual void LateUpdate()
    {
        var cam = Cam;
        if (!cam) return;
        cam.position -= shakeApplied; shakeApplied = Vector3.zero;
        if (finalActive && !finale) FinalLateUpdate(cam);
        PushOut(cam);
        if (shake != Vector3.zero) { cam.position += shake; shakeApplied = shake; shake = Vector3.zero; }
    }

    // ───────────────────────────── 흡수
    IEnumerator Collect(Shard s)
    {
        s.collected = true;
        if (s.last) { finalActive = false; OnFinalCollected(); yield return new WaitForSeconds(0.4f); }
        Play(collectClip, 1f, 1f + collected * 0.06f);
        if (s.beam) s.beam.gameObject.SetActive(false);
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
        Burst(Cam.position + Cam.forward * 1.2f, 1f, 80);
        collected++;
        UpdateCounter();
        if (collected == shards.Count - 1 && lastShard != null && !lastShard.collected) StartCoroutine(RunFinal());
        else if (collected == shards.Count) StartCoroutine(Finale());
    }

    IEnumerator RunFinal()
    {
        yield return new WaitForSeconds(0.6f);
        lastShard.t.gameObject.SetActive(true);
        lastShard.t.localScale = Vector3.one;
        if (lastShard.beam) SetGlow(lastShard.beam.GetComponent<Renderer>(), shardColor * 1.2f, beamTex);
        Burst(lastShard.t.position, 2f, 120);
        finalActive = true;
        ShowMessage(FinalMessage, 6f);
        yield return FinalChallenge(lastShard);
    }

    // ───────────────────────────── 다 모았을 때
    IEnumerator Finale()
    {
        finale = true;
        LitWords.Add(word);
        if (Completed != null) Completed(word);
        if (marker) marker.gameObject.SetActive(false);
        Play(finaleClip, 1f, 1f);

        Vector3 center = Vector3.zero; float top = 0f; int nj = 0;
        foreach (var p in ws.Pieces)
        {
            if (!p || !p.visual) continue;
            var r = p.visual.GetComponent<Renderer>();
            if (!r) continue;
            center += r.bounds.center; top = Mathf.Max(top, r.bounds.max.y); nj++;
        }
        center = nj > 0 ? center / nj : Cam.position + Cam.forward * 30f;

        var star = new GameObject("빛나는 별").transform;
        star.SetParent(transform, false);
        star.position = center;
        var core = Part(star, "별", starMesh, coreMat, Vector3.one * 1.6f);
        var halo = Part(star, "별빛", quadMesh, glowMat, Vector3.one * 14f);
        SetGlow(core.GetComponent<Renderer>(), Color.Lerp(shardColor, Color.white, 0.6f) * 10f, null);
        SetGlow(halo.GetComponent<Renderer>(), shardColor * 2f, radialTex);
        var sl = star.gameObject.AddComponent<Light>();
        sl.type = LightType.Point; sl.color = shardColor; sl.range = 120f; sl.intensity = 0f; sl.shadows = LightShadows.None;

        title.text = word; subtitle.text = (showMeaning && meaning != "" ? meaning + "\n\n" : "") + "별이 다시 빛나기 시작했어요";
        StartCoroutine(FadeText(title, 0f, 1f, 1.5f, 1f));
        StartCoroutine(FadeText(subtitle, 0f, 0.9f, 1.5f, 1.8f));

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
            yield return null;
        }
        if (lockEndUntilComplete && !escIsPause) LockEnd(false);
        ws.FinishExperience();
    }

    // ───────────────────────────── ESC 메뉴 → 일시정지 + '게임 재개' 버튼
    void MakePauseMenu()
    {
        ws.endButtonDelay = 0f; // 버튼이 늘 보이게
        foreach (var b in FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (b.name != "체험 종료 버튼") continue;
            b.onClick.RemoveAllListeners();
            b.onClick.AddListener(() => ws.SetPaused(false));
            foreach (var t in b.GetComponentsInChildren<Text>(true)) t.text = "게임 재개";
        }
        foreach (var tx in FindObjectsByType<Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (tx.text.StartsWith("계속 둘러보려면")) tx.text = "일시정지";
            else if (tx.text == "조금 더 둘러본 뒤에 체험을 끝낼 수 있어요") tx.text = "";
        }
    }

    // ───────────────────────────── ESC 메뉴 '체험 종료' 잠그기
    void LockEnd(bool on)
    {
        ws.endButtonDelay = on ? 1e7f : 0f;
        foreach (var tx in FindObjectsByType<Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (tx.text == "조금 더 둘러본 뒤에 체험을 끝낼 수 있어요" || tx.text == "빛 조각을 모두 모으면 체험을 끝낼 수 있어요")
                tx.text = on ? "빛 조각을 모두 모으면 체험을 끝낼 수 있어요" : "조금 더 둘러본 뒤에 체험을 끝낼 수 있어요";
    }

    // ───────────────────────────── 충돌
    SphereCollider body;
    readonly Collider[] overlaps = new Collider[32];

    void AddColliders()
    {
        int n = 0;
        foreach (var root in ws.gameObject.scene.GetRootGameObjects())
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>())
            {
                var mesh = mf.sharedMesh;
                if (!mesh || !mesh.isReadable) continue;
                if (mf.GetComponent<Collider>() || mf.transform.IsChildOf(transform)) continue;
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
        Debug.Log("[빛 조각] 충돌체 " + n + "개 붙임");
    }

    protected void PushOut(Transform cam)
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

    // ───────────────────────────── 화면 표시
    void BuildHud()
    {
        var font = Resources.Load<Font>("Fonts/Pretendard-SemiBold");
        if (!font) font = Font.CreateDynamicFontFromOSFont("Malgun Gothic", 32);
        var go = new GameObject("[실행 중] 빛 조각 화면", typeof(Canvas), typeof(CanvasScaler));
        go.transform.SetParent(transform, false);
        var cv = go.GetComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 90;
        var sc = go.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 0.5f;
        canvasRt = go.GetComponent<RectTransform>();

        fade = UiImage(go.transform, "가림막", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0, 0, 0, 0));

        // 위쪽 알약 모양 표시: 빛 조각 ◆◆◇◇◇
        int n = Mathf.Max(2, shardCount);
        float w = 190f + n * 34f;
        var pill = UiImage(go.transform, "빛 조각 표시", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -56), new Vector2(w, 56), new Color(0.02f, 0.03f, 0.07f, 0.55f));
        var label = HudText(pill.transform, font, 24, new Vector2(0f, 0.5f), new Vector2(22, 0), new Vector2(120, 40));
        label.alignment = TextAnchor.MiddleLeft; label.rectTransform.pivot = new Vector2(0f, 0.5f);
        label.text = "빛 조각";
        for (int i = 0; i < n; i++)
        {
            var d = UiImage(pill.transform, "칸", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(140 + i * 34, 0), new Vector2(16, 16), Color.white);
            d.rectTransform.localRotation = Quaternion.Euler(0, 0, 45f);
            pips.Add(d);
        }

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
            var dot = UiImage(marker, "마름모", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(22, 22), new Color(shardColor.r, shardColor.g, shardColor.b, 0.9f));
            dot.rectTransform.localRotation = Quaternion.Euler(0, 0, 45f);
            markerDist = HudText(marker, font, 20, new Vector2(0.5f, 0.5f), new Vector2(0, -34), new Vector2(160, 30));
            marker.gameObject.SetActive(false);
        }
    }

    Image UiImage(Transform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 size, Color c)
    {
        var rt = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = new Vector2(0.5f, 0.5f);
        if (aMin == aMax) { rt.anchoredPosition = pos; rt.sizeDelta = size; }
        else { rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero; }
        var img = rt.GetComponent<Image>(); img.color = c; img.raycastTarget = false;
        return img;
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
        for (int i = 0; i < pips.Count; i++)
        {
            bool on = i < collected;
            pips[i].color = on ? new Color(shardColor.r, shardColor.g, shardColor.b, 1f) : new Color(1, 1, 1, 0.22f);
            pips[i].rectTransform.sizeDelta = on ? new Vector2(18, 18) : new Vector2(14, 14);
        }
    }

    protected void ShowMessage(string s, float seconds)
    {
        if (!message) return;
        if (messageCo != null) StopCoroutine(messageCo);
        message.text = s;
        messageCo = StartCoroutine(FadeText(message, 0f, 0.95f, 0.5f, 0f, seconds));
    }

    protected bool MessageShowing { get { return message && message.gameObject.activeSelf; } }

    IEnumerator FadeText(Text t, float from, float to, float fadeSec, float delay, float hold = -1f)
    {
        t.gameObject.SetActive(true);
        Color c = t.color;
        t.color = new Color(c.r, c.g, c.b, from);
        if (delay > 0) yield return new WaitForSeconds(delay);
        for (float x = 0; x < fadeSec; x += Time.deltaTime) { t.color = new Color(c.r, c.g, c.b, Mathf.Lerp(from, to, x / fadeSec)); yield return null; }
        t.color = new Color(c.r, c.g, c.b, to);
        if (hold < 0) yield break;
        yield return new WaitForSeconds(hold);
        for (float x = 0; x < fadeSec; x += Time.deltaTime) { t.color = new Color(c.r, c.g, c.b, Mathf.Lerp(to, 0f, x / fadeSec)); yield return null; }
        t.gameObject.SetActive(false);
    }

    // 화면을 잠깐 덮었다 걷기 (순간이동할 때)
    protected IEnumerator FadeScreen(Color c, float inSec, float holdSec, float outSec, System.Action atDark)
    {
        for (float t = 0; t < inSec; t += Time.deltaTime) { fade.color = new Color(c.r, c.g, c.b, t / inSec); yield return null; }
        fade.color = new Color(c.r, c.g, c.b, 1f);
        if (atDark != null) atDark();
        yield return new WaitForSeconds(holdSec);
        for (float t = 0; t < outSec; t += Time.deltaTime) { fade.color = new Color(c.r, c.g, c.b, 1f - t / outSec); yield return null; }
        fade.color = new Color(c.r, c.g, c.b, 0f);
    }

    void UpdateMarker(Transform cam)
    {
        if (!marker) return;
        Shard target = null; float best = float.MaxValue;
        foreach (var s in shards)
        {
            if (s.collected || !s.ready || !s.t.gameObject.activeSelf) continue;
            float d = Vector3.Distance(cam.position, s.t.position);
            if (s.last) d *= 0.01f;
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
        marker.localScale = Vector3.one * (off ? 1.2f : 0.9f) * (1f + 0.15f * Mathf.Sin(Time.time * 4f));
    }

    // ───────────────────────────── 이펙트
    protected void Burst(Vector3 at, float size, int count)
    {
        var go = new GameObject("반짝");
        go.transform.SetParent(transform, false);
        go.transform.position = at;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = false; main.duration = 0.2f; main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.4f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 5f + size); main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.22f);
        main.startColor = shardColor * 2f; main.gravityModifier = -0.05f; main.maxParticles = 400;
        main.stopAction = ParticleSystemStopAction.Destroy;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = Mathf.Clamp(size * 0.3f, 0.2f, 12f);
        var em = ps.emission; em.rateOverTime = 0; em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
        var sol = ps.sizeOverLifetime; sol.enabled = true; sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, 1), new Keyframe(1, 0)));
        var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = partMat; r.shadowCastingMode = ShadowCastingMode.Off;
        ps.Play();
    }

    protected static void Billboard(Transform t, Transform cam, bool upright)
    {
        Vector3 d = t.position - cam.position;
        if (upright) d.y = 0;
        if (d.sqrMagnitude < 1e-6f) return;
        t.rotation = Quaternion.LookRotation(d.normalized, Vector3.up);
    }

    // ───────────────────────────── 재질 · 모양 · 소리
    void MakeResources()
    {
        coreMat = Res("빛 조각", "Universal Render Pipeline/Unlit", false);
        glowMat = Res("빛 무리", "Universal Render Pipeline/Unlit", true);
        partMat = Res("빛 입자", "Universal Render Pipeline/Particles/Unlit", true);
        radialTex = MakeTex(64, false);
        beamTex = MakeTex(64, true);
        trailMat = partMat ? new Material(partMat) : new Material(glowMat);
        if (trailMat.HasProperty("_BaseMap")) trailMat.SetTexture("_BaseMap", null);
        if (partMat && partMat.HasProperty("_BaseMap")) { partMat = new Material(partMat); partMat.SetTexture("_BaseMap", radialTex); }
        shardMesh = BuildShardMesh();
        quadMesh = Quad();
        starMesh = SalcheonMeshKit.Crystal();
        sfx = gameObject.AddComponent<AudioSource>(); sfx.playOnAwake = false; sfx.spatialBlend = 0f;
        if (!collectClip) collectClip = SalcheonSounds.Chime(ChimeBase, 1.4f);
        if (!finaleClip) finaleClip = SalcheonSounds.Arpeggio(ChimeBase * 0.75f);
        OnResourcesReady();
    }

    protected virtual void OnResourcesReady() { }

    static Material Res(string name, string shader, bool additive)
    {
        var m = Resources.Load<Material>("살천 빛 조각/" + name);
        if (m) return m;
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
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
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

    protected static Mesh Quad()
    {
        var m = new Mesh { name = "빛 판" };
        m.vertices = new[] { new Vector3(-0.5f, -0.5f, 0), new Vector3(0.5f, -0.5f, 0), new Vector3(-0.5f, 0.5f, 0), new Vector3(0.5f, 0.5f, 0) };
        m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
        m.triangles = new[] { 0, 2, 1, 2, 3, 1 };
        m.RecalculateNormals(); m.RecalculateBounds();
        return m;
    }

    protected void Play(AudioClip c, float vol, float pitch)
    {
        if (!c || !sfx) return;
        sfx.pitch = pitch;
        sfx.PlayOneShot(c, vol * volume);
    }

    protected static Vector3 Bezier(Vector3 a, Vector3 c, Vector3 b, float e) { return (1 - e) * (1 - e) * a + 2 * (1 - e) * e * c + e * e * b; }
    protected static float EaseInOut(float x) { x = Mathf.Clamp01(x); return x < 0.5f ? 4 * x * x * x : 1 - Mathf.Pow(-2 * x + 2, 3) / 2; }
    protected static Vector3 Flat(Vector3 v) { return new Vector3(v.x, 0, v.z); }

    // ───────────────────────────── 자리 표시 (Scene 창)
    void OnDrawGizmos()
    {
        if (Application.isPlaying) return;
        var root = transform.Find(SpotsName);
        if (!root) return;
        foreach (Transform c in root)
        {
            bool last = c.name == LastSpotName;
            Gizmos.color = last ? new Color(1f, 0.5f, 0.3f, 0.9f) : new Color(shardColor.r, shardColor.g, shardColor.b, 0.9f);
            Gizmos.DrawSphere(c.position, last ? 0.8f : 0.55f);
            Gizmos.DrawLine(c.position, c.position + Vector3.up * 6f);
            foreach (Transform cc in c) { Gizmos.color = new Color(1f, 0.8f, 0.4f, 0.8f); Gizmos.DrawWireSphere(cc.position, 0.5f); Gizmos.DrawLine(c.position, cc.position); }
        }
    }

#if UNITY_EDITOR
    [UnityEditor.MenuItem("Tools/별말씀/살천스럽다/빛 조각 자리 놓기")]
    static void EditorPlaceSpots()
    {
        var w = FindAnyObjectByType<WordSpace>();
        if (!w) { UnityEditor.EditorUtility.DisplayDialog("빛 조각", "이 씬에 단어 공간(WordSpace)이 없어요.", "확인"); return; }
        var type = TypeFor(w.word);
        if (type == null) { UnityEditor.EditorUtility.DisplayDialog("빛 조각", "'" + w.word + "' 빛 조각 스크립트가 아직 없어요. 그 단어의 빛 조각 패키지를 먼저 가져와 주세요.", "확인"); return; }

        var comp = (SalcheonShardsBase)FindAnyObjectByType(type, FindObjectsInactive.Include);
        if (!comp)
        {
            var go = new GameObject("빛 조각 모으기 (설정)");
            UnityEditor.Undo.RegisterCreatedObjectUndo(go, "빛 조각 설정");
            var space = w.transform.Find("공간 (소품·조명 등 여기에)");
            go.transform.SetParent(space ? space : w.transform, false);
            go.transform.localPosition = Vector3.zero; go.transform.localRotation = Quaternion.identity; go.transform.localScale = Vector3.one;
            comp = (SalcheonShardsBase)go.AddComponent(type);
            comp.ApplyDefaults();
        }
        comp.ws = w;
        comp.ec = w.experienceCamera;

        var old = comp.transform.Find(SpotsName);
        if (old && !UnityEditor.EditorUtility.DisplayDialog("빛 조각", "이미 놓은 자리가 있어요. 새로 자동 배치할까요? (Ctrl+Z로 되돌리기 가능)", "새로 놓기", "취소")) return;
        if (old) UnityEditor.Undo.DestroyObjectImmediate(old.gameObject);

        // 높이를 재려고 땅 같은 것에 잠깐 충돌체를 붙였다 뗌
        var temp = new List<Collider>();
        foreach (var root in w.gameObject.scene.GetRootGameObjects())
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>())
            {
                if (!mf.sharedMesh || !mf.sharedMesh.isReadable || mf.GetComponent<Collider>()) continue;
                var r = mf.GetComponent<Renderer>();
                if (!r) continue;
                temp.Add(mf.gameObject.AddComponent<MeshCollider>());
            }
        Physics.SyncTransforms();
        try
        {
            Transform st = comp.ec ? (comp.ec.startPoint ? comp.ec.startPoint : comp.ec.transform) : w.transform;
            comp.startPos = st.position;
            comp.area = comp.MoveArea();
            Vector3 last;
            var spots = comp.AutoSpots(comp.shardCount - 1, out last, false);
            var rootT = new GameObject(SpotsName).transform;
            UnityEditor.Undo.RegisterCreatedObjectUndo(rootT.gameObject, "빛 조각 자리");
            rootT.SetParent(comp.transform, false);
            for (int i = 0; i < spots.Count; i++)
            {
                var c = new GameObject("조각 " + (i + 1)).transform;
                c.SetParent(rootT, false); c.position = spots[i];
            }
            var lt = new GameObject(LastSpotName).transform;
            lt.SetParent(rootT, false); lt.position = last;
            comp.EditorExtraMarkers(lt, comp.startPos);
        }
        finally { foreach (var c in temp) if (c) DestroyImmediate(c); }
        UnityEditor.Selection.activeObject = comp.transform.Find(SpotsName).gameObject;
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(w.gameObject.scene);
        Debug.Log("[빛 조각] 자리를 놓았어요. Scene 창에서 '빛 조각 자리' 아래 점들을 옮겨 보세요. (Ctrl+S로 저장)");
    }
#endif
}

[System.AttributeUsage(System.AttributeTargets.Class)]
public class SalcheonShardsWordAttribute : System.Attribute
{
    public readonly string word;
    public SalcheonShardsWordAttribute(string word) { this.word = word; }
}

// 조각 모양을 만드는 작은 도구
public static class SalcheonMeshKit
{
    static readonly List<Vector3> V = new List<Vector3>();
    static readonly List<int> T = new List<int>();

    public static void Begin() { V.Clear(); T.Clear(); }

    public static Mesh End(string name, bool flat)
    {
        var m = new Mesh { name = name };
        if (flat)
        {
            var fv = new List<Vector3>(); var ft = new List<int>();
            for (int i = 0; i < T.Count; i++) { fv.Add(V[T[i]]); ft.Add(i); }
            m.SetVertices(fv); m.SetTriangles(ft, 0);
        }
        else { m.SetVertices(new List<Vector3>(V)); m.SetTriangles(new List<int>(T), 0); }
        m.RecalculateNormals(); m.RecalculateBounds();
        return m;
    }

    // 앞면이 바깥(out)을 향하게 자동으로 감음
    public static void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 outDir)
    {
        if (Vector3.Dot(Vector3.Cross(b - a, c - a), outDir) < 0) { var x = b; b = c; c = x; }
        int i = V.Count; V.Add(a); V.Add(b); V.Add(c); T.Add(i); T.Add(i + 1); T.Add(i + 2);
    }

    public static void Ellipsoid(Vector3 c, Vector3 r, Quaternion q, int seg)
    {
        int rings = Mathf.Max(3, seg / 2);
        var grid = new Vector3[rings + 1, seg + 1];
        for (int j = 0; j <= rings; j++)
            for (int k = 0; k <= seg; k++)
            {
                float lat = Mathf.Lerp(-Mathf.PI / 2, Mathf.PI / 2, (float)j / rings), lon = k * Mathf.PI * 2f / seg;
                Vector3 u = new Vector3(Mathf.Cos(lat) * Mathf.Cos(lon), Mathf.Sin(lat), Mathf.Cos(lat) * Mathf.Sin(lon));
                grid[j, k] = c + q * Vector3.Scale(u, r);
            }
        for (int j = 0; j < rings; j++)
            for (int k = 0; k < seg; k++)
            {
                Vector3 a = grid[j, k], b = grid[j, k + 1], cc = grid[j + 1, k], d = grid[j + 1, k + 1];
                Vector3 mid = (a + b + cc + d) * 0.25f - c;
                if ((cc - a).sqrMagnitude > 1e-10f) Tri(a, cc, b, mid);
                if ((d - b).sqrMagnitude > 1e-10f) Tri(b, cc, d, mid);
            }
    }

    // 얼음 결정 (위아래로 뾰족, 높이 약 1.8)
    public static Mesh Crystal()
    {
        Begin();
        Vector3 top = new Vector3(0, 1f, 0), bot = new Vector3(0, -0.8f, 0);
        var ring = new Vector3[6];
        for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3f; ring[i] = new Vector3(Mathf.Cos(a) * 0.38f, 0.1f * (i % 2), Mathf.Sin(a) * 0.38f); }
        for (int i = 0; i < 6; i++)
        {
            Vector3 a = ring[i], b = ring[(i + 1) % 6];
            Vector3 o = (a + b) * 0.5f;
            Tri(top, a, b, o + Vector3.up * 0.3f);
            Tri(bot, a, b, o - Vector3.up * 0.3f);
        }
        return End("빛 조각 (결정)", true);
    }
}

// 소리 파일이 없어도 되게, 코드로 만드는 짧은 소리들
public static class SalcheonSounds
{
    public const int Rate = 22050;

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
        return Make("차임", d);
    }

    public static AudioClip Arpeggio(float baseFreq)
    {
        float[] mul = { 1f, 1.189f, 1.498f, 2f, 2.378f };
        int n = (int)(Rate * 4f);
        var d = new float[n];
        for (int k = 0; k < mul.Length; k++)
        {
            int off = (int)(Rate * k * 0.22f);
            float f = baseFreq * mul[k];
            for (int i = 0; i + off < n; i++)
            {
                float t = (float)i / Rate;
                float env = Mathf.Min(1f, t * 150f) * Mathf.Exp(-t * 1.6f);
                d[i + off] += (Mathf.Sin(2 * Mathf.PI * f * t) + 0.3f * Mathf.Sin(2 * Mathf.PI * f * 2f * t)) * env * 0.16f;
            }
        }
        return Make("다 모음", d);
    }

    // 걸러진 잡음 (바람·물·바스락)  lowpass: 0~1 (작을수록 낮게 웅웅)
    public static AudioClip Noise(string name, float len, float lowpass, float attack, float decay, bool loop, int seed)
    {
        int n = (int)(Rate * len);
        var d = new float[n];
        var r = new System.Random(seed);
        float lp = 0f, b = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / Rate;
            float w = (float)r.NextDouble() * 2f - 1f;
            lp += (w - lp) * lowpass;
            b = Mathf.Clamp(b + w * 0.02f, -1f, 1f) * 0.998f;
            float env = loop ? (0.6f + 0.4f * Mathf.Sin(2 * Mathf.PI * t / len * 2f)) : Mathf.Min(1f, t / Mathf.Max(attack, 1e-3f)) * Mathf.Exp(-t * decay);
            d[i] = (lp * 0.8f + b * 0.6f) * env;
        }
        if (loop)
        {
            int f = Rate / 4;
            for (int i = 0; i < f; i++) { float k = (float)i / f; d[i] = d[i] * k + d[n - f + i] * (1f - k); }
            System.Array.Resize(ref d, n - f);
        }
        return Make(name, d);
    }

    public static AudioClip Make(string name, float[] d)
    {
        var c = AudioClip.Create(name, d.Length, 1, Rate, false);
        c.SetData(d, 0);
        return c;
    }
}
