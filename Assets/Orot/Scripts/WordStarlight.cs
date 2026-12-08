using System.Collections;
using System.Collections.Generic;
using Byeolmalsseum;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// 별빛 줍기 → (나중에 첫인상) → 행성우주 (모든 단어 공간 공용)
// 단어 공간 씬에 빈 오브젝트를 만들고 이 스크립트를 붙이면:
//  · 자모가 내려앉으면 자모마다 별빛이 하나씩 생김
//  · 가까이 걸어가면 별빛이 날아와 주워짐 → 화면 위에 "별빛 3 / 7"
//  · 다 모으면 (끝 지점이 있으면 거기까지 가면) 안내 문구 → 화면이 어두워지며
//    Next Scene(첫인상 씬)으로. 비워 두면 바로 행성우주로
//  · 첫인상 씬에서 고르기가 끝나면 PlanetJourneyLink.Go() 로 행성우주로 (어떤 단어였는지는 기억돼 있음)
public class WordStarlight : MonoBehaviour
{
    [Header("별빛")]
    public Color starlightColor = new Color(1f, .92f, .66f);
    [Tooltip("이 거리 안으로 걸어가면 주워짐 (m, 땅 위 거리)")] public float pickupRadius = 3.5f;
    [Tooltip("자모 아래쪽에서 이만큼 위에 별빛이 뜸 (m)")] public float height = 1.3f;
    [Tooltip("별빛 크기 (m)")] public float orbSize = .28f;
    [Tooltip("별빛 개수. 자모 위치 중에서 고르게 골라 놓음 (0이면 자모마다 하나)")] public int count = 5;

    [Header("끝내기")]
    [Tooltip("비워 두면 별빛을 다 모으는 순간 끝남. 넣으면 다 모은 뒤 이 오브젝트 근처까지 가야 끝남 (예: 길차다는 '세계수')")]
    public Transform finishArea;
    [Tooltip("끝 지점 반지름 (m)")] public float finishRadius = 22f;
    [TextArea] public string finishMessage = "모은 별빛을 행성으로 보내요";
    [Tooltip("문구가 뜬 뒤 다음으로 넘어가기까지 (초)")] public float finishDelay = 2.5f;
    [Tooltip("다 끝나고 넘어갈 씬 이름 (첫인상 씬). 비워 두면 바로 행성우주로")] public string nextScene = "";
    [Tooltip("다 끝났을 때 추가로 실행할 것 (선택)")] public UnityEvent onFinished;

    class Orb { public Transform t; public Vector3 home; public float phase; public bool taken; }

    readonly List<Orb> orbs = new List<Orb>();
    WordSpace ws;
    ExperienceCamera ec;
    int collected;
    bool spawned, finishing;
    Text counter, message;
    CanvasGroup messageGroup;
    Image fade;

    void Start()
    {
        ws = FindAnyObjectByType<WordSpace>();
        ec = FindAnyObjectByType<ExperienceCamera>();
        BuildUI();
    }

    void Update()
    {
        if (ws == null) return;
        if (!spawned)
        {
            if (!Landed()) return;
            Spawn();
            spawned = true;
        }

        Transform cam = ec ? ec.transform : (Camera.main ? Camera.main.transform : null);
        float t = Time.time;
        foreach (var o in orbs)
        {
            if (o.taken || o.t == null) continue;
            o.t.position = o.home + Vector3.up * Mathf.Sin(t * 1.4f + o.phase) * .15f;   // 둥실둥실
            if (cam && !finishing)
            {
                Vector3 d = o.t.position - cam.position; d.y = 0;
                if (d.magnitude < pickupRadius) StartCoroutine(Pick(o, cam));
            }
        }

        if (!finishing && orbs.Count > 0 && collected >= orbs.Count)
        {
            bool there = true;
            if (finishArea && cam)
            {
                Vector3 d = cam.position - finishArea.position; d.y = 0;
                there = d.magnitude < finishRadius;
            }
            if (there) StartCoroutine(Finish());
        }
    }

    bool Landed()
    {
        if (ec && !ec.MovementEnabled) return false;
        foreach (var p in ws.Pieces)
            if (p.visual && p.visual.parent != p.transform) return false;
        return ws.Pieces.Length > 0;
    }

    void Spawn()
    {
        var spots = new List<Bounds>();
        foreach (var p in ws.Pieces)
        {
            var r = p.visual ? p.visual.GetComponent<Renderer>() : null;
            if (r != null) spots.Add(r.bounds);
        }
        int n = count > 0 ? Mathf.Min(count, spots.Count) : spots.Count;
        for (int i = 0; i < n; i++)
        {
            // 자모들 사이에서 고르게 고름 (7개 중 5개면 0,1,3,4,6번째 자모)
            int idx = n == 1 ? 0 : Mathf.RoundToInt(i * (spots.Count - 1) / (float)(n - 1));
            Bounds b = spots[idx];
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "별빛";
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(transform, true);
            go.transform.position = new Vector3(b.center.x, b.min.y + height, b.center.z);
            go.transform.localScale = Vector3.one * orbSize;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = PlanetLight.OrbMaterial(starlightColor);
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.color = starlightColor; l.range = 4f; l.intensity = 1.5f; l.shadows = LightShadows.None;
            orbs.Add(new Orb { t = go.transform, home = go.transform.position, phase = Random.value * 6.28f });
        }
        UpdateCounter();
        // 어떤 길로 영수증·행성우주에 가더라도 이 단어 행성이 밝혀지게 미리 기록
        PlanetJourney.SetPending(ws.word, 1);
    }

