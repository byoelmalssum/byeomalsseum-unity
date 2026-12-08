using System;
using System.Diagnostics;
using System.Threading;
using UnityEngine;
using Debug = UnityEngine.Debug;

// [살천스럽다] 몸 인식 — 웹캠 + MediaPipe 를 Unity 안에서 바로 (따로 실행할 것 없음)
//  · Begin() 하면 웹캠을 켜고 몸을 찾기 시작, End() 하면 끔
//  · Connected: 웹캠이 켜져 있고 인식기가 돌아가는 중
//  · Seen:      지금 화면에 어깨·팔이 보임
//  · Strokes:   지금까지 헤친 횟수 (두 팔 앞으로 모았다가 → 옆으로 활짝)
//  · Guard:     팔로 얼굴을 가리고 있음
//  웹캠이 없거나 Windows가 아니면 그냥 꺼진 채로 있음 → 키보드로 진행
public static class SalcheonPose
{
    public static bool Seen, Guard;
    public static int Strokes;
    public static float Spread;
    public static string Problem = "";

    static SalcheonPoseRunner runner;

    public static void Begin()
    {
        if (runner) return;
        var go = new GameObject("[실행 중] 살천 몸 인식");
        runner = go.AddComponent<SalcheonPoseRunner>();
    }

    public static void End()
    {
        if (runner) UnityEngine.Object.Destroy(runner.gameObject);
        runner = null;
    }

    public static bool Connected { get { return runner && runner.Working; } }
    public static WebCamTexture CameraTexture { get { return runner ? runner.Cam : null; } }

    // 손목 사이가 어깨너비의 몇 배인지로 '모음'/'벌림'을 판단
    public const float CloseSpread = 1.1f, OpenSpread = 2.1f;
}

public class SalcheonPoseRunner : MonoBehaviour
{
    public WebCamTexture Cam;
    public bool Working { get { return detector != null && Cam != null && Cam.isPlaying && Time.unscaledTime - lastResult < 1.5f; } }

    SalcheonMediaPipe detector;
    Thread thread;
    readonly AutoResetEvent wake = new AutoResetEvent(false);
    volatile bool quit, busy;
    volatile string error;
    float lastResult = -10f;
    Color32[] pixels;
    byte[] rgb;
    int fw, fh;
    readonly Stopwatch clock = Stopwatch.StartNew();
    long lastTs = -1;

    // 결과 (다른 스레드에서 씀)
    readonly object gate = new object();
    bool rSeen, rGuard, closed, fresh;
    int rStrokes;
    float rSpread;
    readonly float[] xs = new float[33], ys = new float[33], vis = new float[33];

    void Start()
    {
        var model = Resources.Load<TextAsset>("살천 몸 인식/pose_landmarker_lite");
        if (!model) { Fail("몸 인식 모델이 없어요 (Resources/살천 몸 인식/pose_landmarker_lite.bytes)"); return; }
        try { detector = new SalcheonMediaPipe(model.bytes); }
        catch (Exception e) { Fail("몸 인식기를 켤 수 없어요: " + e.Message); return; }

        var devices = WebCamTexture.devices;
        if (devices.Length == 0) { Fail("웹캠이 없어요"); return; }
        Cam = new WebCamTexture(devices[0].name, 640, 480, 30);
        Cam.Play();

        thread = new Thread(Loop) { IsBackground = true, Name = "살천 몸 인식" };
        thread.Start();
        Debug.Log("[살천 몸 인식] 웹캠 '" + devices[0].name + "' 켜짐");
    }

    void Fail(string why)
    {
        SalcheonPose.Problem = why;
        Debug.LogWarning("[살천 몸 인식] " + why + " → 키보드로 진행");
        enabled = false;
    }

    void Update()
    {
        if (error != null) { Debug.LogWarning("[살천 몸 인식] " + error); error = null; }

        lock (gate)
        {
            if (fresh)
            {
                fresh = false;
                lastResult = Time.unscaledTime;
                SalcheonPose.Seen = rSeen; SalcheonPose.Guard = rGuard; SalcheonPose.Strokes = rStrokes; SalcheonPose.Spread = rSpread;
            }
        }

        if (Cam == null || !Cam.isPlaying || !Cam.didUpdateThisFrame || busy) return;
        int w = Cam.width, h = Cam.height;
        if (w < 64 || h < 64) return; // 아직 켜지는 중
        if (pixels == null || pixels.Length != w * h) { pixels = new Color32[w * h]; rgb = new byte[w * h * 3]; }
        Cam.GetPixels32(pixels);
        // Unity는 아래 줄부터 → 위 줄부터로 뒤집어서 RGB로
        for (int y = 0; y < h; y++)
        {
            int src = (h - 1 - y) * w, dst = y * w * 3;
            for (int x = 0; x < w; x++)
            {
                var c = pixels[src + x];
                rgb[dst++] = c.r; rgb[dst++] = c.g; rgb[dst++] = c.b;
            }
        }
        fw = w; fh = h;
        busy = true;
        wake.Set();
    }

    void Loop()
    {
        while (!quit)
        {
            wake.WaitOne();
            if (quit) break;
            try { Process(); }
            catch (Exception e) { error = e.Message; Thread.Sleep(500); }
            busy = false;
        }
    }

    void Process()
    {
        long ts = clock.ElapsedMilliseconds;
        if (ts <= lastTs) ts = lastTs + 1;
        lastTs = ts;
        bool found = detector.Detect(rgb, fw, fh, ts, xs, ys, vis);

        bool seen = false, guard = false; float spread = 0f;
        if (found && vis[11] > 0.5f && vis[12] > 0.5f)
        {
            seen = true;
            float sw = Mathf.Max(1e-3f, Dist(11, 12));            // 어깨너비
            float sy = (ys[11] + ys[12]) * 0.5f;                     // 어깨 높이 (아래로 갈수록 커짐)
            spread = Mathf.Abs(xs[15] - xs[16]) / sw;
            bool nearL = Dist(15, 0) < 0.95f * sw, nearR = Dist(16, 0) < 0.95f * sw;
            bool upL = ys[15] < sy + 0.1f * sw, upR = ys[16] < sy + 0.1f * sw;
            guard = (nearL && nearR) || (upL && upR && spread < 0.9f);
            bool armsUp = ys[15] < sy + 1.4f * sw && ys[16] < sy + 1.4f * sw;
            lock (gate)
            {
                if (!guard && armsUp && spread < SalcheonPose.CloseSpread) closed = true;
                else if (closed && armsUp && spread > SalcheonPose.OpenSpread) { rStrokes++; closed = false; }
            }
        }
        lock (gate) { rSeen = seen; rGuard = guard; rSpread = spread; fresh = true; }
    }

    float Dist(int a, int b) { float dx = xs[a] - xs[b], dy = ys[a] - ys[b]; return Mathf.Sqrt(dx * dx + dy * dy); }

    void OnDestroy()
    {
        quit = true;
        wake.Set();
        if (thread != null) thread.Join(1000);
        if (Cam != null) { Cam.Stop(); Destroy(Cam); }
        if (detector != null) detector.Dispose();
        detector = null;
    }
}
