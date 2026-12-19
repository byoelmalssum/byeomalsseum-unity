using System.Collections;
using System.Collections.Generic;
using Byeolmalsseum;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// [엔딩] 행성 4개가 다 켜지면 나오는 말씀이 엔딩 (미연시처럼 한 줄씩)
//  · 클릭 또는 스페이스: 글자가 나오는 중이면 한 번에 다 보이기 → 다 보이면 다음 대사
//  · 대사·표정은 이 오브젝트의 Inspector 'Lines'에서 고치면 됨 (표정 10종)
//  · 다 끝나면 → 마무리 문구 → 별말씀 로고 → 처음 상태로 돌리고(행성 다시 꺼짐) 별우주로
//  · 화면 모양은 오프닝 첫 화면과 같은 그림(Assets/Opening/UI)과 폰트(Pretendard SDF)를 씀
public class MalsseumiEnding : MonoBehaviour
{
    public enum 표정 { 설렘, 가벼움, 서늘함, 쓸쓸함, 풍성함, 날카로움, 정겨움, 생동감, 아늑함, 고요함 }

    [System.Serializable]
    public class Line
    {
        public 표정 face;
        [TextArea(2, 4)] public string text;
        public Line(표정 f, string t) { face = f; text = t; }
    }

    public string speaker = "말씀이";
    public List<Line> lines = new List<Line>
    {
        new Line(표정.설렘,   "와아… 보여? 네 개 다 켜졌어!"),
        new Line(표정.생동감, "길차다, 논틀밭틀, 살천스럽다, 퍼르퍼르!\n하나도 빠짐없이 다시 반짝반짝해!"),
        new Line(표정.정겨움, "내가 와장창 깨뜨린 조각들…\n하나하나 다 찾아 줘서 정말 고마워."),
        new Line(표정.고요함, "있지, 그거 알아?\n말은 누군가 불러 줄 때만 빛이 나."),
        new Line(표정.쓸쓸함, "아무도 부르지 않으면… 사전 속에서 조용히 꺼져 가.\n아까 그 별들처럼."),
        new Line(표정.아늑함, "그런데 너는 그 말들을 직접 느껴 봤잖아.\n깊은 숲도, 꼬불꼬불 논두렁도, 매서운 눈보라도, 퍼르르 날리는 바람도."),
        new Line(표정.풍성함, "그러니까 이제 그 말들은 네 거야.\n가끔 꺼내서 불러 줘. 친구한테 한 번, 일기장에 한 번!"),
        new Line(표정.가벼움, "네가 부를 때마다\n우주 어딘가에서 별 하나가 반짝 켜질 거야."),
        new Line(표정.설렘,   "그럼… 또 만나!\n다음엔 네가 아는 예쁜 우리말도 들려줘!"),
    };

    [Tooltip("한 글자가 나오는 시간 (초)")] public float charSeconds = 0.04f;
    [TextArea] public string finalCaption = "잃어버린 말들을 불러 주셔서 고맙습니다";
    [Tooltip("마무리 문구를 보여 주는 시간 (초)")] public float finalSeconds = 3.5f;
    [Tooltip("마지막 별말씀 로고를 보여 주는 시간 (초)")] public float logoSeconds = 4f;
    public string returnScene = "별우주";

    [Header("모양 (오프닝 화면 그림 — 비워 두면 단순한 모양으로)")]
    public Sprite boxFill;      // Opening/UI/button_fill
    public Sprite boxLine;      // Opening/UI/button_line
    public Sprite boxGlow;      // Opening/UI/button_glow
    public Sprite sparkle;      // Opening/UI/star4
    public Sprite softGlow;     // Opening/UI/glow_round
    public Sprite vignette;     // Opening/UI/vignette
    public TMP_FontAsset font;      // Pretendard-Regular SDF
    public TMP_FontAsset fontBold;  // Pretendard-Bold SDF

    static readonly Color Navy = new Color(.043f, .039f, .141f);
    static readonly Color Lavender = new Color(.851f, .776f, .949f);
    static readonly Color SoftText = new Color(.725f, .706f, .855f);
    static readonly Color White = new Color(.957f, .945f, 1f);

