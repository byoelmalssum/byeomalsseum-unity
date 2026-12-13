using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 행성우주 씬 전체 연출 (씬 안 아무 오브젝트에 하나만 붙이면 됨)
//  1) 불 꺼진 행성 하나만 가까이 보임
//  2) 별빛 5개가 들어가서 불이 켜짐 (PlanetLight가 함)
//  3) 카메라가 뒤로 빠지면서 행성 4개가 다 보임 (불 켜진 행성은 계속 켜져 있음)
//  4) "다른 별 체험하기 / 체험 끝내기" 고르기
//     · 다른 별 체험하기 → 별우주로 돌아감 (켜진 행성은 그대로 기억)
//     · 체험 끝내기     → 마무리 문구 → 다음 관람객을 위해 처음 상태로 돌리고 별우주로
public class PlanetFinale : MonoBehaviour
{
    [Header("가까이 보기")]
    [Tooltip("처음에 행성을 얼마나 가까이서 볼지 (행성 크기의 몇 배 거리)")] public float closeDistance = 2.2f;
    [Tooltip("가까이 볼 때 행성을 화면에서 얼마나 위로 둘지 (별빛이 아래에서 올라오도록)")] public float closeLift = .15f;

    [Header("뒤로 빠지기")]
    [Tooltip("불이 켜지고 나서 뒤로 빠지기 전까지 (초)")] public float holdAfterLit = 1.2f;
    [Tooltip("뒤로 빠지는 시간 (초)")] public float pullBackSeconds = 3.5f;
    [Tooltip("다른 행성들이 나타나는 간격 (초)")] public float revealInterval = .25f;

    [Header("고르기")]
    [Tooltip("다 보이고 나서 고르기 버튼이 뜨기까지 (초)")] public float choiceDelay = 1.2f;
    public string backScene = "별우주";
    [Tooltip("체험 끝내기를 누르면 갈 씬 (시작하기 화면)")] public string endScene = "오프닝";
    [TextArea] public string question = "다른 별의 말도 만나러 갈까요?";
    public string backLabel = "다른 별 체험하기";
    public string endLabel = "체험 끝내기";
    [TextArea] public string endMessage = "되찾아 준 빛, 고마워요\n별말씀이 오래 기억할게요";
    [Tooltip("체험 끝내기를 누르면 켜진 행성들을 다 지우고 처음 상태로 (다음 관람객용)")] public bool resetOnEnd = true;

    [Header("엔딩")]
    [Tooltip("행성이 모두 켜지면 이 씬으로 (비우면 엔딩 없이 평소처럼 고르기)")] public string endingScene = "엔딩";
    [Tooltip("모두 켜진 모습을 보여 주고 엔딩으로 넘어가기까지 (초)")] public float endingDelay = 2.5f;

    Camera cam;
    Vector3 farPos; Quaternion farRot;
    PlanetLight hero;
    readonly List<PlanetLight> others = new List<PlanetLight>();
    readonly Dictionary<PlanetLight, Vector3> scales = new Dictionary<PlanetLight, Vector3>();
    CanvasGroup choiceGroup, endGroup;
    Image fade;
    bool chosen;

    void Awake()
    {
        cam = Camera.main;
        if (cam) { farPos = cam.transform.position; farRot = cam.transform.rotation; }
        foreach (var p in FindObjectsByType<PlanetLight>(FindObjectsSortMode.None))
        {
            if (hero == null && p.WillRestore) hero = p;
            else others.Add(p);
        }
        BuildUI();
    }

