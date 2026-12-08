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

    [Header("마지막 조각: 몸으로 헤치기 (MediaPipe)")]
    [Tooltip("켜면 웹캠으로 몸 동작을 인식해서 눈보라를 뚫음. 웹캠이 없으면 그냥 키보드로")] public bool usePose = true;
    [Tooltip("마지막 조각 동안 오른쪽 아래에 내 모습(웹캠) 보여 주기")] public bool showCamera = true;
    [Tooltip("한 번 헤칠 때 나아가는 거리 (m)")] public float strokeDistance = 4.5f;
    [Tooltip("눈보라가 밀어내는 힘 전체 배율 (1 = 원래, 작을수록 덜 밀림)")] [Range(0f, 1.5f)] public float pushScale = 0.35f;
    [Tooltip("팔로 얼굴을 가리면 돌풍을 이만큼 막음 (0~1)")] [Range(0f, 1f)] public float guardBlock = 0.85f;
    [Tooltip("몸 인식 중엔 눈보라 안에서 키보드로 앞으로 못 감 (몸으로만)")] public bool poseOnlyInStorm = true;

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
    int lastStrokes = -1;
    float strokeLeft, poseMsgAt;
    bool hasPrev, storyShown, wasPose;
    Vector3 prevCam;
    AudioClip swoosh;

    protected override void OnResourcesReady()
    {
        wind = gameObject.AddComponent<AudioSource>(); wind.playOnAwake = false; wind.loop = true; wind.spatialBlend = 0f; wind.volume = 0f;
        wind.clip = SalcheonSounds.Noise("눈보라", 4f, 0.08f, 0f, 0f, true, 5);
        swoosh = SalcheonSounds.Noise("헤치기", 0.5f, 0.3f, 0.03f, 6f, false, 9);
        foreach (var v in FindObjectsByType<Volume>(FindObjectsSortMode.None))
            if (v.name.Contains("돌풍")) { gustVolume = v; break; }
    }

    protected override IEnumerator FinalChallenge(Shard last)
    {
        gustNext = Time.time + 2f;
        if (usePose) { SalcheonPose.Begin(); if (showCamera) MakePreview(); }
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
        float dist = Mathf.Max(d.magnitude, 0.01f);
        Vector3 away = d / dist, toward = -away;
        float close = dist < stormRadius ? 1f - Mathf.InverseLerp(collectRadius, stormRadius, dist) : 0f;
        float fx = Mathf.Clamp01(close * (0.55f + 0.45f * gustK) + (dist < stormRadius * 2f ? 0.15f : 0f));
        bool pose = usePose && SalcheonPose.Connected;
        UpdatePreview(pose);
        if (usePose && pose != wasPose)
        {
            wasPose = pose;
            Debug.Log("[살천 몸 인식] " + (pose ? "연결됨" : "끊김"));
            ShowMessage(pose ? "몸 인식 연결됨!\n두 팔을 앞으로 모았다가 활짝 벌려서 조각 쪽으로 나아가세요" : "몸 인식이 끊겼어요 (키보드로 진행)", 4f);
            poseMsgAt = t + 4f; storyShown = pose;
        }

        // 몸 인식 중: 눈보라 안에서는 키보드로 앞으로 가는 만큼 되돌림 → 몸으로만 나아감
        if (pose && poseOnlyInStorm && close > 0f && hasPrev)
        {
            Vector3 mv = cam.position - prevCam; mv.y = 0;
            float f = Vector3.Dot(mv, toward);
            if (f > 0f) cam.position -= toward * f;
        }

        // 헤치기 → 앞으로 쭉
        if (pose)
        {
            int n = SalcheonPose.Strokes;
            if (lastStrokes >= 0 && n > lastStrokes && !Paused)
            {
                strokeLeft += strokeDistance * (n - lastStrokes);
                Debug.Log("[살천 몸 인식] 헤치기 " + n);
                Play(swoosh, 0.9f, Random.Range(0.9f, 1.15f));
                shake = Random.insideUnitSphere * 0.08f;
            }
            lastStrokes = n;
        }
        if (strokeLeft > 0f && !Paused)
        {
            float step = Mathf.Min(strokeLeft, (strokeLeft * 5f + 1.5f) * Time.deltaTime);
            cam.position += toward * step;
            strokeLeft -= step;
        }

        if (close > 0f && !Paused)
        {
            bool guarded = pose && SalcheonPose.Guard;
            float push = (pushBase + gustExtra * gustK) * Mathf.Lerp(0.5f, 1.1f, close) * (guarded ? 1f - guardBlock : 1f) * pushScale;
            cam.position += away * push * Time.deltaTime;
            shake += Random.insideUnitSphere * 0.05f * (close + gustK) * (guarded ? 0.3f : 1f);

            if (pose)
            {
                if (!storyShown) { storyShown = true; ShowMessage("일어나서 두 팔을 앞으로 모았다가 활짝!\n눈보라를 헤치며 나아가세요", 4f); poseMsgAt = t + 4f; }
                else if (t > poseMsgAt && gustK > 0.3f && !guarded) { ShowMessage("돌풍이에요! 팔로 얼굴을 가리세요!", 1.2f); poseMsgAt = t + 1.6f; }
                else if (t > poseMsgAt && gustK < 0.1f && t > gustNext - 1.2f) { ShowMessage("돌풍이 와요…!", 1f); poseMsgAt = t + 1.4f; }
            }
            else if (!MessageShowing) ShowMessage("매서운 눈보라! W를 꾹 누르고, Shift로 힘껏 나아가세요", 3f);
        }
        SetFx(fx);
        prevCam = cam.position; hasPrev = true;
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
        SalcheonPose.End();
        if (preview) Destroy(preview);
        if (storm) storm.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        SetFx(0f);
        if (wind) wind.Stop();
    }

    void OnDestroy()
    {
        SalcheonPose.End();
        RenderSettings.fogDensity -= fogExtra; fogExtra = 0f;
        if (gustVolume) gustVolume.weight = 0f;
    }

    // ───────────────────────────── 오른쪽 아래 웹캠 화면
    GameObject preview;
    UnityEngine.UI.RawImage camImage;
    UnityEngine.UI.Text camText;

    void MakePreview()
    {
        preview = new GameObject("[실행 중] 내 모습", typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler));
        preview.transform.SetParent(transform, false);
        var cv = preview.GetComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 95;
        var sc = preview.GetComponent<UnityEngine.UI.CanvasScaler>(); sc.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 0.5f;

        var frame = new GameObject("테두리", typeof(RectTransform), typeof(UnityEngine.UI.Image)).GetComponent<RectTransform>();
        frame.SetParent(preview.transform, false);
        frame.anchorMin = frame.anchorMax = frame.pivot = new Vector2(1f, 0f);
        frame.anchoredPosition = new Vector2(-28, 28); frame.sizeDelta = new Vector2(336, 300);
        var fi = frame.GetComponent<UnityEngine.UI.Image>(); fi.color = new Color(0.02f, 0.03f, 0.07f, 0.7f); fi.raycastTarget = false;

        var img = new GameObject("웹캠", typeof(RectTransform), typeof(UnityEngine.UI.RawImage)).GetComponent<RectTransform>();
        img.SetParent(frame, false);
        img.anchorMin = img.anchorMax = img.pivot = new Vector2(0.5f, 1f);
        img.anchoredPosition = new Vector2(0, -8); img.sizeDelta = new Vector2(320, 240);
        camImage = img.GetComponent<UnityEngine.UI.RawImage>();
        camImage.uvRect = new Rect(1, 0, -1, 1); // 거울처럼
        camImage.raycastTarget = false;

        var tx = new GameObject("상태", typeof(RectTransform), typeof(UnityEngine.UI.Text)).GetComponent<RectTransform>();
        tx.SetParent(frame, false);
        tx.anchorMin = tx.anchorMax = tx.pivot = new Vector2(0.5f, 0f);
        tx.anchoredPosition = new Vector2(0, 8); tx.sizeDelta = new Vector2(320, 40);
        camText = tx.GetComponent<UnityEngine.UI.Text>();
        var font = Resources.Load<Font>("Fonts/Pretendard-SemiBold");
        camText.font = font ? font : Font.CreateDynamicFontFromOSFont("Malgun Gothic", 24);
        camText.fontSize = 22; camText.alignment = TextAnchor.MiddleCenter; camText.color = Color.white; camText.raycastTarget = false;
        camText.text = "몸 인식 준비 중…";
    }

    void UpdatePreview(bool pose)
    {
        if (!preview) return;
        var tex = SalcheonPose.CameraTexture;
        camImage.texture = tex;
        camImage.color = tex ? Color.white : new Color(1, 1, 1, 0.1f);
        if (SalcheonPose.Problem != "") camText.text = "키보드로 진행해요 (" + SalcheonPose.Problem + ")";
        else if (!pose) camText.text = "몸 인식 준비 중…";
        else if (!SalcheonPose.Seen) camText.text = "어깨와 두 팔이 보이게 서 주세요";
        else if (SalcheonPose.Guard) camText.text = "막는 중!";
        else camText.text = "헤친 횟수 " + SalcheonPose.Strokes;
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
