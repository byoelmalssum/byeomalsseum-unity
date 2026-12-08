using System.Diagnostics;
using System.IO;
using UnityEngine;
using Mediapipe;
using Mediapipe.Tasks.Core;
using Mediapipe.Tasks.Vision.Core;
using Mediapipe.Tasks.Vision.HandLandmarker;
using Debug = UnityEngine.Debug;

// [퍼르퍼르] 손 인식 — 웹캠 + MediaPipe Hand Landmarker (별우주 HandTracker와 같은 플러그인·모델 사용)
//  · Begin() 하면 웹캠을 켜고 손을 찾기 시작, End() 하면 끔
//  · Connected : 웹캠이 켜져 있고 인식기가 돌아가는 중
//  · Seen      : 지금 손이 보임
//  · Palm      : 손바닥 위치 (화면 기준 0~1, 거울처럼 — 손을 오른쪽으로 하면 오른쪽, 위가 1)
//  · Wave      : 부채질 세기 (손을 좌우로 흔드는 빠르기, 화면 너비/초)
//  · Move      : 손 움직임 빠르기 (가만히 있으면 0에 가까움)
//  · Open/Fist : 손바닥을 폈는지 / 주먹을 쥐었는지
//  웹캠이나 모델이 없으면 꺼진 채로 있음 → Problem에 이유, 키보드로 진행
//  모델: Assets/StreamingAssets/hand_landmarker.bytes (별우주에서 이미 쓰는 파일)
public static class PeureuHand
{
    public static bool Seen, Open, Fist;
    public static Vector2 Palm = new Vector2(0.5f, 0.5f);
    public static float Wave, Move;
    public static string Problem = "";

    static PeureuHandRunner runner;

    public static void Begin()
    {
        if (runner) return;
        Problem = "";
        Seen = Open = Fist = false; Wave = Move = 0f;
        var go = new GameObject("[실행 중] 퍼르퍼르 손 인식");
        runner = go.AddComponent<PeureuHandRunner>();
    }

    public static void End()
    {
        if (runner) UnityEngine.Object.Destroy(runner.gameObject);
        runner = null;
        Seen = Open = Fist = false; Wave = Move = 0f;
    }

    public static bool Connected { get { return runner && runner.Working; } }
    public static WebCamTexture CameraTexture { get { return runner ? runner.Cam : null; } }
}

public class PeureuHandRunner : MonoBehaviour
{
    public const string ModelFile = "hand_landmarker.bytes";

    [Tooltip("부채질 세기를 부드럽게 (초)")] public float waveSmooth = 0.35f;
    [Tooltip("주먹을 이만큼 연속 프레임 쥐어야 인정")] public int fistFrames = 4;

    public WebCamTexture Cam;
    public bool Working { get { return landmarker != null && Cam != null && Cam.isPlaying && Time.unscaledTime - lastResult < 1.5f; } }

    HandLandmarker landmarker;
    HandLandmarkerResult result;
    Texture2D frame;
    Color32[] raw, flipped;
    readonly Stopwatch clock = Stopwatch.StartNew();
    long lastTs = -1;
    float lastResult = -10f;
    bool ready;

    Vector2 prevPalm; float prevT = -1f;
    int fistCount, openCount;
    readonly Vector2[] p = new Vector2[21];

    void Start()
    {
        string path = Path.Combine(Application.streamingAssetsPath, ModelFile);
        if (!File.Exists(path)) { Fail("손 인식 모델이 없어요 (StreamingAssets/" + ModelFile + ")"); return; }
        try
        {
            var options = new HandLandmarkerOptions(
                new BaseOptions(BaseOptions.Delegate.CPU, modelAssetBuffer: File.ReadAllBytes(path)),
                runningMode: RunningMode.VIDEO, numHands: 1);
            landmarker = HandLandmarker.CreateFromOptions(options);
        }
        catch (System.Exception e) { Fail("손 인식기를 켤 수 없어요: " + e.Message); return; }

        var devices = WebCamTexture.devices;
        if (devices.Length == 0) { Fail("웹캠이 없어요"); return; }
        Cam = new WebCamTexture(devices[0].name, 640, 480, 30);
        Cam.Play();
        result = HandLandmarkerResult.Alloc(1);
        ready = true;
        Debug.Log("[퍼르퍼르 손 인식] 웹캠 '" + devices[0].name + "' 켜짐");
    }

