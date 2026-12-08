using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using Byeolmalsseum;

// 단어 별: 별 자체가 단어 글자 모양으로 보이고,
// 끝까지 잡으면 글자가 화면 정면으로 커지며 → 단어 공간 씬의 글자와 그대로 바뀌어 → 바로 해체되어 날아감
// ※ Assets/Orot 폴더에 둘 것 (팀 Core 코드를 쓰기 때문에 MediaPipe 샘플 폴더에 두면 안 됨)
public class StarWord : MonoBehaviour
{
    [Header("단어")]
    public string word = "길차다";
    [Tooltip("넘어갈 단어 공간 씬 이름 (Build Profiles의 Scene List에 있어야 함)")]
    public string sceneName = "길차다_공간";

    [Header("더미 별 (체험 불가)")]
    [Tooltip("켜면 잡을 수는 있지만 공간으로 넘어가지 않고 안내 문구만 뜸")]
    public bool locked = false;
    [TextArea] public string lockedMessage = "아직 열리지 않은 별이에요\n이 말의 공간은 곧 열릴 예정이에요";
    [Tooltip("안내 문구가 떠 있는 시간 (초)")] public float messageSeconds = 2.5f;

    [Header("별 모양")]
    [Tooltip("별 상태에서 글자 가로 길이 (별 크기 기준)")]
    public float starWidth = 1.8f;
    [Tooltip("초성 / 중성 / 종성 머티리얼. Assets/Words/(단어)/Materials 의 것을 넣으면 공간 씬과 색이 똑같아짐")]
    public Material[] roleMaterials = new Material[3];
    [Tooltip("원래 구(Sphere) 모양 숨기기")]
    public bool hideSphere = true;

    [Header("별 디자인 (선택)")]
    [Tooltip("디자이너가 만든 별 모양(이 별의 자식 오브젝트). 넣으면 평소엔 이게 보이고, 끝까지 쥐면 이게 커지면서 공간으로 넘어감")]
    public Transform customLook;

    [Header("공간 씬 값과 똑같이 (WordSpace 인스펙터 값)")]
    public float strokeThickness = .07f;
    public float strokeDepth = .2f;
    public float glyphDistance = 6f;
    [Range(.3f, .95f)] public float glyphScreenWidth = .65f;

    [Header("디자인 별이 커지며 넘어가기 (Custom Look 있을 때)")]
    [Tooltip("끝까지 쥔 뒤 디자인 별이 커지는 시간 (초)")] public float growSeconds = 1.4f;
    [Tooltip("마지막에 화면 높이의 몇 배까지 커질지 (1 = 딱 화면 높이)")] public float growFill = .6f;
    [Tooltip("커지는 동안 도는 각도 (도)")] public float growSpin = 25f;

    [Header("넘어가기 연출")]
    [Tooltip("선택 완료 후 글자가 화면 정면 자리로 맞춰지는 시간")]
    public float frameSeconds = .6f;
    [Tooltip("공간 씬으로 바뀐 뒤 해체가 시작되기까지")]
    public float holdAfterSwap = .25f;

    [Header("켜짐 / 꺼짐")]
    [Tooltip("뜻을 아직 못 찾은 별과 더미 별은 꺼진 채로 보임. 체험을 마친 별만 켜짐")]
    public bool dimUntilFound = true;
    [Tooltip("꺼진 별 밝기 (0 = 새까맣게)")] [Range(0f, 1f)] public float offBrightness = .28f;
    [Tooltip("꺼진 별 색 남기기 (0 = 완전 흑백)")] [Range(0f, 1f)] public float offColor = .12f;
    [Tooltip("방금 뜻을 찾고 돌아왔을 때 별이 켜지는 시간 (초)")] public float lightUpSeconds = 1.6f;

    public Camera cam;

    Transform glyphRoot;
    Rect bounds;
    bool started;