    // 화면
    RawImage character, logo, logoGlow;
    RectTransform charRt, nextRt;
    TextMeshProUGUI nameText, body, caption, hint;
    Image fade, next;
    readonly List<Image> twinkles = new List<Image>();
    readonly List<float> twinkleSeed = new List<float>();
    readonly List<Color> twinkleColor = new List<Color>();
    readonly Dictionary<표정, Texture2D> faces = new Dictionary<표정, Texture2D>();
    float bobT, pop;
    bool busy;

    void Start()
    {
        Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        BuildUI();
        StartCoroutine(Run());
    }

    // ───────────────────────────── 흐름
    IEnumerator Run()
    {
        busy = true;
        yield return Fade(1f, 0f, 1.2f);
        busy = false;
        for (int i = 0; i < lines.Count; i++)
        {
            SetFace(lines[i].face);
            yield return Type(lines[i].text);
            next.gameObject.SetActive(true);
            yield return null;
            while (!Pressed()) yield return null;
            next.gameObject.SetActive(false);
            if (i == 0 && hint) StartCoroutine(FadeTmp(hint, hint.alpha, 0f, 1.5f));
        }
        busy = true;
        yield return Fade(0f, 1f, 1.2f);

        caption.text = finalCaption;
        yield return FadeTmp(caption, 0f, 1f, 1.4f);
        yield return new WaitForSeconds(finalSeconds);
        yield return FadeTmp(caption, 1f, 0f, 1f);

        // 별말씀 로고
        if (logo.texture)
        {
            logo.gameObject.SetActive(true);
            for (float t = 0; t < 1.8f; t += Time.deltaTime)
            {
                float e = Mathf.SmoothStep(0, 1, t / 1.8f);
                logo.color = new Color(1, 1, 1, e);
                if (logoGlow) logoGlow.color = new Color(1, 1, 1, e * 0.8f);
                logo.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.95f, 1f, e);
                yield return null;
            }
            for (float t = 0; t < logoSeconds; t += Time.deltaTime)
            {
                if (logoGlow) logoGlow.color = new Color(1, 1, 1, 0.55f + 0.25f * Mathf.Sin(t * 2f));
                yield return null;
            }
            for (float t = 0; t < 1.3f; t += Time.deltaTime)
            {
                float a = 1f - t / 1.3f;
                logo.color = new Color(1, 1, 1, a);
                if (logoGlow) logoGlow.color = new Color(1, 1, 1, a * 0.6f);
                yield return null;
            }
            logo.gameObject.SetActive(false);
        }

        PlanetJourney.ResetAll(); // 다음 관람객을 위해 행성 다시 꺼진 상태로
        if (Application.CanStreamedLevelBeLoaded(returnScene)) SceneManager.LoadScene(returnScene);
        else Debug.LogError("[엔딩] '" + returnScene + "' 씬을 찾을 수 없어요. Build Profiles의 Scene List를 확인하세요.");
    }

    IEnumerator Type(string s)
    {
        body.text = s;
        body.maxVisibleCharacters = 0;
        body.ForceMeshUpdate();
        int total = body.textInfo.characterCount;
        yield return null;
        bool skip = false;
        for (int i = 1; i <= total && !skip; i++)
        {
            body.maxVisibleCharacters = i;
            char c = body.textInfo.characterInfo[i - 1].character;
            float wait = charSeconds;
            if (c == '.' || c == '!' || c == '?' || c == '…') wait *= 6f;
            else if (c == ',' || c == '\n') wait *= 3f;
            for (float t = 0; t < wait; t += Time.deltaTime) { if (Pressed()) { skip = true; break; } yield return null; }
        }
        body.maxVisibleCharacters = 99999;
        yield return null; // 같은 클릭으로 다음 대사까지 넘어가지 않게
    }

    int pressedFrame = -1;
    bool Pressed()
    {
        if (busy) return false;
        if (pressedFrame == Time.frameCount) return false;
        bool p = false;
#if ENABLE_INPUT_SYSTEM
        var m = UnityEngine.InputSystem.Mouse.current;
        var k = UnityEngine.InputSystem.Keyboard.current;
        p = (m != null && m.leftButton.wasPressedThisFrame) || (k != null && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame));