    void Fail(string why)
    {
        PeureuHand.Problem = why;
        Debug.LogWarning("[퍼르퍼르 손 인식] " + why + " → 키보드로 진행");
        enabled = false;
    }

    void Update()
    {
        if (!ready || Cam == null || !Cam.isPlaying || !Cam.didUpdateThisFrame) return;
        int w = Cam.width, h = Cam.height;
        if (w < 64 || h < 64) return; // 아직 켜지는 중
        if (frame == null || frame.width != w || frame.height != h)
        {
            if (frame) Destroy(frame);
            frame = new Texture2D(w, h, TextureFormat.RGBA32, false);
            raw = new Color32[w * h]; flipped = new Color32[w * h];
        }

        // Unity는 아래 줄부터 → MediaPipe는 위 줄부터
        Cam.GetPixels32(raw);
        for (int y = 0; y < h; y++) System.Array.Copy(raw, (h - 1 - y) * w, flipped, y * w, w);
        frame.SetPixels32(flipped);

        long ts = clock.ElapsedMilliseconds;
        if (ts <= lastTs) ts = lastTs + 1;
        lastTs = ts;

        bool found = false;
        try
        {
            using (var image = new Mediapipe.Image(ImageFormat.Types.Format.Srgba, frame))
            {
                found = landmarker.TryDetectForVideo(image, ts, null, ref result)
                        && result.handLandmarks != null && result.handLandmarks.Count > 0;
                if (found)
                {
                    var lm = result.handLandmarks[0].landmarks;
                    for (int i = 0; i < 21 && i < lm.Count; i++) p[i] = new Vector2(lm[i].x, lm[i].y);
                }
            }
        }
        catch (System.Exception e) { Debug.LogWarning("[퍼르퍼르 손 인식] " + e.Message); found = false; }

        lastResult = Time.unscaledTime;
        float now = Time.unscaledTime;
        float k = 1f - Mathf.Exp(-Time.unscaledDeltaTime / Mathf.Max(0.05f, waveSmooth));

        if (!found)
        {
            PeureuHand.Seen = false; PeureuHand.Open = false;
            PeureuHand.Wave = Mathf.Lerp(PeureuHand.Wave, 0f, k);
            PeureuHand.Move = Mathf.Lerp(PeureuHand.Move, 0f, k);
            fistCount = 0; openCount++;
            if (openCount > 6) PeureuHand.Fist = false;
            prevT = -1f;
            return;
        }

        // 손바닥 중앙 = 손목(0) + 손가락 뿌리(5, 9, 13, 17) 평균. 거울처럼 좌우 뒤집고, 위가 1
        Vector2 c = (p[0] + p[5] + p[9] + p[13] + p[17]) / 5f;
        Vector2 palm = new Vector2(1f - c.x, 1f - c.y);
        PeureuHand.Palm = PeureuHand.Seen ? Vector2.Lerp(PeureuHand.Palm, palm, 0.6f) : palm;
        PeureuHand.Seen = true;

        if (prevT > 0f && now > prevT)
        {
            float dt = now - prevT;
            Vector2 v = (palm - prevPalm) / dt;
            PeureuHand.Wave = Mathf.Lerp(PeureuHand.Wave, Mathf.Abs(v.x), k);
            PeureuHand.Move = Mathf.Lerp(PeureuHand.Move, v.magnitude, k);
        }
        prevPalm = palm; prevT = now;

        // 손가락 끝이 둘째 마디보다 손목에 가까우면 접힘 (별우주 StarGrab과 같은 기준)
        int folded = 0;
        int[] tips = { 8, 12, 16, 20 }, pips = { 6, 10, 14, 18 };
        for (int i = 0; i < 4; i++) if (Vector2.Distance(p[tips[i]], p[0]) < Vector2.Distance(p[pips[i]], p[0])) folded++;
        PeureuHand.Open = folded <= 1;
        if (folded >= 3) { fistCount++; openCount = 0; } else { openCount++; fistCount = 0; }
        if (!PeureuHand.Fist && fistCount >= fistFrames) PeureuHand.Fist = true;
        if (PeureuHand.Fist && openCount >= 2) PeureuHand.Fist = false;
    }

    void OnDestroy()
    {
        if (Cam != null) { Cam.Stop(); Destroy(Cam); }
        landmarker?.Close();
        landmarker = null;
        if (frame) Destroy(frame);
    }
}