    static readonly Color[] DefaultColors = { new Color(1f, .78f, .3f), new Color(.4f, .72f, 1f), new Color(1f, .45f, .68f) };

    void Start()
    {
        if (cam == null) cam = Camera.main;
        BuildGlyph();

        if (hideSphere)
        {
            var mr = GetComponent<MeshRenderer>();
            if (mr) mr.enabled = false;
        }

        // 손 커서로 별 전체를 가리킬 수 있게 충돌 상자 추가
        var box = gameObject.AddComponent<BoxCollider>();
        Vector3 ls = transform.lossyScale;
        if (customLook)
        {
            glyphRoot.gameObject.SetActive(false);   // 평소엔 디자인만 보임
            var rs = customLook.GetComponentsInChildren<Renderer>();
            if (rs.Length > 0)
            {
                Bounds b = rs[0].bounds;
                foreach (var r in rs) b.Encapsulate(r.bounds);
                box.center = transform.InverseTransformPoint(b.center);
                box.size = new Vector3(b.size.x / Mathf.Max(ls.x, 1e-4f), b.size.y / Mathf.Max(ls.y, 1e-4f), Mathf.Max(b.size.z / Mathf.Max(ls.z, 1e-4f), .3f));
            }
        }
        else
        {
            float k = starWidth / Mathf.Max(bounds.width, .01f);
            box.size = new Vector3(starWidth / Mathf.Max(ls.x, 1e-4f), bounds.height * k / Mathf.Max(ls.y, 1e-4f), .3f);
        }

        SetupLight();
    }

    // ───────── 켜짐 / 꺼짐
    // 더미 별은 항상 꺼짐, 진짜 별은 그 단어 체험을 마쳤을 때만 켜짐 (체험 끝내기 전까지 유지)
    Renderer[] lightRends;
    float lightNow = 1f;
    MaterialPropertyBlock mpb;
    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    static readonly int ColorId = Shader.PropertyToID("_Color");
    static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

    public bool Found => !locked && PlanetJourney.Restored.Contains(word);

    void SetupLight()
    {
        if (!dimUntilFound) return;
        Transform root = customLook ? customLook : glyphRoot;
        if (!root) return;
        lightRends = root.GetComponentsInChildren<Renderer>(true);
        mpb = new MaterialPropertyBlock();

        if (!Found) { ApplyLight(0f); return; }
        if (PlanetJourney.ConsumeNewStar(word)) StartCoroutine(LightUp());   // 방금 찾은 별은 스르륵 켜짐
        else ApplyLight(1f);
    }

    IEnumerator LightUp()
    {
        ApplyLight(0f);
        yield return new WaitForSeconds(.6f);
        for (float t = 0; t < lightUpSeconds; t += Time.deltaTime)
        {
            float u = t / lightUpSeconds;
            ApplyLight(u * u * (3 - 2 * u));
            yield return null;
        }
        ApplyLight(1f);
    }