    IEnumerator Start()
    {
        if (cam == null) yield break;

        if (hero != null)
        {
            // 다른 행성은 숨기고 이 행성만 가까이 (첫 화면부터)
            foreach (var p in others) Show(p, false);
            Vector3 c; float size;
            var col = hero.GetComponentInChildren<SphereCollider>();
            if (col != null)
            {
                c = col.transform.TransformPoint(col.center);
                Vector3 ls = col.transform.lossyScale;
                size = col.radius * 2f * Mathf.Max(ls.x, ls.y, ls.z);
            }
            else
            {
                Bounds bb = new Bounds(hero.transform.position, Vector3.zero);
                bool any = false;
                foreach (var r in hero.GetComponentsInChildren<Renderer>())
                { if (!r.enabled) continue; if (!any) { bb = r.bounds; any = true; } else bb.Encapsulate(r.bounds); }
                c = bb.center;
                size = Mathf.Max(.5f, bb.size.x, bb.size.y, bb.size.z);
            }
            Vector3 dir = (c - farPos).normalized;
            cam.transform.position = c - dir * size * closeDistance;
            Vector3 lookAt = c - farRot * Vector3.up * size * closeLift;   // 행성이 화면 살짝 위쪽에 오도록
            cam.transform.rotation = Quaternion.LookRotation(lookAt - cam.transform.position, farRot * Vector3.up);

            while (!hero.Done) yield return null;
            yield return new WaitForSeconds(holdAfterLit);

            // 뒤로 빠지면서 (살짝 아래로 내려가며) 다른 행성들 등장
            Vector3 p0 = cam.transform.position; Quaternion r0 = cam.transform.rotation;
            Vector3 dip = Vector3.Lerp(p0, farPos, .5f) - farRot * Vector3.up * size * .6f;
            int shown = 0;
            for (float t = 0; t < pullBackSeconds; t += Time.deltaTime)
            {
                float u = t / pullBackSeconds;
                float e = Mathf.SmoothStep(0, 1, Mathf.SmoothStep(0, 1, u));
                Vector3 a = Vector3.Lerp(p0, dip, e), b = Vector3.Lerp(dip, farPos, e);
                cam.transform.position = Vector3.Lerp(a, b, e);
                cam.transform.rotation = Quaternion.Slerp(r0, farRot, e);
                float startReveal = .25f * pullBackSeconds;
                while (shown < others.Count && t > startReveal + shown * revealInterval)
                    StartCoroutine(PopIn(others[shown++]));
                yield return null;
            }
            cam.transform.SetPositionAndRotation(farPos, farRot);
            while (shown < others.Count) StartCoroutine(PopIn(others[shown++]));
            PlanetJourney.ClearLatest();                        // 다음에 다시 와도 이 행성은 처음부터 켜져 있음
        }

        // 마지막 행성까지 다 켜졌으면 → 엔딩 씬으로
        if (hero != null && !string.IsNullOrEmpty(endingScene) && AllLit())
        {
            if (Application.CanStreamedLevelBeLoaded(endingScene))
            {
                yield return new WaitForSeconds(endingDelay);
                fade.gameObject.SetActive(true);
                for (float t = 0; t < 1.5f; t += Time.deltaTime) { fade.color = new Color(0, 0, 0, t / 1.5f); yield return null; }
                SceneManager.LoadScene(endingScene);
                yield break;
            }
            Debug.LogError($"'{endingScene}' 씬을 찾을 수 없어요. Build Profiles의 Scene List에 엔딩 씬을 넣어 주세요.");
        }

        yield return new WaitForSeconds(choiceDelay);
        yield return FadeGroup(choiceGroup, 0, 1, .6f);
    }

    bool AllLit()
    {
        var all = FindObjectsByType<PlanetLight>(FindObjectsSortMode.None);
        if (all.Length == 0) return false;
        foreach (var p in all) if (!PlanetJourney.IsRestored(p.words)) return false;
        return true;
    }

    // ───────────────────────────── 행성 숨기기 · 나타나기
    void Show(PlanetLight p, bool on)
    {
        p.Hidden = !on;                                   // 실제로 끄고 켜는 건 PlanetLight가 함
    }

    IEnumerator PopIn(PlanetLight p)
    {
        Vector3 s = p.transform.localScale;
        p.transform.localScale = Vector3.zero;
        Show(p, true);
        for (float t = 0; t < .7f; t += Time.deltaTime)
        {
            float u = t / .7f;
            float back = 1 + 2.2f * Mathf.Pow(u - 1, 3) + 1.2f * Mathf.Pow(u - 1, 2);   // 살짝 튀어나왔다 자리잡기
            p.transform.localScale = s * back;
            yield return null;
        }
        p.transform.localScale = s;
    }

    // ───────────────────────────── 고르기
    void GoBack()
    {
        if (chosen) return; chosen = true;
        StartCoroutine(Leave(false));
    }

    void End()
    {
        if (chosen) return; chosen = true;
        StartCoroutine(Leave(true));
    }

    IEnumerator Leave(bool end)
    {
        yield return FadeGroup(choiceGroup, 1, 0, .4f);
        if (end)
        {
            yield return FadeGroup(endGroup, 0, 1, .8f);
            yield return new WaitForSeconds(3f);
        }
        fade.gameObject.SetActive(true);
        for (float t = 0; t < 1.2f; t += Time.deltaTime) { fade.color = new Color(0, 0, 0, t / 1.2f); yield return null; }
        if (end && resetOnEnd) PlanetJourney.ResetAll();
        else PlanetJourney.ClearLatest();
        string target = end ? endScene : backScene;
        if (Application.CanStreamedLevelBeLoaded(target)) SceneManager.LoadScene(target);
        else Debug.LogError($"'{target}' 씬을 찾을 수 없어요. Build Profiles의 Scene List를 확인하세요.");
    }

