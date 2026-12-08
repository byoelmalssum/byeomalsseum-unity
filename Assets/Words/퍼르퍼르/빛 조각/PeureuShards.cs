using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// [퍼르퍼르] 빛 조각 — 꽃잎
//  · 조각: 바람에 하늘거리는 빛나는 꽃잎
//  · 마지막 조각 (MediaPipe 손 인식): 가볍게 바람에 날리고 떨리는 꽃잎
//    ① 부르기  : 높이 떠 있는 꽃잎을 손바닥으로 '살살' 부채질해서 내 쪽으로 불러옴 (세게 흔들면 날아가 버림)
//    ② 받기    : 손바닥을 펴고 '가만히' 받치면 꽃잎이 팔랑팔랑 내려앉음 (흔들리면 다시 날아오름)
//    ③ 잡기    : 손 위에서 퍼르르 떨고 있을 때 살며시 주먹을 쥐면 얻음
//  웹캠이 없으면 키보드로: F 톡톡(부채질) → G 꾹(손바닥) → Space(잡기)
[PeureuShardsWord("퍼르퍼르")]
public class PeureuShards : PeureuShardsBase
{
    [Header("걷기")]
    [Tooltip("퍼르퍼르 공간에서 걷는 빠르기 (m/초). 체험 카메라 기본은 3")] public float walkSpeed = 6f;
    [Tooltip("Shift를 누르면 몇 배")] public float runMultiplier = 2f;

    [Header("마지막 조각: 손 인식 (MediaPipe)")]
    [Tooltip("켜면 웹캠으로 손을 인식. 웹캠이 없으면 키보드로")] public bool useHand = true;
    [Tooltip("마지막 조각 동안 오른쪽 아래에 내 모습(웹캠) 보여 주기")] public bool showCamera = true;
    [Tooltip("이 거리(m) 안으로 오면 손으로 하는 체험 시작 (그동안 걸어서 움직이지 않음)")] public float callRadius = 12f;
    [Tooltip("마지막 조각이 떠 있는 높이 (m)")] public float floatHeight = 5f;

    [Header("① 부르기: 살살 부채질")]
    [Tooltip("이 세기부터 '살살' (화면 너비/초)")] public float gentleMin = 0.25f;
    [Tooltip("이 세기까지 '살살'")] public float gentleMax = 1.4f;
    [Tooltip("이 세기 넘으면 '너무 셈' → 날아감")] public float strongWave = 2.0f;
    [Tooltip("살살 부채질했을 때 다 불러오는 데 걸리는 시간 (초)")] public float callSeconds = 6f;
    [Tooltip("세게 흔들면 1초에 이만큼 도로 밀려남 (0~1)")] public float blowBack = 0.35f;

    [Header("② 받기 · ③ 잡기")]
    [Tooltip("손 움직임이 이보다 느리면 '가만히'")] public float stillMove = 0.18f;
    [Tooltip("가만히 받치면 내려앉기까지 (초)")] public float landSeconds = 2.2f;
    [Tooltip("손바닥 위치가 화면 앞쪽 몇 m인지")] public float palmDepth = 1.6f;

