using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// [별말씀] 오프닝 흐름 (직접 만든 화면용)
//   검은 화면에서 밝아짐 → 등장 순서대로 하나씩 나타남 → [시작하기] → 어두워짐 → 영상 → 어두워짐 → 다음 씬
//   화면 모양은 Hierarchy에서 직접 만들고, 이 스크립트에는 칸만 연결하면 됨
public class OpeningFlow : MonoBehaviour
{
    [System.Serializable]
    public class IntroItem
    {
        public CanvasGroup item;          // 나타날 것 (로고, 문구, 버튼 …)
        [Tooltip("화면이 밝아지기 시작한 뒤 몇 초 후에 나타날지")] public float delay = 0.3f;
        [Tooltip("나타나는 데 걸리는 시간")] public float duration = 1.2f;
        [Tooltip("아래에서 얼마나 떠오를지 (0이면 제자리)")] public float rise = 0f;
        [Range(0f, 1f)] public float targetAlpha = 1f;
    }

    [Header("연결")]
    [Tooltip("로고·문구·버튼이 다 들어 있는 부모 (CanvasGroup)")] public CanvasGroup startScreen;
    public Button startButton;
    [Tooltip("화면 전체를 덮는 검은 Image (맨 아래 자식 = 맨 위에 그려짐)")] public Image fade;
    [Tooltip("영상 중 '건너뛰기' 안내 (선택)")] public CanvasGroup skipHint;
    [Tooltip("Main Camera에 붙인 Video Player (영상 없으면 비워 두기)")] public VideoPlayer videoPlayer;

    [Header("등장 순서")]
    public List<IntroItem> intro = new List<IntroItem>();

    [Header("설정")]
    public string nextSceneName = "별우주";
    public bool spaceToStart = true;
    public bool allowSkip = true;
    public float fadeInTime = 1.4f;
    public float fadeOutTime = 1.0f;

    enum State { Intro, Ready, Starting, Playing, Leaving }
    State state = State.Intro;

    void Start()
    {
        if (startButton) startButton.onClick.AddListener(StartOpening);
        if (skipHint) skipHint.alpha = 0f;
        if (startScreen) startScreen.blocksRaycasts = false;

        if (videoPlayer && videoPlayer.clip)
        {
            videoPlayer.playOnAwake = false;
            videoPlayer.isLooping = false;
            videoPlayer.loopPointReached += _ => GoNext();
            videoPlayer.Prepare();
        }
        else videoPlayer = null;

        StartCoroutine(IntroSeq());
    }

    IEnumerator IntroSeq()
    {
        var from = new Vector2[intro.Count];
        for (int i = 0; i < intro.Count; i++)
        {
            if (!intro[i].item) continue;
            intro[i].item.alpha = 0f;
            var rt = (RectTransform)intro[i].item.transform;
            from[i] = rt.anchoredPosition;
            rt.anchoredPosition = from[i] - new Vector2(0, intro[i].rise);
        }

        float end = fadeInTime;
        foreach (var it in intro) end = Mathf.Max(end, it.delay + it.duration);

        float t = 0f;
        while (t < end)
        {
            t += Time.deltaTime;
            if (fade) fade.color = new Color(0, 0, 0, 1f - Ease(t / fadeInTime));
            for (int i = 0; i < intro.Count; i++)
            {
                var it = intro[i];
                if (!it.item) continue;
                float k = Ease((t - it.delay) / Mathf.Max(0.01f, it.duration));
                it.item.alpha = k * it.targetAlpha;
                ((RectTransform)it.item.transform).anchoredPosition = from[i] - new Vector2(0, it.rise * (1f - k));
            }
            yield return null;
        }
        if (fade) fade.color = Color.clear;
        if (startScreen) startScreen.blocksRaycasts = true;
        state = State.Ready;
    }

    void Update()
    {
        if (state == State.Ready && spaceToStart && KeyStart()) StartOpening();
        else if (state == State.Playing && allowSkip && KeySkip()) GoNext();
    }

    public void StartOpening()
    {
        if (state != State.Ready) return;
        StartCoroutine(StartSeq());
    }

    IEnumerator StartSeq()
    {
        state = State.Starting;
        if (startScreen) startScreen.blocksRaycasts = false;

        float t = 0f;
        while (t < fadeOutTime)
        {
            t += Time.deltaTime;
            float k = Ease(t / fadeOutTime);
            if (startScreen) startScreen.alpha = 1f - k;
            if (fade) fade.color = new Color(0, 0, 0, k);
            yield return null;
        }

        if (!videoPlayer) { LoadNext(); yield break; }

        float wait = 0f;
        while (!videoPlayer.isPrepared && wait < 5f) { wait += Time.deltaTime; yield return null; }
        videoPlayer.Play();
        wait = 0f;
        while (videoPlayer.frame < 1 && wait < 2f) { wait += Time.deltaTime; yield return null; }
        if (startScreen) startScreen.gameObject.SetActive(false);
        state = State.Playing;

        t = 0f;
        while (t < 0.7f)
        {
            t += Time.deltaTime;
            if (fade) fade.color = new Color(0, 0, 0, 1f - Ease(t / 0.7f));
            yield return null;
        }

        if (skipHint && allowSkip)
        {
            yield return new WaitForSeconds(1.2f);
            t = 0f;
            while (t < 0.6f) { t += Time.deltaTime; skipHint.alpha = Mathf.Clamp01(t / 0.6f) * 0.5f; yield return null; }
        }
    }

    void GoNext()
    {
        if (state == State.Leaving) return;
        StopAllCoroutines();
        StartCoroutine(LeaveSeq());
    }

    IEnumerator LeaveSeq()
    {
        state = State.Leaving;
        float t = 0f, a0 = fade ? fade.color.a : 0f, s0 = skipHint ? skipHint.alpha : 0f;
        while (t < 0.7f)
        {
            t += Time.deltaTime;
            float k = Ease(t / 0.7f);
            if (fade) fade.color = new Color(0, 0, 0, Mathf.Lerp(a0, 1f, k));
            if (skipHint) skipHint.alpha = Mathf.Lerp(s0, 0f, k);
            yield return null;
        }
        if (videoPlayer) videoPlayer.Stop();
        LoadNext();
    }

    void LoadNext()
    {
        if (Application.CanStreamedLevelBeLoaded(nextSceneName)) SceneManager.LoadScene(nextSceneName);
        else Debug.LogWarning($"[오프닝] '{nextSceneName}' 씬이 Build Profiles 씬 목록에 없어요");
    }

    bool KeyStart()
    {
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        return k != null && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame);
#else
        return Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return);
#endif
    }

    bool KeySkip()
    {
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        return k != null && (k.spaceKey.wasPressedThisFrame || k.escapeKey.wasPressedThisFrame);
#else
        return Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Escape);
#endif
    }

    static float Ease(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }
}