    IEnumerator Pick(Orb o, Transform cam)
    {
        o.taken = true;
        var tr = o.t.gameObject.AddComponent<TrailRenderer>();
        tr.time = .35f; tr.startWidth = orbSize * .6f; tr.endWidth = 0;
        tr.sharedMaterial = PlanetLight.TrailMaterial();
        tr.startColor = starlightColor; tr.endColor = new Color(starlightColor.r, starlightColor.g, starlightColor.b, 0);
        Vector3 from = o.t.position;
        for (float t = 0; t < .6f; t += Time.deltaTime)
        {
            float e = Mathf.SmoothStep(0, 1, t / .6f);
            Vector3 to = cam.position + cam.forward * .8f - cam.up * .3f;
            o.t.position = Vector3.Lerp(from, to, e) + Vector3.up * Mathf.Sin(e * Mathf.PI) * .6f;
            o.t.localScale = Vector3.one * orbSize * (1 - e * .8f);
            yield return null;
        }
        Destroy(o.t.gameObject);
        collected++;
        UpdateCounter();
        PlanetJourney.SetPending(ws.word, collected);
        StartCoroutine(Pulse());
    }

    IEnumerator Finish()
    {
        finishing = true;
        if (ec) { ec.MovementEnabled = false; ec.MouseLookEnabled = false; }   // 끝나는 동안 멈춤

        message.text = finishMessage;
        for (float t = 0; t < .5f; t += Time.deltaTime) { messageGroup.alpha = t / .5f; yield return null; }
        messageGroup.alpha = 1;
        yield return new WaitForSeconds(finishDelay);
        for (float t = 0; t < .5f; t += Time.deltaTime) { messageGroup.alpha = 1 - t / .5f; yield return null; }
        counter.gameObject.SetActive(false);

        PlanetJourney.SetPending(ws.word, collected);
        onFinished?.Invoke();
        fade.gameObject.SetActive(true);
        for (float t = 0; t < 1.2f; t += Time.deltaTime) { fade.color = new Color(0, 0, 0, t / 1.2f); yield return null; }
        fade.color = Color.black;
        if (!string.IsNullOrEmpty(nextScene))
        {
            if (Application.CanStreamedLevelBeLoaded(nextScene)) UnityEngine.SceneManagement.SceneManager.LoadScene(nextScene);
            else { Debug.LogError($"'{nextScene}' 씬을 찾을 수 없어요. Build Profiles의 Scene List에 넣었는지, 이름이 맞는지 확인하세요."); PlanetJourney.GoToPlanets(); }
        }
        else PlanetJourney.GoToPlanets();
    }

    // 공간 스크립트에서 직접 끝내고 싶을 때 (별빛을 다 못 모아도)
    public void FinishNow() { if (!finishing) StartCoroutine(Finish()); }

    // ───────────────────────────── 화면 표시
    void BuildUI()
    {
        var cv = new GameObject("[별말씀] 별빛 표시", typeof(Canvas), typeof(CanvasScaler));
        cv.transform.SetParent(transform, false);
        var c = cv.GetComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 400;
        var sc = cv.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080);
        Font f = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "맑은 고딕", "Apple SD Gothic Neo", "Arial" }, 40);

        counter = MakeText(cv.transform, f, 38, TextAnchor.UpperRight, new Vector2(1, 1), new Vector2(-60, -50), new Vector2(500, 80));
        counter.color = starlightColor;
        counter.text = "";

        var mgo = new GameObject("안내", typeof(RectTransform), typeof(CanvasGroup));
        mgo.transform.SetParent(cv.transform, false);
        var mrt = (RectTransform)mgo.transform;
        mrt.anchorMin = mrt.anchorMax = new Vector2(.5f, .22f); mrt.sizeDelta = new Vector2(1200, 120);
        messageGroup = mgo.GetComponent<CanvasGroup>(); messageGroup.alpha = 0;
        message = MakeText(mgo.transform, f, 44, TextAnchor.MiddleCenter, new Vector2(.5f, .5f), Vector2.zero, new Vector2(1200, 120));
        message.color = new Color(1f, .97f, .88f);

        fade = new GameObject("어두워짐", typeof(Image)).GetComponent<Image>();
        fade.transform.SetParent(cv.transform, false);
        var fr = fade.rectTransform; fr.anchorMin = Vector2.zero; fr.anchorMax = Vector2.one; fr.offsetMin = fr.offsetMax = Vector2.zero;
        fade.color = new Color(0, 0, 0, 0); fade.raycastTarget = false;
        fade.gameObject.SetActive(false);
    }

    Text MakeText(Transform parent, Font f, int size, TextAnchor align, Vector2 anchor, Vector2 pos, Vector2 box)
    {
        var t = new GameObject("글자", typeof(Text)).GetComponent<Text>();
        t.transform.SetParent(parent, false);
        var rt = t.rectTransform; rt.anchorMin = rt.anchorMax = anchor; rt.pivot = anchor; rt.anchoredPosition = pos; rt.sizeDelta = box;
        t.font = f; t.fontSize = size; t.alignment = align; t.raycastTarget = false;
        var sh = t.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, .6f); sh.effectDistance = new Vector2(2, -2);
        return t;
    }

    void UpdateCounter() => counter.text = $"✦ 별빛  {collected} / {orbs.Count}";

    IEnumerator Pulse()
    {
        for (float t = 0; t < .35f; t += Time.deltaTime)
        {
            counter.transform.localScale = Vector3.one * (1 + .25f * Mathf.Sin(t / .35f * Mathf.PI));
            yield return null;
        }
        counter.transform.localScale = Vector3.one;
    }
}