    IEnumerator FadeGroup(CanvasGroup g, float a, float b, float sec)
    {
        g.gameObject.SetActive(true);
        g.interactable = g.blocksRaycasts = false;
        for (float t = 0; t < sec; t += Time.deltaTime) { g.alpha = Mathf.Lerp(a, b, t / sec); yield return null; }
        g.alpha = b;
        g.interactable = g.blocksRaycasts = b > .5f;
        if (b <= 0) g.gameObject.SetActive(false);
    }

    // ───────────────────────────── 화면 (코드로 만듦)
    static readonly Color Gold = new Color(1f, .9f, .66f);
    static readonly Color Cream = new Color(1f, .97f, .9f);
    Text caption;

    void BuildUI()
    {
        if (FindAnyObjectByType<EventSystem>() == null)
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            es.AddComponent<StandaloneInputModule>();
#endif
        }

        Font f = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "맑은 고딕", "Apple SD Gothic Neo", "Arial" }, 40);
        var cvGo = new GameObject("행성우주 화면");
        var cv = cvGo.AddComponent<Canvas>();
        cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 50;
        var sc = cvGo.AddComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = .5f;
        cvGo.AddComponent<GraphicRaycaster>();

        // 고르기
        choiceGroup = Group(cv.transform, "고르기");

        // 아래쪽을 살짝 어둡게 (글이 잘 보이게)
        var band = Rect(choiceGroup.transform, "아래 그늘", new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 0), new Vector2(0, 420), new Vector2(.5f, 0));
        var bandImg = band.gameObject.AddComponent<RawImage>();
        bandImg.texture = BandTex(); bandImg.color = new Color(.01f, .015f, .05f, .85f); bandImg.raycastTarget = false;

        caption = MakeText(choiceGroup.transform, f, 26, "", new Vector2(0, -318), Gold);
        caption.color = new Color(Gold.r, Gold.g, Gold.b, .75f);
        MakeText(choiceGroup.transform, f, 40, question, new Vector2(0, -368), Cream);
        MakeButton(choiceGroup.transform, f, backLabel, new Vector2(-190, -458), GoBack);
        MakeButton(choiceGroup.transform, f, endLabel, new Vector2(190, -458), End);
        choiceGroup.gameObject.SetActive(false);

        // 마무리 문구
        endGroup = Group(cv.transform, "마무리");
        MakeText(endGroup.transform, f, 48, endMessage, Vector2.zero, Cream).lineSpacing = 1.3f;
        endGroup.gameObject.SetActive(false);

        // 페이드
        var frt = Rect(cv.transform, "페이드", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Vector2(.5f, .5f));
        fade = frt.gameObject.AddComponent<Image>(); fade.color = Color.clear; fade.raycastTarget = false;
        frt.gameObject.SetActive(false);
    }

    void LateUpdate()
    {
        if (caption && string.IsNullOrEmpty(caption.text) && hero != null && hero.words.Length > 0)
            caption.text = $"{hero.words[0]} 행성에 빛이 돌아왔어요";
    }

    RectTransform Rect(Transform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 size, Vector2 pivot)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = pivot; rt.anchoredPosition = pos; rt.sizeDelta = size;
        if (aMin != aMax && size == Vector2.zero) rt.offsetMin = rt.offsetMax = Vector2.zero;
        return rt;
    }

    CanvasGroup Group(Transform parent, string name)
    {
        var rt = Rect(parent, name, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Vector2(.5f, .5f));
        var g = rt.gameObject.AddComponent<CanvasGroup>(); g.alpha = 0;
        return g;
    }

    Text MakeText(Transform parent, Font f, int size, string s, Vector2 pos, Color c)
    {
        var rt = Rect(parent, "글", new Vector2(.5f, .5f), new Vector2(.5f, .5f), pos, new Vector2(1400, 200), new Vector2(.5f, .5f));
        var t = rt.gameObject.AddComponent<Text>();
        t.font = f; t.fontSize = size; t.text = s; t.color = c;
        t.alignment = TextAnchor.MiddleCenter; t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        var glow = rt.gameObject.AddComponent<Shadow>();               // 은은한 빛 번짐
        glow.effectColor = new Color(Gold.r, Gold.g, Gold.b, .18f); glow.effectDistance = new Vector2(0, 0);
        var sh = rt.gameObject.AddComponent<Shadow>();
        sh.effectColor = new Color(0, 0, 0, .5f); sh.effectDistance = new Vector2(0, -2);
        return t;
    }

    void MakeButton(Transform parent, Font f, string label, Vector2 pos, System.Action onClick)
    {
        var size = new Vector2(330, 74);
        var root = Rect(parent, "버튼 " + label, new Vector2(.5f, .5f), new Vector2(.5f, .5f), pos, size, new Vector2(.5f, .5f));

        var glow = Rect(root, "빛", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Vector2(.5f, .5f));
        glow.offsetMin = new Vector2(-28, -28); glow.offsetMax = new Vector2(28, 28);
        var gi = glow.gameObject.AddComponent<Image>();
        gi.sprite = PillSprite(PillKind.Glow); gi.type = Image.Type.Sliced; gi.raycastTarget = false;

        var fill = Rect(root, "바탕", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Vector2(.5f, .5f));
        var fi = fill.gameObject.AddComponent<Image>();
        fi.sprite = PillSprite(PillKind.Fill); fi.type = Image.Type.Sliced;

        var line = Rect(root, "테두리", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Vector2(.5f, .5f));
        var li = line.gameObject.AddComponent<Image>();
        li.sprite = PillSprite(PillKind.Line); li.type = Image.Type.Sliced; li.raycastTarget = false;

        var t = MakeText(root, f, 30, label, Vector2.zero, Cream);
        ((RectTransform)t.transform).sizeDelta = size;

        var cb = root.gameObject.AddComponent<ChoiceButton>();
        cb.Setup(gi, fi, li, t, onClick);
    }

    // 마우스를 올리면 은은하게 빛나는 버튼
    class ChoiceButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        Image glow, fill, line; Text label; System.Action click;
        float hover, target;
        public void Setup(Image g, Image f, Image l, Text t, System.Action c) { glow = g; fill = f; line = l; label = t; click = c; Apply(); }
        public void OnPointerEnter(PointerEventData e) => target = 1;
        public void OnPointerExit(PointerEventData e) => target = 0;
        public void OnPointerClick(PointerEventData e) { hover = 1.6f; click?.Invoke(); }
        void Update()
        {
            hover = Mathf.MoveTowards(hover, target, Time.unscaledDeltaTime * 4f);
            Apply();
        }
        void Apply()
        {
            float h = Mathf.Clamp01(hover);
            float breathe = .5f + .5f * Mathf.Sin(Time.unscaledTime * 2f);
            glow.color = new Color(Gold.r, Gold.g, Gold.b, Mathf.Lerp(.10f + .06f * breathe, .55f, h));
            fill.color = Color.Lerp(new Color(.08f, .1f, .2f, .55f), new Color(.35f, .3f, .22f, .7f), h);
            line.color = new Color(Gold.r, Gold.g, Gold.b, Mathf.Lerp(.55f, 1f, h));
            label.color = Color.Lerp(new Color(Cream.r, Cream.g, Cream.b, .85f), Color.white, h);
            transform.localScale = Vector3.one * (1 + .04f * h);
        }
    }

    // ───────────────────────────── 둥근 버튼 그림 (코드로 만듦)
    enum PillKind { Fill, Line, Glow }
    static readonly Dictionary<PillKind, Sprite> pills = new Dictionary<PillKind, Sprite>();
    static Texture2D bandTex;

    static Sprite PillSprite(PillKind k)
    {
        if (pills.TryGetValue(k, out var sp) && sp) return sp;
        int R = k == PillKind.Glow ? 64 : 37;                   // 모서리 반지름 (= 버튼 높이 절반)
        int N = R * 2 + 2;
        var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        var px = new Color[N * N];
        float c = N / 2f;
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float d = Mathf.Sqrt((x + .5f - c) * (x + .5f - c) + (y + .5f - c) * (y + .5f - c));   // 중심에서 거리
                float a;
                if (k == PillKind.Fill) a = Mathf.Clamp01(R - d);
                else if (k == PillKind.Line) a = Mathf.Clamp01(1.4f - Mathf.Abs(d - (R - 1.5f)));
                else { float r0 = R - 28; a = d < r0 ? 1 : Mathf.Pow(Mathf.Clamp01(1 - (d - r0) / 28f), 2.2f); }
                px[y * N + x] = new Color(1, 1, 1, a);
            }
        tex.SetPixels(px); tex.Apply();
        float b = N / 2f - 1;
        sp = Sprite.Create(tex, new UnityEngine.Rect(0, 0, N, N), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
        pills[k] = sp;
        return sp;
    }

    static Texture2D BandTex()
    {
        if (bandTex) return bandTex;
        bandTex = new Texture2D(1, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < 64; y++)
        {
            float u = y / 63f;                                   // 0 = 화면 맨 아래
            bandTex.SetPixel(0, y, new Color(1, 1, 1, Mathf.Pow(1 - u, 1.6f)));
        }
        bandTex.Apply();
        return bandTex;
    }
}