    void ApplyLight(float lv)
    {
        lightNow = lv;
        if (lightRends == null) return;
        foreach (var r in lightRends)
        {
            if (!r) continue;
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                var m = mats[i];
                if (!m) continue;
                if (lv >= .999f) { mpb.Clear(); r.SetPropertyBlock(mpb, i); continue; }   // 켜진 별은 원래 재질 그대로
                mpb.Clear();
                if (m.HasProperty(BaseColorId)) mpb.SetColor(BaseColorId, Dim(m.GetColor(BaseColorId), lv));
                if (m.HasProperty(ColorId)) mpb.SetColor(ColorId, Dim(m.GetColor(ColorId), lv));
                if (m.HasProperty(EmissionId)) mpb.SetColor(EmissionId, m.GetColor(EmissionId) * lv);
                r.SetPropertyBlock(mpb, i);
            }
        }
    }

    Color Dim(Color c, float lv)
    {
        float g = c.r * .3f + c.g * .59f + c.b * .11f;
        Color grey = new Color(g, g, g, c.a);
        Color off = Color.Lerp(grey, c, offColor) * offBrightness; off.a = c.a;
        return Color.Lerp(off, c, lv);
    }

    void BuildGlyph()
    {
        var jamos = WordGlyph.BuildJamos(word);
        var all = new List<Vector2[]>();
        foreach (var j in jamos) all.AddRange(j.strokes);
        bounds = WordGlyph.Bounds(all);

        glyphRoot = new GameObject("Glyph " + word).transform;
        glyphRoot.SetParent(transform, false);
        float k = starWidth / Mathf.Max(bounds.width, .01f);
        Vector3 ls = transform.lossyScale;
        glyphRoot.localScale = Vector3.one * k / Mathf.Max(ls.x, 1e-4f);

        foreach (var j in jamos)
        {
            var go = new GameObject($"{j.role} {j.jamo}", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(glyphRoot, false);
            Vector2 c = j.Center;
            go.transform.localPosition = new Vector3(c.x - bounds.center.x, c.y - bounds.center.y, 0);
            go.GetComponent<MeshFilter>().sharedMesh = StrokeMeshBuilder.Build(j.strokes, c, strokeThickness, strokeDepth);
            go.GetComponent<MeshRenderer>().sharedMaterial = MaterialFor((int)j.role);
        }
    }

    Material MaterialFor(int role)
    {
        if (roleMaterials != null && role < roleMaterials.Length && roleMaterials[role] != null) return roleMaterials[role];
        var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
        var m = new Material(tmp.GetComponent<Renderer>().sharedMaterial);
        Destroy(tmp);
        Color col = DefaultColors[Mathf.Clamp(role, 0, 2)];
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
        if (m.HasProperty("_Color")) m.SetColor("_Color", col);
        return m;
    }

    void LateUpdate()
    {
        // 별 상태일 때는 글자가 항상 카메라를 바라봄
        if (!started && !customLook && glyphRoot && cam) glyphRoot.rotation = cam.transform.rotation;
    }

    // 화면에서 WordSpace와 똑같은 자리·크기 (가운데, 화면 가로의 glyphScreenWidth)
    void Framing(Camera c, out Vector3 pos, out Quaternion rot, out float scale)
    {
        Transform ct = c.transform;
        float visH = 2f * glyphDistance * Mathf.Tan(c.fieldOfView * .5f * Mathf.Deg2Rad);
        float visW = visH * c.aspect;
        scale = Mathf.Min(visW * glyphScreenWidth / Mathf.Max(bounds.width, .01f), visH * .6f / Mathf.Max(bounds.height, .01f));
        pos = ct.position + ct.forward * glyphDistance;
        rot = ct.rotation;
    }

    // StarGrab이 끝까지 잡았을 때 SendMessage로 부름
    void OnStarSelected()
    {
        if (started) return;
        if (locked) { StartCoroutine(ShowLockedMessage()); return; }
        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError($"'{sceneName}' 씬을 찾을 수 없어요. File > Build Profiles > Scene List에 추가했는지, 이름이 맞는지 확인하세요.");
            return;
        }
        started = true;
        var runner = new GameObject("[별말씀] 단어 공간으로").AddComponent<Runner>();
        DontDestroyOnLoad(runner.gameObject);
        runner.StartCoroutine(Transition(runner));
    }

    IEnumerator Transition(Runner runner)
    {
        Scene starScene = gameObject.scene;

        // ① 뒤에서 공간 씬 미리 불러오기
        var op = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
        op.allowSceneActivation = false;

        // ② 글자를 별에서 떼어 냄 (공간 씬 글자와 똑같이 보이게 원래 색으로)
        if (!customLook && lightNow < 1f) { StopAllCoroutines(); ApplyLight(1f); }
        glyphRoot.SetParent(null, true);
        SceneManager.MoveGameObjectToScene(glyphRoot.gameObject, starScene);

        if (customLook)
        {
            // 디자인 별이 화면 가운데로 오면서 적당히 커지고 → 바로 공간으로
            customLook.SetParent(null, true);
            SceneManager.MoveGameObjectToScene(customLook.gameObject, starScene);
            Vector3 lp0 = customLook.position; Vector3 ls0 = customLook.localScale; Quaternion lr0 = customLook.rotation;
            float size0 = 1f;
            var rs = customLook.GetComponentsInChildren<Renderer>();
            if (rs.Length > 0)
            {
                Bounds b = rs[0].bounds;
                foreach (var r in rs) b.Encapsulate(r.bounds);
                size0 = Mathf.Max(b.size.x, b.size.y, b.size.z, .01f);
            }
            for (float t = 0; t < growSeconds; t += Time.deltaTime)
            {
                float u = t / growSeconds;
                float e = u * u * (3 - 2 * u);                 // 부드럽게 출발·도착
                float grow = Mathf.Pow(u, 1.6f);               // 처음엔 천천히, 끝으로 갈수록 확 커짐
                Transform ct = cam.transform;
                float d = glyphDistance;
                float visH = 2f * d * Mathf.Tan(cam.fieldOfView * .5f * Mathf.Deg2Rad);
                float fill = visH * growFill / size0;          // 화면 높이 대비 목표 크기
                customLook.position = Vector3.Lerp(lp0, ct.position + ct.forward * d, e);
                customLook.localScale = ls0 * Mathf.Lerp(1f, fill, grow);
                customLook.rotation = Quaternion.AngleAxis(growSpin * e, ct.forward) * lr0;
                yield return null;
            }
            // 글자는 공간 씬과 같은 정면 자리에서 기다리다가 바꿔치기 순간 나타남
            Framing(cam, out var gp, out var gr, out var gs);
            glyphRoot.SetPositionAndRotation(gp, gr);
            glyphRoot.localScale = Vector3.one * gs;
        }
        else
        {
            // 글자를 화면 정면 자리로
            Vector3 p0 = glyphRoot.position; Quaternion r0 = glyphRoot.rotation; float s0 = glyphRoot.localScale.x;
            for (float t = 0; t < frameSeconds; t += Time.deltaTime)
            {
                Framing(cam, out var p1, out var r1, out var s1);
                float e = Mathf.SmoothStep(0, 1, t / frameSeconds);
                glyphRoot.SetPositionAndRotation(Vector3.Lerp(p0, p1, e), Quaternion.Slerp(r0, r1, e));
                glyphRoot.localScale = Vector3.one * Mathf.Lerp(s0, s1, e);
                yield return null;
            }
            Framing(cam, out var pf, out var rf, out var sf);
            glyphRoot.SetPositionAndRotation(pf, rf);
            glyphRoot.localScale = Vector3.one * sf;
        }

        while (op.progress < .9f) yield return null;

        // ③ 공간 씬이 켜지는 순간 (Start 전에) 바꿔치기 준비
        Transform glyph = glyphRoot;
        UnityEngine.Events.UnityAction<Scene, LoadSceneMode> onLoaded = null;
        onLoaded = (scene, mode) =>
        {
            if (scene.name != sceneName) return;
            SceneManager.sceneLoaded -= onLoaded;

            WordSpace ws = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                ws = root.GetComponentInChildren<WordSpace>(true);
                if (ws) break;
            }

            // 별 씬의 EventSystem은 공간 씬으로 옮겨서 계속 사용 (체험 종료 버튼용)
            var es = FindAnyObjectByType<EventSystem>();
            if (es && es.gameObject.scene == starScene && es.transform.parent == null)
                SceneManager.MoveGameObjectToScene(es.gameObject, scene);

            glyph.gameObject.SetActive(true);

            // 별 씬은 글자만 남기고 전부 끄기 (커진 디자인 별도 여기서 꺼짐)
            foreach (var root in starScene.GetRootGameObjects())
                if (root.transform != glyph) root.SetActive(false);

            SceneManager.SetActiveScene(scene);

            if (ws == null) { Debug.LogWarning("[별말씀] 공간 씬에서 WordSpace를 못 찾았어요."); return; }

            // 공간 씬 연출 값: 글자 등장 생략, 잠깐 보여주고 바로 해체
            ws.skipIntro = false;
            ws.glyphAppearSeconds = .0001f;
            ws.glyphHoldSeconds = holdAfterSwap;
            ws.glyphDistance = glyphDistance;
            ws.glyphScreenWidth = glyphScreenWidth;
            ws.SetWorkCameraActive(false);
            foreach (var piece in ws.Pieces) if (piece && piece.visual) piece.visual.localScale = Vector3.zero;

            // 내 글자를 공간 씬 카메라 기준 같은 자리로 옮김 → 화면에서는 그대로 있는 것처럼 보임
            if (ws.experienceCamera)
            {
                ws.experienceCamera.PlaceAtStart();
                Framing(ws.experienceCamera.Cam, out var p, out var r, out var s);
                glyph.SetPositionAndRotation(p, r);
                glyph.localScale = Vector3.one * s;
            }
        };
        SceneManager.sceneLoaded += onLoaded;

        op.allowSceneActivation = true;
        while (!op.isDone) yield return null;

        // ④ 공간 씬의 글자가 나타날 때까지 몇 프레임 겹쳐 두었다가 정리
        for (int i = 0; i < 3; i++) yield return null;
        if (glyph) Destroy(glyph.gameObject);
        yield return SceneManager.UnloadSceneAsync(starScene);
        Destroy(runner.gameObject);
    }

    // ───────── 더미 별 안내 문구 (화면 아래 가운데, 서서히 나타났다 사라짐)
    static GameObject messageCanvas;
    static Text messageText;
    static CanvasGroup messageGroup;
    static int messageToken;

    IEnumerator ShowLockedMessage()
    {
        if (messageCanvas == null)
        {
            messageCanvas = new GameObject("[별말씀] 안내 문구", typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
            var c = messageCanvas.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 500;
            var sc = messageCanvas.GetComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080);
            messageGroup = messageCanvas.GetComponent<CanvasGroup>();
            messageGroup.blocksRaycasts = false; messageGroup.interactable = false;

            var bg = new GameObject("배경", typeof(Image)).GetComponent<Image>();
            bg.transform.SetParent(messageCanvas.transform, false);
            bg.color = new Color(.02f, .04f, .1f, .65f);
            var br = bg.rectTransform;
            br.anchorMin = br.anchorMax = new Vector2(.5f, .18f);
            br.sizeDelta = new Vector2(900, 150);

            messageText = new GameObject("문구", typeof(Text)).GetComponent<Text>();
            messageText.transform.SetParent(bg.transform, false);
            var tr = messageText.rectTransform;
            tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one; tr.offsetMin = tr.offsetMax = Vector2.zero;
            messageText.alignment = TextAnchor.MiddleCenter;
            messageText.fontSize = 40; messageText.lineSpacing = 1.2f;
            messageText.color = new Color(1f, .96f, .85f);
            Font f = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "맑은 고딕", "Apple SD Gothic Neo", "Arial" }, 40);
            messageText.font = f;
        }
        int token = ++messageToken;
        messageText.text = lockedMessage;
        messageCanvas.SetActive(true);

        for (float t = 0; t < .3f; t += Time.deltaTime) { messageGroup.alpha = t / .3f; yield return null; }
        messageGroup.alpha = 1;
        yield return new WaitForSeconds(messageSeconds);
        if (token != messageToken) yield break;      // 그 사이 다른 별을 또 잡았으면 그쪽에 맡김
        for (float t = 0; t < .5f; t += Time.deltaTime) { messageGroup.alpha = 1 - t / .5f; yield return null; }
        if (token == messageToken) messageCanvas.SetActive(false);
    }

    class Runner : MonoBehaviour { }
}
