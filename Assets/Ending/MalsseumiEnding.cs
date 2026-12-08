using System.Collections;
using System.Collections.Generic;
using Byeolmalsseum;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// [엔딩] 행성 4개가 다 켜지면 나오는 말씀이 엔딩 (미연시처럼 한 줄씩)
//  · 클릭 또는 스페이스: 글자가 나오는 중이면 한 번에 다 보이기 → 다 보이면 다음 대사
//  · 대사·표정은 이 오브젝트의 Inspector 'Lines'에서 고치면 됨 (표정 10종)
//  · 다 끝나면 → 마무리 문구 → 처음 상태로 돌리고(행성 다시 꺼짐) 별우주로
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

    // 화면
    RawImage character, background;
    RectTransform charRt;
    Text nameText, body, next, caption;
    RawImage logo;
    Image fade;
    readonly List<RectTransform> stars = new List<RectTransform>();
    readonly Dictionary<표정, Texture2D> faces = new Dictionary<표정, Texture2D>();
    float bobT, pop;
    bool typing, skip, busy;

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
        }
        busy = true;
        yield return Fade(0f, 1f, 1.2f);
        caption.text = finalCaption;
        for (float t = 0; t < 1.2f; t += Time.deltaTime) { caption.color = new Color(1, .95f, .85f, t / 1.2f); yield return null; }
        yield return new WaitForSeconds(finalSeconds);
        for (float t = 0; t < 1f; t += Time.deltaTime) { caption.color = new Color(1, .95f, .85f, 1f - t); yield return null; }

        // 별말씀 로고
        if (logo.texture)
        {
            logo.gameObject.SetActive(true);
            for (float t = 0; t < 1.6f; t += Time.deltaTime)
            {
                float e = Mathf.SmoothStep(0, 1, t / 1.6f);
                logo.color = new Color(1, 1, 1, e);
                logo.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.94f, 1f, e);
                yield return null;
            }
            logo.color = Color.white;
            yield return new WaitForSeconds(logoSeconds);
            for (float t = 0; t < 1.2f; t += Time.deltaTime) { logo.color = new Color(1, 1, 1, 1f - t / 1.2f); yield return null; }
            logo.color = new Color(1, 1, 1, 0);
        }

        PlanetJourney.ResetAll(); // 다음 관람객을 위해 행성 다시 꺼진 상태로
        if (Application.CanStreamedLevelBeLoaded(returnScene)) SceneManager.LoadScene(returnScene);
        else Debug.LogError("[엔딩] '" + returnScene + "' 씬을 찾을 수 없어요. Build Profiles의 Scene List를 확인하세요.");
    }

    IEnumerator Type(string s)
    {
        typing = true; skip = false;
        body.text = "";
        yield return null;
        for (int i = 1; i <= s.Length; i++)
        {
            if (skip || Pressed()) break;
            body.text = s.Substring(0, i);
            float wait = charSeconds;
            char c = s[i - 1];
            if (c == '.' || c == '!' || c == '?' || c == '…') wait *= 6f;
            else if (c == ',' || c == '\n') wait *= 3f;
            for (float t = 0; t < wait; t += Time.deltaTime) { if (Pressed()) { skip = true; break; } yield return null; }
            if (skip) break;
        }
        body.text = s;
        typing = false;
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
            charRt.anchoredPosition = new Vector2(0, 90 + Mathf.Sin(bobT * 1.6f) * 10f + hop);
            charRt.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(bobT * 0.9f) * 2f);
        }
        if (next && next.gameObject.activeSelf)
            next.color = new Color(1, .9f, .66f, 0.5f + 0.5f * Mathf.Sin(Time.time * 5f));
        for (int i = 0; i < stars.Count; i++)
        {
            float a = 0.35f + 0.65f * Mathf.Abs(Mathf.Sin(Time.time * (0.6f + (i % 7) * 0.17f) + i));
            stars[i].GetComponent<RawImage>().color = new Color(1, .96f, .85f, a);
        }
    }

    IEnumerator Fade(float a, float b, float sec)
    {
        fade.gameObject.SetActive(true);
        for (float t = 0; t < sec; t += Time.deltaTime) { fade.color = new Color(0, 0, 0, Mathf.Lerp(a, b, t / sec)); yield return null; }
        fade.color = new Color(0, 0, 0, b);
        if (b <= 0f) fade.gameObject.SetActive(false);
    }

    // ───────────────────────────── 화면 (코드로 만듦)
    void BuildUI()
    {
        var font = Resources.Load<Font>("Fonts/Pretendard-SemiBold");
        if (!font) font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "Apple SD Gothic Neo", "Arial" }, 40);

        var cvGo = new GameObject("엔딩 화면", typeof(Canvas), typeof(CanvasScaler));
        cvGo.transform.SetParent(transform, false);
        var cv = cvGo.GetComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 100;
        var sc = cvGo.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 0.5f;
        var root = cvGo.transform;

        // 밤하늘
        background = Rect(root, "밤하늘", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject.AddComponent<RawImage>();
        background.texture = null; background.color = Color.black; background.raycastTarget = false;
        var dot = DotTex();
        var rng = new System.Random(7);
        for (int i = 0; i < 140; i++)
        {
            float x = (float)rng.NextDouble(), y = (float)rng.NextDouble(), s = 3f + 9f * (float)(rng.NextDouble() * rng.NextDouble());
            var st = Rect(root, "별", new Vector2(x, y), new Vector2(x, y), Vector2.zero, new Vector2(s, s));
            var ri = st.gameObject.AddComponent<RawImage>(); ri.texture = dot; ri.raycastTarget = false;
            stars.Add(st);
        }
        // 위쪽에 되찾은 행성 네 개 (은은한 빛)
        Color[] planet = { new Color(.75f, 1f, .5f), new Color(1f, .8f, .45f), new Color(.6f, .85f, 1f), new Color(1f, .75f, .9f) };
        for (int i = 0; i < 4; i++)
        {
            float x = i < 2 ? 0.12f + i * 0.14f : 0.74f + (i - 2) * 0.14f;
            var p = Rect(root, "행성 빛", new Vector2(x, 0.86f), new Vector2(x, 0.86f), Vector2.zero, new Vector2(150, 150));
            var ri = p.gameObject.AddComponent<RawImage>(); ri.texture = dot; ri.color = new Color(planet[i].r, planet[i].g, planet[i].b, 0.55f); ri.raycastTarget = false;
            var c = Rect(p, "행성", new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(34, 34));
            var ci = c.gameObject.AddComponent<RawImage>(); ci.texture = dot; ci.color = Color.Lerp(planet[i], Color.white, 0.5f); ci.raycastTarget = false;
        }

        // 말씀이
        charRt = Rect(root, "말씀이", new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 90), new Vector2(640, 640));
        character = charRt.gameObject.AddComponent<RawImage>(); character.raycastTarget = false;

        // 대화창
        var box = Rect(root, "대화창", new Vector2(.5f, 0f), new Vector2(.5f, 0f), new Vector2(0, 40), new Vector2(1500, 250));
        box.pivot = new Vector2(.5f, 0f); box.anchoredPosition = new Vector2(0, 40);
        var bi = box.gameObject.AddComponent<Image>(); bi.color = new Color(.04f, .05f, .13f, .86f); bi.raycastTarget = false;
        var ol = box.gameObject.AddComponent<Outline>(); ol.effectColor = new Color(1f, .9f, .66f, .45f); ol.effectDistance = new Vector2(2, -2);

        var tag = Rect(box, "이름표", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40, 0), new Vector2(200, 56));
        tag.pivot = new Vector2(0f, 0.5f); tag.anchoredPosition = new Vector2(40, 0);
        var ti = tag.gameObject.AddComponent<Image>(); ti.color = new Color(1f, .86f, .55f, 1f); ti.raycastTarget = false;
        nameText = MakeText(tag, font, 30, TextAnchor.MiddleCenter, new Color(.12f, .1f, .25f));
        nameText.text = speaker;

        body = MakeText(box, font, 36, TextAnchor.UpperLeft, new Color(1f, .97f, .9f));
        var brt = body.rectTransform; brt.offsetMin = new Vector2(60, 40); brt.offsetMax = new Vector2(-60, -50);
        body.lineSpacing = 1.2f;
        body.horizontalOverflow = HorizontalWrapMode.Wrap;

        next = MakeText(box, font, 30, TextAnchor.LowerRight, new Color(1f, .9f, .66f));
        var nrt = next.rectTransform; nrt.offsetMin = new Vector2(0, 16); nrt.offsetMax = new Vector2(-34, 0);
        next.text = "▼";
        next.gameObject.SetActive(false);

        // 마무리 문구 + 페이드
        fade = Rect(root, "페이드", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject.AddComponent<Image>();
        fade.color = Color.black; fade.raycastTarget = false;
        caption = MakeText(root, font, 52, TextAnchor.MiddleCenter, new Color(1, .95f, .85f, 0));
        caption.transform.SetAsLastSibling();
        var lrt = Rect(root, "별말씀 로고", new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(960, 360));
        logo = lrt.gameObject.AddComponent<RawImage>(); logo.raycastTarget = false;
        logo.texture = Resources.Load<Texture2D>("로고/별말씀_로고");
        if (logo.texture) lrt.sizeDelta = new Vector2(960, 960f * logo.texture.height / logo.texture.width);
        logo.color = new Color(1, 1, 1, 0);
        logo.gameObject.SetActive(false);
    }

    static RectTransform Rect(Transform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 size)
    {
        var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = new Vector2(.5f, .5f);
        if (aMin == aMax) { rt.anchoredPosition = pos; rt.sizeDelta = size; }
        else { rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero; }
        return rt;
    }

    static Text MakeText(Transform parent, Font f, int size, TextAnchor align, Color c)
    {
        var rt = Rect(parent, "글", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        var t = rt.gameObject.AddComponent<Text>();
        t.font = f; t.fontSize = size; t.alignment = align; t.color = c; t.raycastTarget = false;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        var sh = rt.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, .45f); sh.effectDistance = new Vector2(0, -2);
        return t;
    }

    static Texture2D SkyTex()
    {
        var tex = new Texture2D(4, 128, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        Color top = new Color(.03f, .04f, .14f), mid = new Color(.12f, .08f, .28f), bot = new Color(.25f, .14f, .32f);
        for (int y = 0; y < 128; y++)
        {
            float v = y / 127f;
            Color c = v > 0.5f ? Color.Lerp(mid, top, (v - 0.5f) * 2f) : Color.Lerp(bot, mid, v * 2f);
            for (int x = 0; x < 4; x++) tex.SetPixel(x, y, c);
        }
        tex.Apply();
        return tex;
    }

    static Texture2D DotTex()
    {
        const int n = 64;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = (x + .5f) / n * 2f - 1f, v = (y + .5f) / n * 2f - 1f;
                float a = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Sqrt(u * u + v * v)), 2.2f);
                tex.SetPixel(x, y, new Color(1, 1, 1, a));
            }
        tex.Apply();
        return tex;
    }
}
