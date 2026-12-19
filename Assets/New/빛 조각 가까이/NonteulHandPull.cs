// =====================================================================
//  NonteulHandPull.cs — 웹캠 + MediaPipe로 "풀 뽑기" 손동작 알아채기
//
//  · 팀원이 넣은 MediaPipe Unity Plugin(Packages/com.github.homuler.mediapipe)을 써요.
//  · 주먹을 쥔 채로 손을 위(또는 아래)로 쑥 움직이면 "풀 한 번 뽑음"으로 쳐요.
//  · 화면 왼쪽 손 / 오른쪽 손을 따로 세어서, "양손 번갈아"를 알 수 있어요.
//  · 웹캠은 마지막 빛 조각 근처에 갔을 때만 켜져요 (평소엔 꺼져 있어서 가벼워요).
//  · 카메라가 없을 때 시험용: Q = 왼손 뽑기, E = 오른손 뽑기
//
//  「공간」에 붙이기만 하면 돼요. (모델 파일은 에디터에서 자동으로 찾아요)
// =====================================================================
using System;
using System.Collections.Generic;
using UnityEngine;
using Byeolmalsseum;
using Mediapipe.Tasks.Core;
using Mediapipe.Tasks.Vision.HandLandmarker;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class NonteulHandPull : MonoBehaviour
{
    [Header("웹캠")]
    [Tooltip("몇 번째 웹캠을 쓸지 (0 = 첫 번째)")] public int cameraIndex = 0;
    public int camWidth = 640, camHeight = 480;

    [Header("손 인식 모델 (비워 두면 에디터에서 자동으로 찾아요)")]
    [Tooltip("Packages/com.github.homuler.mediapipe/PackageResources/MediaPipe/hand_landmarker.bytes")]
    public TextAsset handModel;

    [Header("풀 뽑기 판정")]
    [Tooltip("주먹 쥔 채 손이 위아래로 이만큼 움직이면 뽑은 걸로 (화면 높이 비율, 0.12 = 12%)")]
    [Range(0.04f, 0.4f)] public float pullDistance = 0.12f;
    [Tooltip("접힌 손가락이 몇 개 이상이면 주먹으로 볼지 (4개 중)")] [Range(2, 4)] public int foldedFingers = 3;

    [Header("확인용")]
    [Tooltip("화면 구석에 카메라 화면과 손 상태 보여 주기")] public bool showPreview = true;
    [Tooltip("키보드 시험: Q = 왼손 뽑기, E = 오른손 뽑기")] public bool testKeys = true;
    [Tooltip("카메라 화면 너비 (화면 너비 대비, 0.16 = 16%)")] [Range(0.08f, 0.35f)] public float previewWidth = 0.16f;
    [Tooltip("카메라 화면 둘레 판의 진하기 (0 = 안 보임, 1 = 꽉 막힘) — 배경이 비쳐 보이게")] [Range(0f, 1f)] public float panelAlpha = 0.45f;

    /// <summary>풀을 한 번 뽑을 때마다: 0 = 화면 왼쪽 손, 1 = 화면 오른쪽 손</summary>
    public static event Action<int> Pulled;
    public static NonteulHandPull Instance { get; private set; }

    // 빛 조각 쪽에서 켜고 끄기
    public bool Listening { get; private set; }
    public void Listen(bool on)
    {
        if (Listening == on) return;
        Listening = on;
        if (on) StartCamera(); else StopCamera();
    }

    WebCamTexture cam;
    HandLandmarker landmarker;
    Mediapipe.Unity.Experimental.TextureFramePool pool;
    HandLandmarkerResult result;
    long lastTs; bool qWas, eWas;
    string status = "";

    class SideState { public bool fist; public float startY; public bool armed = true; public bool seen; public float y; }
    readonly SideState[] sides = { new SideState(), new SideState() };

    void Awake() { Instance = this; }
    void OnDestroy() { StopCamera(); if (Instance == this) Instance = null; }

#if UNITY_EDITOR
    void Reset() { FindModel(); }
    void OnValidate() { if (handModel == null) FindModel(); }
    void FindModel()
    {
        handModel = AssetDatabase.LoadAssetAtPath<TextAsset>("Packages/com.github.homuler.mediapipe/PackageResources/MediaPipe/hand_landmarker.bytes");
        if (handModel == null)
            foreach (var g in AssetDatabase.FindAssets("hand_landmarker"))
            {
                var p = AssetDatabase.GUIDToAssetPath(g);
                if (p.EndsWith("hand_landmarker.bytes")) { handModel = AssetDatabase.LoadAssetAtPath<TextAsset>(p); break; }
            }
    }
#endif

    void StartCamera()
    {
#if UNITY_EDITOR
        if (handModel == null) FindModel();
#endif
        try
        {
            if (handModel == null) { status = "손 모델(hand_landmarker.bytes)을 못 찾았어요"; Debug.LogWarning("[풀 뽑기] " + status); return; }
            var devices = WebCamTexture.devices;
            if (devices.Length == 0) { status = "웹캠이 없어요 (Q/E로 시험)"; Debug.LogWarning("[풀 뽑기] " + status); return; }
            int idx = Mathf.Clamp(cameraIndex, 0, devices.Length - 1);
            cam = new WebCamTexture(devices[idx].name, camWidth, camHeight, 30);
            cam.Play();

            var options = new HandLandmarkerOptions(
                new BaseOptions(BaseOptions.Delegate.CPU, modelAssetBuffer: handModel.bytes),
                runningMode: Mediapipe.Tasks.Vision.Core.RunningMode.VIDEO,
                numHands: 2, minHandDetectionConfidence: 0.5f, minHandPresenceConfidence: 0.5f, minTrackingConfidence: 0.5f);
            landmarker = HandLandmarker.CreateFromOptions(options);
            result = HandLandmarkerResult.Alloc(2);
            status = "손을 찾는 중…";
            Debug.Log("[풀 뽑기] 웹캠 켜짐: " + devices[idx].name);
        }
        catch (Exception e)
        {
            status = "MediaPipe 시작 실패 (Q/E로 시험)";
            Debug.LogError("[풀 뽑기] MediaPipe를 시작하지 못했어요: " + e.Message);
            StopCamera();
        }
    }

    void StopCamera()
    {
        if (cam != null) { if (cam.isPlaying) cam.Stop(); Destroy(cam); cam = null; }
        (landmarker as IDisposable)?.Dispose(); landmarker = null;
        (pool as IDisposable)?.Dispose(); pool = null;
        foreach (var s in sides) { s.fist = false; s.armed = true; s.seen = false; }
    }

    void Update()
    {
        if (!Listening) return;
        if (testKeys)
        {
            bool q = BmInput.Held(BmKey.Q), e = BmInput.Held(BmKey.E);   // 프로젝트 공용 입력 — 눌린 순간만
            if (q && !qWas) Fire(0);
            if (e && !eWas) Fire(1);
            qWas = q; eWas = e;
        }
        if (cam == null || landmarker == null || !cam.isPlaying || !cam.didUpdateThisFrame || cam.width < 32) return;

        try
        {
            if (pool == null) pool = new Mediapipe.Unity.Experimental.TextureFramePool(cam.width, cam.height, TextureFormat.RGBA32, 4);
            if (!pool.TryGetTextureFrame(out var frame)) return;
            frame.ReadTextureOnCPU(cam, false, true);
            var image = frame.BuildCPUImage();
            frame.Release();

            long ts = (long)(Time.realtimeSinceStartupAsDouble * 1000.0);
            if (ts <= lastTs) ts = lastTs + 1;
            lastTs = ts;
            bool ok = landmarker.TryDetectForVideo(image, ts, null, ref result);
            (image as IDisposable)?.Dispose();
            Analyze(ok);
        }
        catch (Exception e)
        {
            status = "손 인식 오류 (Q/E로 시험)";
            Debug.LogError("[풀 뽑기] " + e.Message);
            StopCamera();
        }
    }

    void Analyze(bool ok)
    {
        sides[0].seen = sides[1].seen = false;
        var hands = ok ? result.handLandmarks : null;
        if (hands != null)
            foreach (var h in hands)
            {
                var lm = h.landmarks;
                if (lm == null || lm.Count < 21) continue;
                int side = lm[0].x < 0.5f ? 0 : 1;
                var s = sides[side]; s.seen = true;
                // 손가락 끝이 손목에 가까우면(가운데 마디보다) 접힌 걸로
                int folded = 0;
                int[] tips = { 8, 12, 16, 20 }, pips = { 6, 10, 14, 18 };
                for (int k = 0; k < 4; k++) if (D(lm[tips[k]], lm[0]) < D(lm[pips[k]], lm[0])) folded++;
                bool fist = folded >= foldedFingers;
                float y = lm[0].y; s.y = y;
                if (fist && !s.fist) s.startY = y;                    // 막 주먹을 쥠
                if (!fist) s.armed = true;                            // 손을 펴면 다음 뽑기 준비
                if (fist && s.armed && Mathf.Abs(y - s.startY) > pullDistance) { s.armed = false; Fire(side); }
                s.fist = fist;
            }
        foreach (var s in sides) if (!s.seen) { s.fist = false; s.armed = true; }
        int n = hands != null ? hands.Count : 0;
        status = n == 0 ? "두 손이 카메라에 보이게 해 주세요" : ("손 " + n + "개 · 왼쪽 " + (sides[0].seen ? (sides[0].fist ? "주먹" : "폄") : "-") + " · 오른쪽 " + (sides[1].seen ? (sides[1].fist ? "주먹" : "폄") : "-"));
    }

    static float D(Mediapipe.Tasks.Components.Containers.NormalizedLandmark a, Mediapipe.Tasks.Components.Containers.NormalizedLandmark b)
    { float dx = a.x - b.x, dy = a.y - b.y; return Mathf.Sqrt(dx * dx + dy * dy); }

    void Fire(int side) { Pulled?.Invoke(side); }

    GUIStyle tip; Texture2D panel;
    void OnGUI()
    {
        if (!Listening || !showPreview) return;
        // 다른 단어 공간(살천스럽다)과 같은 크기·모양: 오른쪽 아래 어두운 판 + 4:3 카메라 화면 + 아래 안내 글
        float w = Screen.width * previewWidth, h = w * 0.75f, pad = w * 0.025f;
        float textH = Screen.height * 0.045f;
        float x = Screen.width - w - Screen.width * 0.017f, y = Screen.height - h - textH - Screen.height * 0.05f;
        var c = GUI.color;
        if (panelAlpha > 0.001f)
        {
            if (panel == null) { panel = new Texture2D(1, 1); panel.SetPixel(0, 0, new Color(0.05f, 0.07f, 0.1f, 1f)); panel.Apply(); }
            GUI.color = new Color(1f, 1f, 1f, panelAlpha);
            var pr = new Rect(x - pad, y - pad, w + pad * 2, h + textH + pad * 2);
            GUI.DrawTexture(pr, panel);
            GUI.color = c;
        }
        if (cam != null && cam.isPlaying) GUI.DrawTexture(new Rect(x + w, y, -w, h), cam);   // 거울처럼 좌우 뒤집어 보여 줘요
        else { GUI.color = new Color(0.2f, 0.2f, 0.2f, 1f); GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture); GUI.color = c; }
        if (tip == null)
        {
            var font = Resources.Load<Font>("Fonts/Pretendard-SemiBold");
            if (font == null) font = Font.CreateDynamicFontFromOSFont("Malgun Gothic", 32);
            tip = new GUIStyle(GUI.skin.label) { font = font, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            tip.normal.textColor = Color.white;
        }
        tip.fontSize = Mathf.RoundToInt(Screen.height * 0.019f);
        // 글씨는 항상 흰색 (유니티 기본 글씨색이 검정으로 나오는 경우가 있어서 모든 상태를 흰색으로 고정)
        tip.normal.textColor = tip.hover.textColor = tip.active.textColor = tip.focused.textColor = Color.white;
        var cc = GUI.contentColor; var gc = GUI.color;
        GUI.contentColor = Color.white; GUI.color = Color.white;
        GUI.Label(new Rect(x, y + h, w, textH), status, tip);
        GUI.contentColor = cc; GUI.color = gc;
    }
}