    // 이 공간에서만 걷는 속도를 올림 (씬·공용 코드는 그대로, 다른 공간엔 영향 없음)
    protected override void Start()
    {
        base.Start();
        if (ec) { ec.moveSpeed = walkSpeed; ec.fastMultiplier = runMultiplier; }
    }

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
        if (s.last && step >= Step.받기)
        {
            // 손 가까이: 작게 하늘거림. 손 위에선 퍼르르 떨림
            float tr = step == Step.떨림 ? 1f : 0.35f;
            s.core.localPosition = new Vector3(Mathf.Sin(t * 23f) * 0.012f, Mathf.Sin(t * 31f + 1f) * 0.01f, 0f) * tr * 2f;
            s.core.localRotation = Quaternion.Euler(Mathf.Sin(t * 37f) * 14f * tr + 10f, t * 40f, Mathf.Sin(t * 29f + 2f) * 12f * tr);
            return;
        }
        float k = s.last && step == Step.부르기 ? 1f + 2.5f * blowFx : 1f;
        s.core.localPosition = new Vector3(Mathf.Sin(t * 0.9f + s.phase) * 0.3f, Mathf.Sin(t * 2f + s.phase) * 0.3f, Mathf.Cos(t * 0.8f + s.phase) * 0.3f) * k;
        s.core.localRotation = Quaternion.Euler(Mathf.Sin(t * 4.3f * k + s.phase) * 30f, t * 70f * k + s.phase * 50f, Mathf.Cos(t * 3.7f * k + s.phase) * 25f);
    }

    protected override string IntroMessage { get { return "바람 부는 언덕 곳곳에 빛 조각이 날리고 있어요"; } }
    // 가운데 흰 글씨 대신 아래 안내 창에서 모두 보여 줌
    protected override string FinalMessage { get { return ""; } }
    protected override float ChimeBase { get { return 1046.5f; } }

    // ───────────────────────────── 마지막 조각 상태
    enum Step { 기다림, 부르기, 받기, 떨림, 끝 }
    Step step = Step.기다림;
    Vector3 highPos, anchor;
    float call, land, blowFx, msgAt, lostAt, nextPuff;
    bool wasHand;
    ParticleSystem petals;
    AudioClip flutter, puff;
    readonly List<float> taps = new List<float>();

    protected override void OnResourcesReady()
    {
        flutter = PeureuSounds.Noise("퍼르르", 0.5f, 0.35f, 0.02f, 7f, false, 41);
        puff = PeureuSounds.Noise("살랑", 0.9f, 0.25f, 0.1f, 2f, false, 17);
    }

    protected override IEnumerator FinalChallenge(Shard last)
    {
        finalCollectable = false;
        step = Step.기다림; call = 0f; land = 0f;
        highPos = last.t.position + Vector3.up * floatHeight;
        MakePetals(last.t);
        if (useHand) PeureuHand.Begin();
        if (showCamera) MakePreview();
        MakeGuide();
        yield break;
    }

    // ───────────────────────────── 입력 (손 + 키보드 둘 다 받음)
    bool HandOn { get { return useHand && PeureuHand.Connected; } }

    float WaveNow()
    {
        float kb = 0f;
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        if (k != null && k.fKey.wasPressedThisFrame) taps.Add(Time.time);
#endif
        taps.RemoveAll(x => Time.time - x > 1.5f);
        kb = taps.Count / 1.5f * 0.35f; // 1초에 1.5~4번 톡톡 = 살살, 6번 넘으면 셈
        float hand = HandOn && PeureuHand.Seen ? PeureuHand.Wave : 0f;
        return Mathf.Max(kb, hand);
    }

    bool KeyPalm()
    {
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current; return k != null && k.gKey.isPressed;
#else
        return false;
#endif
    }

    bool KeyGrab()
    {
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current; return k != null && k.spaceKey.wasPressedThisFrame;
#else
        return false;
#endif
    }

    Vector3 PalmWorld(Transform cam)
    {
        var c = cam.GetComponent<Camera>();
        if (!c) c = Camera.main;
        Vector2 v = HandOn && PeureuHand.Seen && !KeyPalm() ? PeureuHand.Palm : new Vector2(0.5f, 0.38f);
        v.x = Mathf.Clamp(v.x, 0.1f, 0.9f); v.y = Mathf.Clamp(v.y, 0.12f, 0.88f);
        return c ? c.ViewportToWorldPoint(new Vector3(v.x, v.y, palmDepth)) : cam.position + cam.forward * palmDepth;
    }

    void Say(string s, float sec, float gap)
    {
        if (Time.time < msgAt) return;
        tipText = s.Replace("\n", " "); tipUntil = Time.time + sec; // 가운데 흰 글씨 대신 안내 창 안에 짧게
        msgAt = Time.time + gap;
    }

    // ───────────────────────────── 매 프레임
    protected override void FinalUpdate(Transform cam)
    {
        if (Paused || lastShard == null || step == Step.끝) return;
        float dt = Time.deltaTime, t = Time.time;
        var sh = lastShard.t;
        bool hand = HandOn;

        if (useHand && hand != wasHand)
        {
            wasHand = hand;
            Debug.Log("[퍼르퍼르 손 인식] " + (hand ? "연결됨" : "끊김"));
            if (step != Step.기다림) msgAt = 0f;
        }

        switch (step)
        {
            case Step.기다림:
            {
                sh.position = Vector3.Lerp(sh.position, highPos + Vector3.up * Mathf.Sin(t * 0.7f) * 0.4f, 1f - Mathf.Exp(-1.2f * dt));
                if (Flat(sh.position - cam.position).magnitude < callRadius)
                {
                    step = Step.부르기; anchor = cam.position; msgAt = 0f;
                }
                break;
            }

            case Step.부르기:
            {
                float w = WaveNow();
                Vector3 fwd = Flat(cam.forward).normalized;
                if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
                Vector3 front = cam.position + fwd * 2.6f + Vector3.up * 0.45f;

                if (w >= strongWave)
                {
                    call = Mathf.Max(0f, call - blowBack * dt);
                    blowFx = Mathf.MoveTowards(blowFx, 1f, dt * 4f);
                    if (t > nextPuff) { Play(flutter, 0.8f, Random.Range(1.1f, 1.35f)); nextPuff = t + 0.5f; shake = Random.insideUnitSphere * 0.04f; }
                    Say("앗, 너무 세요! 꽃잎이 날아가요\n살살~ 부드럽게", 1.6f, 2.2f);
                }
                else if (w >= gentleMin)
                {
                    float rate = w <= gentleMax ? 1f : 0.45f;
                    call = Mathf.Min(1f, call + rate * dt / Mathf.Max(0.5f, callSeconds));
                    blowFx = Mathf.MoveTowards(blowFx, 0.25f, dt * 2f);
                    if (t > nextPuff) { Play(puff, 0.5f, Random.Range(0.85f, 1.1f)); nextPuff = t + Random.Range(0.6f, 1f); }
                }
                else
                {
                    call = Mathf.Max(0f, call - 0.04f * dt);
                    blowFx = Mathf.MoveTowards(blowFx, 0f, dt * 2f);
                    if (call < 0.05f) Say(hand ? (PeureuHand.Seen ? "손바닥을 좌우로 살살 흔들어 보세요" : "손을 웹캠에 보여 주세요") : "F를 톡톡 살살 눌러 보세요", 2.5f, 6f);
                }

                float e = EaseInOut(call);
                Vector3 mid = (highPos + front) * 0.5f + Vector3.up * 1.5f;
                Vector3 target = Bezier(highPos, mid, front, e)
                               + new Vector3(Mathf.Sin(t * 1.3f), Mathf.Sin(t * 2.1f) * 0.5f, Mathf.Cos(t * 1.1f)) * (0.6f * (1f - e) + blowFx * 1.2f);
                sh.position = Vector3.Lerp(sh.position, target, 1f - Mathf.Exp(-2.5f * dt));

                if (call >= 1f)
                {
                    step = Step.받기; land = 0f; msgAt = 0f;
                    Play(collectClip, 0.4f, 1.5f);
                    Say("꽃잎이 내려와요!", 2f, 2f);
                }
                break;
            }

            case Step.받기:
            {
                Vector3 palm = PalmWorld(cam);
                Vector3 hover = cam.position + cam.forward * 2.2f + cam.up * 0.55f;
                bool keyPalm = KeyPalm();
                bool seen = keyPalm || (hand && PeureuHand.Seen);
                bool open = keyPalm || (hand && PeureuHand.Open);
                float move = keyPalm ? 0f : PeureuHand.Move;

                if (seen && open && move < stillMove) land = Mathf.Min(1f, land + dt / Mathf.Max(0.3f, landSeconds));
                else if (seen && move > stillMove * 3f)
                {
                    land = Mathf.Max(0f, land - 0.8f * dt);
                    if (land > 0.15f) Say("흔들리면 날아가요… 가만히!", 1.4f, 2.4f);
                }
                else land = Mathf.Max(0f, land - 0.25f * dt);

                if (!seen && t > msgAt) Say(hand ? "손바닥을 펴서 웹캠에 보여 주세요" : "G를 꾹 누르고 있어요", 2.5f, 4f);

                float e = EaseInOut(land);
                // 낙엽처럼 좌우로 팔랑이며 내려옴
                Vector3 sway = (cam.right * Mathf.Sin(t * 2.3f) * 0.3f + Vector3.up * Mathf.Abs(Mathf.Sin(t * 2.3f)) * 0.08f) * (1f - e);
                Vector3 target = Vector3.Lerp(hover, palm + cam.up * 0.12f, e) + sway;
                sh.position = Vector3.Lerp(sh.position, target, 1f - Mathf.Exp(-4f * dt));

                if (land >= 1f)
                {
                    step = Step.떨림; lostAt = -1f; msgAt = 0f;
                    Play(flutter, 0.9f, 1.4f);
                    Say("손 위에 내려앉았어요!", 2f, 2f);
                }
                break;
            }

            case Step.떨림:
            {
                Vector3 palm = PalmWorld(cam);
                sh.position = Vector3.Lerp(sh.position, palm + cam.up * 0.12f, 1f - Mathf.Exp(-10f * dt));
                if (t > nextPuff) { Play(flutter, 0.35f, Random.Range(1.3f, 1.6f)); nextPuff = t + Random.Range(0.8f, 1.5f); }

                bool keyPalm = KeyPalm();
                bool grab = KeyGrab() || (hand && PeureuHand.Seen && PeureuHand.Fist);
                if (grab)
                {
                    step = Step.끝;
                    sh.position = cam.position + cam.forward * 0.8f;
                    finalCollectable = true; // 다음 프레임에 흡수됨
                    break;
                }

                bool lost = !keyPalm && (!hand || !PeureuHand.Seen);
                if (lost) { if (lostAt < 0f) lostAt = t; } else lostAt = -1f;
                bool shaken = !keyPalm && hand && PeureuHand.Seen && PeureuHand.Move > stillMove * 4f;
                if (shaken || (lostAt > 0f && t - lostAt > 0.8f))
                {
                    step = Step.받기; land = 0.45f; msgAt = 0f;
                    Play(flutter, 0.8f, 1.2f);
                    Say("앗, 꽃잎이 날아올랐어요!\n다시 가만히 받쳐 주세요", 2.5f, 3f);
                }
                break;
            }
        }

        UpdatePreview(cam);
        UpdateGuide();
    }

    // 손으로 하는 동안은 걸어서 움직이지 않음 (둘러보기만)
    protected override void FinalLateUpdate(Transform cam)
    {
        if (step == Step.부르기 || step == Step.받기 || step == Step.떨림) cam.position = anchor;
    }

    protected override void OnFinalCollected()
    {
        step = Step.끝;
        PeureuHand.End();
        if (preview) Destroy(preview);
        if (guide) Destroy(guide);
        if (petals) petals.Stop(true, ParticleSystemStopBehavior.StopEmitting);
    }

    void OnDestroy()
    {
        PeureuHand.End();
    }

    // ───────────────────────────── 오른쪽 아래: 내 모습 + 바람 세기
    GameObject preview;
    RawImage camImage, cursor;
    Text camText;
    RectTransform gauge, needle;

    void MakePreview()
    {
        preview = new GameObject("[실행 중] 내 손", typeof(Canvas), typeof(CanvasScaler));
        preview.transform.SetParent(transform, false);
        var cv = preview.GetComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 95;
        var sc = preview.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 0.5f;

        // 손바닥 자리 표시 (받기·잡기 때)
        cursor = NewRaw("손바닥", preview.transform, radialTex, new Color(1f, 0.85f, 0.95f, 0.55f));
        var cr = cursor.rectTransform; cr.anchorMin = cr.anchorMax = Vector2.zero; cr.pivot = new Vector2(0.5f, 0.5f); cr.sizeDelta = new Vector2(150, 150);
        cursor.gameObject.SetActive(false);

        var frame = NewImage("테두리", preview.transform, new Color(0.04f, 0.03f, 0.08f, 0.72f)).rectTransform;
        frame.anchorMin = frame.anchorMax = frame.pivot = new Vector2(1f, 0f);
        frame.anchoredPosition = new Vector2(-28, 28); frame.sizeDelta = new Vector2(336, 336);

        camImage = NewRaw("웹캠", frame, null, Color.white);
        var img = camImage.rectTransform;
        img.anchorMin = img.anchorMax = img.pivot = new Vector2(0.5f, 1f);
        img.anchoredPosition = new Vector2(0, -8); img.sizeDelta = new Vector2(320, 240);
        camImage.uvRect = new Rect(1, 0, -1, 1); // 거울처럼

        // 바람 세기 막대: 회색 바탕 + 분홍 '살살' 구간 + 빨간 '너무 셈' 구간 + 바늘
        gauge = NewImage("바람 세기", frame, new Color(1f, 1f, 1f, 0.15f)).rectTransform;
        gauge.anchorMin = gauge.anchorMax = gauge.pivot = new Vector2(0.5f, 0f);
        gauge.anchoredPosition = new Vector2(0, 52); gauge.sizeDelta = new Vector2(300, 14);
        float max = strongWave * 1.3f;
        Band(gauge, gentleMin / max, gentleMax / max, new Color(1f, 0.7f, 0.85f, 0.9f));
        Band(gauge, strongWave / max, 1f, new Color(1f, 0.4f, 0.45f, 0.7f));
        needle = NewImage("바늘", gauge, Color.white).rectTransform;
        needle.anchorMin = needle.anchorMax = new Vector2(0f, 0.5f); needle.pivot = new Vector2(0.5f, 0.5f); needle.sizeDelta = new Vector2(6, 26);

        var tx = new GameObject("상태", typeof(RectTransform), typeof(Text)).GetComponent<RectTransform>();
        tx.SetParent(frame, false);
        tx.anchorMin = tx.anchorMax = tx.pivot = new Vector2(0.5f, 0f);
        tx.anchoredPosition = new Vector2(0, 8); tx.sizeDelta = new Vector2(330, 40);
        camText = tx.GetComponent<Text>();
        var font = Resources.Load<Font>("Fonts/Pretendard-SemiBold");
        camText.font = font ? font : Font.CreateDynamicFontFromOSFont("Malgun Gothic", 24);
        camText.fontSize = 21; camText.alignment = TextAnchor.MiddleCenter; camText.color = Color.white; camText.raycastTarget = false;
        camText.text = "손 인식 준비 중…";
    }

    static Image NewImage(string name, Transform parent, Color c)
    {
        var i = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        i.transform.SetParent(parent, false); i.color = c; i.raycastTarget = false;
        return i;
    }

    static RawImage NewRaw(string name, Transform parent, Texture tex, Color c)
    {
        var i = new GameObject(name, typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
        i.transform.SetParent(parent, false); i.texture = tex; i.color = c; i.raycastTarget = false;
        return i;
    }

    static void Band(RectTransform parent, float a, float b, Color c)
    {
        var r = NewImage("구간", parent, c).rectTransform;
        r.anchorMin = new Vector2(Mathf.Clamp01(a), 0f); r.anchorMax = new Vector2(Mathf.Clamp01(b), 1f);
        r.offsetMin = r.offsetMax = Vector2.zero;
    }

    void UpdatePreview(Transform cam)
    {
        if (!preview) return;
        bool hand = HandOn;
        var tex = PeureuHand.CameraTexture;
        camImage.texture = tex;
        camImage.color = tex ? Color.white : new Color(1, 1, 1, 0.1f);

        bool calling = step == Step.부르기;
        gauge.gameObject.SetActive(calling);
        if (calling) needle.anchorMin = needle.anchorMax = new Vector2(Mathf.Clamp01(WaveNowCached / (strongWave * 1.3f)), 0.5f);

        if (PeureuHand.Problem != "") camText.text = "키보드로 진행해요 (" + PeureuHand.Problem + ")";
        else if (!hand) camText.text = useHand ? "손 인식 준비 중…" : "키보드로 진행해요";
        else if (!PeureuHand.Seen) camText.text = "손을 웹캠에 보여 주세요";
        else if (step == Step.기다림) camText.text = "꽃잎 가까이 가 보세요";
        else if (calling) camText.text = WaveNowCached >= strongWave ? "너무 세요!" : WaveNowCached >= gentleMin ? "살랑살랑~ 좋아요" : "살살 부채질";
        else if (step == Step.받기) camText.text = PeureuHand.Open ? (PeureuHand.Move < stillMove ? "가만히… 내려앉는 중" : "조금 더 가만히") : "손바닥을 펴 주세요";
        else if (step == Step.떨림) camText.text = "살며시 주먹 쥐기!";

        // 손바닥 자리 표시
        bool showCursor = (step == Step.받기 || step == Step.떨림) && ((hand && PeureuHand.Seen) || KeyPalm());
        cursor.gameObject.SetActive(showCursor);
        if (showCursor)
        {
            var c = cam.GetComponent<Camera>(); if (!c) c = Camera.main;
            Vector3 sp = c ? c.WorldToScreenPoint(PalmWorld(cam)) : new Vector3(Screen.width * 0.5f, Screen.height * 0.4f, 1f);
            var canvasRt = (RectTransform)preview.transform;
            Vector2 local;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRt, sp, null, out local);
            cursor.rectTransform.anchoredPosition = local + canvasRt.rect.size * 0.5f;
            cursor.color = new Color(1f, 0.85f, 0.95f, step == Step.떨림 ? 0.75f : 0.45f);
        }
    }

    // ───────────────────────────── 아래쪽: 지금 할 동작 안내 (단계 · 동작 설명 · 진행 막대)
    GameObject guide;
    Text guideTitle, guideBody, guideBarLabel, guideTip;
    string tipText = ""; float tipUntil;
    RectTransform guideBar, guideFill;

    void MakeGuide()
    {
        guide = new GameObject("[실행 중] 동작 안내", typeof(Canvas), typeof(CanvasScaler));
        guide.transform.SetParent(transform, false);
        var cv = guide.GetComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 94;
        var sc = guide.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 0.5f;
        var font = Resources.Load<Font>("Fonts/Pretendard-SemiBold");
        if (!font) font = Font.CreateDynamicFontFromOSFont("Malgun Gothic", 28);

        var panel = NewImage("판", guide.transform, new Color(0.04f, 0.03f, 0.09f, 0.72f)).rectTransform;
        panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0.5f, 0f); // 화면 아래 가운데 (꽃잎·손이 보이는 가운데를 가리지 않게)
        panel.anchoredPosition = new Vector2(-120, 28); panel.sizeDelta = new Vector2(1000, 226);
        var stripe = NewImage("띠", panel, new Color(1f, 0.72f, 0.86f, 0.95f)).rectTransform;
        stripe.anchorMin = new Vector2(0f, 1f); stripe.anchorMax = new Vector2(1f, 1f); stripe.pivot = new Vector2(0.5f, 1f);
        stripe.sizeDelta = new Vector2(0, 5); stripe.anchoredPosition = Vector2.zero;

        guideTitle = GuideText(panel, font, 34, new Vector2(0, -18), new Vector2(940, 46), new Color(1f, 0.86f, 0.93f));
        guideBody = GuideText(panel, font, 25, new Vector2(0, -66), new Vector2(940, 80), Color.white);
        guideBody.lineSpacing = 1.1f;
        // 짧은 알림 (너무 세요! / 가만히! 등) — 분홍 글씨
        guideTip = GuideText(panel, font, 24, new Vector2(0, -146), new Vector2(940, 32), new Color(1f, 0.62f, 0.72f));
        guideTip.gameObject.SetActive(false);

        guideBar = NewImage("진행 막대", panel, new Color(1f, 1f, 1f, 0.15f)).rectTransform;
        guideBar.anchorMin = guideBar.anchorMax = new Vector2(0.5f, 0f); guideBar.pivot = new Vector2(0.5f, 0f);
        guideBar.anchoredPosition = new Vector2(110, 22); guideBar.sizeDelta = new Vector2(620, 16);
        guideFill = NewImage("채움", guideBar, new Color(1f, 0.72f, 0.86f, 1f)).rectTransform;
        guideFill.anchorMin = Vector2.zero; guideFill.anchorMax = new Vector2(0f, 1f); guideFill.pivot = new Vector2(0f, 0.5f);
        guideFill.offsetMin = guideFill.offsetMax = Vector2.zero;
        guideBarLabel = GuideText(panel, font, 21, new Vector2(-330, -183), new Vector2(240, 30), new Color(1f, 1f, 1f, 0.8f));
        guideBarLabel.alignment = TextAnchor.MiddleRight;
        UpdateGuide();
    }

    static Text GuideText(Transform parent, Font font, int size, Vector2 pos, Vector2 box, Color c)
    {
        var t = new GameObject("글", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        t.transform.SetParent(parent, false);
        var r = t.rectTransform; r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 1f);
        r.anchoredPosition = pos; r.sizeDelta = box;
        t.font = font; t.fontSize = size; t.color = c; t.alignment = TextAnchor.MiddleCenter;
        t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow; t.raycastTarget = false;
        return t;
    }

    void UpdateGuide()
    {
        if (!guide) return;
        bool hand = HandOn;
        string title = "", body = "", bar = ""; float prog = -1f;
        switch (step)
        {
            case Step.기다림:
                title = "마지막 꽃잎이 바람을 타고 높이 떠올랐어요";
                body = "가까이 가 보세요";
                break;
            case Step.부르기:
                title = "① 살살 부채질해서 꽃잎 부르기";
                body = hand ? "손바닥을 펴서 카메라 쪽으로 들고, 좌우로 천천히 흔들어요\n1초에 한두 번 왕복 · 너무 빨리 흔들면 꽃잎이 날아가요"
                            : "F 키를 톡, 톡 천천히 눌러요 (1초에 두세 번)\n너무 빨리 누르면 꽃잎이 날아가요";
                bar = "꽃잎이 오는 중"; prog = call;
                break;
            case Step.받기:
                title = "② 손바닥으로 꽃잎 받기";
                body = hand ? "손바닥을 위로 펴고 화면 가운데 아래쪽에 두세요\n움직이지 말고 2초 동안 가만히 있으면 꽃잎이 내려앉아요"
                            : "G 키를 꾹 누르고 있어요\n떼지 말고 2초 동안 기다리면 꽃잎이 내려앉아요";
                bar = "내려앉는 중"; prog = land;
                break;
            case Step.떨림:
                title = "③ 살며시 주먹 쥐어 잡기";
                body = hand ? "꽃잎이 손 위에서 퍼르르 떨고 있어요\n손가락을 천천히 오므려 주먹을 꼭 쥐세요 (손을 크게 움직이면 날아가요)"
                            : "꽃잎이 손 위에서 퍼르르 떨고 있어요\nSpace 키를 눌러 잡아요";
                break;
            default:
                guide.SetActive(false); return;
        }
        guideTitle.text = title; guideBody.text = body;
        bool tip = Time.time < tipUntil && !string.IsNullOrEmpty(tipText);
        guideTip.gameObject.SetActive(tip);
        if (tip) guideTip.text = tipText;
        bool showBar = prog >= 0f;
        guideBar.gameObject.SetActive(showBar); guideBarLabel.gameObject.SetActive(showBar);
        if (showBar) { guideFill.anchorMax = new Vector2(Mathf.Clamp01(prog), 1f); guideBarLabel.text = bar; }
    }

    float waveCache; int waveFrame = -1;
    float WaveNowCached
    {
        get
        {
            if (waveFrame != Time.frameCount) { waveFrame = Time.frameCount; waveCache = Mathf.Max(taps.Count / 1.5f * 0.35f, HandOn && PeureuHand.Seen ? PeureuHand.Wave : 0f); }
            return waveCache;
        }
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
