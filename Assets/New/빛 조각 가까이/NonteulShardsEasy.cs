// =====================================================================
//  NonteulShardsEasy.cs — 마지막 빛 조각: 양손 번갈아 "풀 뽑기"를 해야 얻어요
//
//  팀원의 NonteulShards(논틀밭틀 빛 조각)를 그대로 물려받고,
//  "꼬불꼬불 논두렁 길" 도전 대신 손동작 도전을 넣어요. (팀원 파일은 그대로)
//   · 마지막 조각 둘레에 풀 무더기가 생겨요.
//   · 가까이 가면 웹캠이 켜지고, 양손을 번갈아 주먹 쥐고 쑥 당기면 풀이 하나씩 뽑혀요.
//   · 다 뽑으면 빛 조각을 얻을 수 있어요.
//   · 손 인식은 NonteulHandPull(「공간」에 붙여요)이 해요. 없으면 Q/E 키로만 돼요.
// =====================================================================
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class NonteulShardsEasy : NonteulShards
{
    [Header("마지막 조각: 풀 뽑기")]
    [Tooltip("끄면 예전처럼 가까이 가면 바로 얻어요")] public bool requirePulling = true;
    [Tooltip("뽑아야 하는 풀 수")] [Range(2, 12)] public int pullsNeeded = 6;
    [Tooltip("켜면 양손을 번갈아야만 셈 (같은 손 두 번 연속은 안 셈)")] public bool alternateHands = true;
    [Tooltip("마지막 조각에서 이 거리(m) 안에 오면 풀 뽑기 시작")] public float pullZone = 6f;

    protected override string FinalMessage
    {
        get
        {
            return requirePulling ? "마지막 조각이 풀숲에 숨었어요!\n빛기둥 쪽으로 가서 풀을 뽑아 주세요"
                                  : "마지막 조각이 나타났어요!\n빛기둥을 따라가서 잡아 보세요";
        }
    }

    readonly List<Transform> tufts = new List<Transform>();
    int pulls, lastSide = -1;
    bool listening, done;
    float savedRadius;
    Material grassMat;
    AudioClip pullClip;

    protected override IEnumerator FinalChallenge(Shard last)
    {
        if (!requirePulling) { finalCollectable = true; yield break; }
        finalCollectable = false; done = false; pulls = 0; lastSide = -1;
        savedRadius = collectRadius;
        pullClip = NonteulSounds.Chime(ChimeBase * 0.75f, 0.25f);
        MakeTufts(last.t.position);
        NonteulHandPull.Pulled -= OnPulled; NonteulHandPull.Pulled += OnPulled;
        if (NonteulHandPull.Instance == null)   // 손 인식 컴포넌트를 안 붙였으면 여기서 붙여요 (에디터에선 모델도 자동으로 찾아요)
            gameObject.AddComponent<NonteulHandPull>();
        yield break;
    }

    protected override void FinalUpdate(Transform cam)
    {
        if (!requirePulling || done || lastShard == null) return;
        float d = Flat(cam.position - lastShard.t.position).magnitude;
        bool near = d < pullZone;
        if (near != listening)
        {
            listening = near;
            var hp = NonteulHandPull.Instance;
            if (hp) hp.Listen(near);
            if (near) ShowMessage(Prompt(), 4f);
        }
    }

    string Prompt()
    {
        string how = alternateHands ? "양손을 번갈아 가며" : "손으로";
        return how + " 주먹을 꼭 쥐고 쑥! 풀을 뽑아 주세요  (" + pulls + " / " + pullsNeeded + ")";
    }

    void OnPulled(int side)
    {
        if (!listening || done) return;
        if (alternateHands && side == lastSide) { ShowMessage("이번엔 다른 손으로 뽑아요!  (" + pulls + " / " + pullsNeeded + ")", 2f); return; }
        lastSide = side; pulls++;
        Play(pullClip, 0.8f, Random.Range(0.9f, 1.15f));
        // 풀 무더기 하나 쏙
        if (tufts.Count > 0)
        {
            var t = tufts[tufts.Count - 1]; tufts.RemoveAt(tufts.Count - 1);
            if (t) { Burst(t.position + Vector3.up * 0.3f, 0.4f, 18); StartCoroutine(PullOut(t)); }
        }
        if (pulls >= pullsNeeded)
        {
            done = true;
            finalCollectable = true;
            collectRadius = Mathf.Max(savedRadius, pullZone + 0.5f);   // 그 자리에서 바로 흡수
            var hp = NonteulHandPull.Instance; if (hp) hp.Listen(false);
            listening = false;
            ShowMessage("풀을 다 뽑았어요! 빛 조각이 다가와요", 3f);
        }
        else ShowMessage(Prompt(), 3f);
    }

    IEnumerator PullOut(Transform t)
    {
        Vector3 a = t.position;
        for (float x = 0; x < 0.5f; x += Time.deltaTime)
        {
            float e = x / 0.5f;
            t.position = a + Vector3.up * (e * 1.4f);
            t.localScale = Vector3.one * (1f - e);
            yield return null;
        }
        if (t) Destroy(t.gameObject);
    }

    void MakeTufts(Vector3 center)
    {
        var sh = Shader.Find("Universal Render Pipeline/Lit");
        grassMat = new Material(sh ? sh : Shader.Find("Standard")) { name = "풀 무더기 (실행 중)" };
        var green = new Color(0.32f, 0.5f, 0.18f);
        if (grassMat.HasProperty("_BaseColor")) grassMat.SetColor("_BaseColor", green); else grassMat.color = green;
        if (grassMat.HasProperty("_Smoothness")) grassMat.SetFloat("_Smoothness", 0.15f);

        Mesh tuft = TuftMesh();
        int n = Mathf.Max(pullsNeeded, 2);
        for (int i = 0; i < n; i++)
        {
            float ang = i / (float)n * Mathf.PI * 2f + 0.3f, r = 1.1f + 0.35f * (i % 2);
            float x = center.x + Mathf.Cos(ang) * r, z = center.z + Mathf.Sin(ang) * r;
            var go = new GameObject("풀 무더기 " + (i + 1));
            go.transform.SetParent(transform, true);
            go.transform.position = new Vector3(x, GroundY(x, z), z);
            go.transform.rotation = Quaternion.Euler(0, ang * Mathf.Rad2Deg * 1.7f, 0);
            go.AddComponent<MeshFilter>().sharedMesh = tuft;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = grassMat;
            tufts.Add(go.transform);
        }
    }

    // 뾰족한 풀잎 여러 장을 모은 무더기 (두께 있는 잎)
    static Mesh TuftMesh()
    {
        NonteulMeshKit.Begin();
        for (int i = 0; i < 9; i++)
        {
            float a = i * 40f, lean = 12f + (i % 3) * 9f, h = 0.55f + 0.12f * (i % 4);
            var q = Quaternion.Euler(0, a, 0) * Quaternion.Euler(lean, 0, 0);
            NonteulMeshKit.Ellipsoid(q * new Vector3(0, h * 0.5f, 0), new Vector3(0.05f, h * 0.5f, 0.018f), q, 6);
        }
        return NonteulMeshKit.End("풀 무더기", false);
    }

    protected override void OnFinalCollected()
    {
        NonteulHandPull.Pulled -= OnPulled;
        var hp = NonteulHandPull.Instance; if (hp) hp.Listen(false);
        foreach (var t in tufts) if (t) Destroy(t.gameObject);
        tufts.Clear();
    }

    void OnDisable() { NonteulHandPull.Pulled -= OnPulled; }
}