#else
        p = Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return);
#endif
        if (p) pressedFrame = Time.frameCount;
        return p;
    }

    void SetFace(표정 f)
    {
        Texture2D tex;
        if (!faces.TryGetValue(f, out tex))
        {
            tex = Resources.Load<Texture2D>("말씀이/" + ((int)f + 1).ToString("00") + "_" + f);
            faces[f] = tex;
        }
        if (character.texture != tex) pop = 1f;
        character.texture = tex;
        character.color = tex ? Color.white : Color.clear;
    }

    void Update()
    {
        // 말씀이 둥실둥실 + 표정 바뀔 때 통통
        bobT += Time.deltaTime;
        pop = Mathf.MoveTowards(pop, 0f, Time.deltaTime * 3f);
        if (charRt)
        {
            float hop = Mathf.Sin((1f - pop) * Mathf.PI) * pop * 30f;
            charRt.anchoredPosition = new Vector2(0, 100 + Mathf.Sin(bobT * 1.6f) * 10f + hop);
            charRt.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(bobT * 0.9f) * 2f);
        }
        // 다음 표시: 작은 별이 반짝·빙글
        if (next && next.gameObject.activeSelf)
        {
            float w = 0.5f + 0.5f * Mathf.Sin(Time.time * 4f);
            next.color = new Color(1f, .98f, .9f, 0.45f + 0.55f * w);
            nextRt.localScale = Vector3.one * (0.85f + 0.3f * w);
            nextRt.localRotation = Quaternion.Euler(0, 0, Time.time * 40f);
        }
        // 반짝이는 별 (오프닝과 같은 '톡' 튀는 반짝임)
        for (int i = 0; i < twinkles.Count; i++)
        {
            float w = 0.5f + 0.5f * Mathf.Sin((Time.time / (2.5f + twinkleSeed[i] * 3f) + twinkleSeed[i]) * Mathf.PI * 2f);
            w = Mathf.Pow(w, 3f);
            var c = twinkleColor[i];
            twinkles[i].color = new Color(c.r, c.g, c.b, Mathf.Lerp(0.15f, 1f, w) * c.a);
        }
    }

    IEnumerator Fade(float a, float b, float sec)
    {
        fade.gameObject.SetActive(true);
        for (float t = 0; t < sec; t += Time.deltaTime) { fade.color = new Color(Navy.r * 0.3f, Navy.g * 0.3f, Navy.b * 0.3f, Mathf.Lerp(a, b, t / sec)); yield return null; }
        fade.color = new Color(Navy.r * 0.3f, Navy.g * 0.3f, Navy.b * 0.3f, b);
        if (b <= 0f) fade.gameObject.SetActive(false);
    }

    static IEnumerator FadeTmp(TextMeshProUGUI t, float a, float b, float sec)
    {
        for (float x = 0; x < sec; x += Time.deltaTime) { t.alpha = Mathf.Lerp(a, b, x / sec); yield return null; }
        t.alpha = b;
    }

    // ───────────────────────────── 화면 (코드로 만듦)
    void BuildUI()
    {
        var cvGo = new GameObject("엔딩 화면", typeof(Canvas), typeof(CanvasScaler));
        cvGo.transform.SetParent(transform, false);
        var cv = cvGo.GetComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 100;
        var sc = cvGo.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 0.5f;
        var root = cvGo.transform;

        // 밤하늘 (오프닝과 같은 남색 + 보랏빛·분홍빛 성운)
        Img(root, "밤하늘", null, Navy, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Img(root, "성운 보라", softGlow, new Color(Lavender.r, Lavender.g, Lavender.b, .13f), C, C, new Vector2(-120, 90), new Vector2(1500, 760));
        Img(root, "성운 분홍", softGlow, new Color(.973f, .749f, .847f, .07f), C, C, new Vector2(320, 10), new Vector2(1000, 560));

        // 반짝이는 별들
        var rng = new System.Random(7);
        Color[] tints = { new Color(1f, .98f, .93f), Lavender, new Color(.99f, .91f, .6f), new Color(.79f, .89f, .96f) };
        for (int i = 0; i < 70; i++)
        {
            float x = (float)rng.NextDouble() * 1920f - 960f, y = (float)rng.NextDouble() * 1080f - 540f;
            bool big = rng.NextDouble() < 0.18;
            float s = big ? 18f + 16f * (float)rng.NextDouble() : 5f + 8f * (float)rng.NextDouble();
            var tint = tints[rng.Next(tints.Length)];
            var im = Img(root, "별", big ? sparkle : softGlow, tint, C, C, new Vector2(x, y), new Vector2(s, s));
            twinkles.Add(im); twinkleSeed.Add((float)rng.NextDouble()); twinkleColor.Add(new Color(tint.r, tint.g, tint.b, big ? 1f : 0.8f));
        }

        // 되찾은 행성 네 개 (오프닝 로고의 별처럼: 빛무리 + 반짝이)
        Color[] planet = { new Color(.75f, 1f, .5f), new Color(1f, .8f, .45f), new Color(.6f, .85f, 1f), new Color(1f, .75f, .9f) };
        for (int i = 0; i < 4; i++)
        {
            float x = (i < 2 ? 0.12f + i * 0.14f : 0.74f + (i - 2) * 0.14f) * 1920f - 960f, y = 0.36f * 1080f;
            Img(root, "행성 빛무리", softGlow, new Color(planet[i].r, planet[i].g, planet[i].b, .55f), C, C, new Vector2(x, y), new Vector2(180, 180));
            Img(root, "행성 빛", softGlow, Color.Lerp(planet[i], Color.white, .6f), C, C, new Vector2(x, y), new Vector2(48, 48));
            var st = Img(root, "행성 반짝", sparkle, Color.Lerp(planet[i], Color.white, .7f), C, C, new Vector2(x, y), new Vector2(64, 64));
            twinkles.Add(st); twinkleSeed.Add(i * 0.23f); twinkleColor.Add(st.color);
        }

        if (vignette) Img(root, "비네트", vignette, Color.white, C, C, Vector2.zero, new Vector2(2180, 1340));

        // 말씀이
        charRt = new GameObject("말씀이", typeof(RectTransform)).GetComponent<RectTransform>();
        charRt.SetParent(root, false); charRt.anchorMin = charRt.anchorMax = C; charRt.sizeDelta = new Vector2(620, 620);
        character = charRt.gameObject.AddComponent<RawImage>(); character.raycastTarget = false;

        // 대화창 (오프닝 버튼처럼: 은은한 빛 + 얇은 테두리)
        var box = new GameObject("대화창", typeof(RectTransform)).GetComponent<RectTransform>();
        box.SetParent(root, false);
        box.anchorMin = box.anchorMax = new Vector2(.5f, 0f); box.pivot = new Vector2(.5f, 0f);
        box.anchoredPosition = new Vector2(0, 62); box.sizeDelta = new Vector2(1400, 232);
        var glow = Img(box, "빛", boxGlow, new Color(Lavender.r, Lavender.g, Lavender.b, .10f), Vector2.zero, Vector2.one, Vector2.zero, new Vector2(92, 92));
        Sliced(glow);
        var baseImg = Img(box, "바탕", boxFill, new Color(.035f, .03f, .11f, .78f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Sliced(baseImg);
        var shine = Img(box, "밝은 막", boxFill, new Color(1, 1, 1, .05f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Sliced(shine);
        var line = Img(box, "테두리", boxLine, new Color(1, 1, 1, .28f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Sliced(line);

        // 이름: 작은 별 + 말씀이
        Img(box, "이름 별", sparkle, new Color(.99f, .91f, .6f), new Vector2(0, 1), new Vector2(0, 1), new Vector2(62, -40), new Vector2(20, 20));
        nameText = Tmp(box, "이름", fontBold, 25, Lavender, TextAlignmentOptions.MidlineLeft, 8);
        var nrt = nameText.rectTransform; nrt.anchorMin = nrt.anchorMax = new Vector2(0, 1); nrt.pivot = new Vector2(0, .5f);
        nrt.anchoredPosition = new Vector2(84, -40); nrt.sizeDelta = new Vector2(400, 40);
        nameText.text = speaker;

        body = Tmp(box, "대사", font, 33, White, TextAlignmentOptions.TopLeft, 2);
        var brt = body.rectTransform; brt.anchorMin = Vector2.zero; brt.anchorMax = Vector2.one;
        brt.offsetMin = new Vector2(62, 30); brt.offsetMax = new Vector2(-62, -72);
        body.lineSpacing = 22f;

        next = Img(box, "다음 별", sparkle, Color.white, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-48, 40), new Vector2(26, 26));
        nextRt = next.rectTransform;
        next.gameObject.SetActive(false);

        hint = Tmp(root, "안내", font, 18, SoftText, TextAlignmentOptions.Center, 3);
        var hrt = hint.rectTransform; hrt.anchorMin = hrt.anchorMax = new Vector2(.5f, 0f); hrt.anchoredPosition = new Vector2(0, 30); hrt.sizeDelta = new Vector2(900, 30);
        hint.text = "클릭 또는 Space 를 눌러 대화를 넘겨요";
        hint.alpha = .7f;

        // 마무리: 페이드 + 문구 + 로고
        fade = Img(root, "페이드", null, Color.black, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        caption = Tmp(root, "마무리 문구", font, 34, SoftText, TextAlignmentOptions.Center, 6);
        var crt = caption.rectTransform; crt.anchorMin = crt.anchorMax = C; crt.sizeDelta = new Vector2(1600, 120);
        caption.alpha = 0f;

        var lgr = new GameObject("별말씀 로고 빛", typeof(RectTransform)).GetComponent<RectTransform>();
        lgr.SetParent(root, false); lgr.anchorMin = lgr.anchorMax = C; lgr.sizeDelta = new Vector2(1236, 617);
        logoGlow = lgr.gameObject.AddComponent<RawImage>(); logoGlow.raycastTarget = false;
        logoGlow.texture = Resources.Load<Texture2D>("Opening/logo_glow");
        logoGlow.color = new Color(1, 1, 1, 0);
        if (!logoGlow.texture) { Destroy(logoGlow.gameObject); logoGlow = null; }

        var lrt = new GameObject("별말씀 로고", typeof(RectTransform)).GetComponent<RectTransform>();
        lrt.SetParent(root, false); lrt.anchorMin = lrt.anchorMax = C; lrt.sizeDelta = new Vector2(1236, 617);
        logo = lrt.gameObject.AddComponent<RawImage>(); logo.raycastTarget = false;
        logo.texture = Resources.Load<Texture2D>("Opening/logo");
        if (!logo.texture)
        {
            logo.texture = Resources.Load<Texture2D>("로고/별말씀_로고");
            if (logo.texture) lrt.sizeDelta = new Vector2(960, 960f * logo.texture.height / logo.texture.width);
        }
        logo.color = new Color(1, 1, 1, 0);
        logo.gameObject.SetActive(false);
    }

    static readonly Vector2 C = new Vector2(.5f, .5f);

    static Image Img(Transform parent, string name, Sprite sp, Color c, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 size)
    {
        var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = new Vector2(.5f, .5f);
        rt.anchoredPosition = pos; rt.sizeDelta = size;
        var im = rt.gameObject.AddComponent<Image>();
        im.sprite = sp; im.color = c; im.raycastTarget = false;
        return im;
    }

    static void Sliced(Image im)
    {
        if (im.sprite) { im.type = Image.Type.Sliced; im.pixelsPerUnitMultiplier = 1f; }
    }

    static TextMeshProUGUI Tmp(Transform parent, string name, TMP_FontAsset f, float size, Color c, TextAlignmentOptions align, float spacing)
    {
        var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (f) t.font = f;
        t.fontSize = size; t.color = c; t.alignment = align; t.characterSpacing = spacing;
        t.raycastTarget = false;
        return t;
    }
}
