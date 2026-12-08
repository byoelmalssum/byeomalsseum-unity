using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using UnityEngine;

// [살천스럽다] MediaPipe 몸 인식 결과 받기
//  MediaPipe~/실행.bat 으로 켠 파이썬 프로그램이 보내는 신호(127.0.0.1:5065)를 받음
//  · Connected: 1초 안에 신호가 왔는지 (안 켜져 있으면 false → 키보드로 진행)
//  · Strokes:   지금까지 헤친 횟수 (두 팔 모았다가 벌리기)
//  · Guard:     팔로 얼굴을 가리고 있는지
public static class SalcheonPose
{
    [Serializable] class Msg { public int seen; public int guard; public int strokes; public float spread; }

    public static int Port = 5065;
    public static bool Seen, Guard;
    public static int Strokes;
    public static float Spread;

    static UdpClient udp;
    static Thread thread;
    static volatile string latest;
    static volatile bool fresh;
    static float lastTime = -10f;
    static int polledFrame = -1;

    public static void Begin()
    {
        if (thread != null) return;
        try { udp = new UdpClient(Port); }
        catch (Exception e) { Debug.LogWarning("[살천 몸 인식] " + Port + "번 포트를 열 수 없어요: " + e.Message); return; }
        thread = new Thread(Loop) { IsBackground = true, Name = "살천 몸 인식" };
        thread.Start();
        Application.quitting += End;
        Debug.Log("[살천 몸 인식] 신호 기다리는 중 (포트 " + Port + ")");
    }

    public static void End()
    {
        Application.quitting -= End;
        try { if (udp != null) udp.Close(); } catch { }
        udp = null; thread = null; lastTime = -10f;
    }

    static void Loop()
    {
        var ep = new IPEndPoint(IPAddress.Any, 0);
        var u = udp;
        while (u != null && udp == u)
        {
            try { latest = System.Text.Encoding.UTF8.GetString(u.Receive(ref ep)); fresh = true; }
            catch { break; }
        }
    }

    public static bool Connected { get { Poll(); return Time.unscaledTime - lastTime < 1f; } }

    public static void Poll()
    {
        if (polledFrame == Time.frameCount) return;
        polledFrame = Time.frameCount;
        if (!fresh) return;
        fresh = false;
        try
        {
            var m = JsonUtility.FromJson<Msg>(latest);
            Seen = m.seen == 1; Guard = m.guard == 1; Strokes = m.strokes; Spread = m.spread;
            lastTime = Time.unscaledTime;
        }
        catch { }
    }
}
