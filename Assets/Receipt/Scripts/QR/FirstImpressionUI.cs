using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// [역할] 체험 6단계(첫인상 남기기) → 7단계(QR 영수증) — 말씀이가 묻는 두 장면
//   장면 1  말씀이: "이 말, 처음 들었을 때 어땠어?"  → 느낌 3개 고르기 (고를 때마다 말씀이가 반응)
//   장면 2  말씀이: "이 말을 한마디로 하면?"        → 한마디 입력 (넘어가기 가능)
//   결과    단어·뜻·고른 느낌·한마디 + QR → Space / ESC 로 우주로
//   화면 전체를 코드로 만든다. 씬에 이 스크립트 하나 붙이고 폰트만 넣으면 됨.
//   다른 조원은 예전처럼 Open("단어", "뜻")만 호출하면 된다. (호출 방법 그대로)
public class FirstImpressionUI : MonoBehaviour
{
    [Serializable]
    public class Feeling
    {
        public string name;
        public Color color;
    }

    [Serializable]
    public class Reaction
    {
        public string feeling;
        public MalsseumiFace face;
        public MalsseumiMove move;
        [Tooltip("이 느낌을 골랐을 때 말씀이가 하는 말")] public string line;
        [Tooltip("이 느낌 전용 말씀이 그림 (비우면 Resources/Malsseumi/feel_○○.png → 그것도 없으면 표정 그림)")] public Sprite sprite;
    }

    // 느낌 → Resources/Malsseumi 안의 그림 파일 이름
    static readonly Dictionary<string, string> FeelFile = new Dictionary<string, string>
    {
        { "설렘", "feel_flutter" }, { "가벼움", "feel_light" }, { "서늘함", "feel_chilly" }, { "쓸쓸함", "feel_lonely" }, { "풍성함", "feel_full" },
        { "날카로움", "feel_sharp" }, { "정겨움", "feel_warm" }, { "생동감", "feel_lively" }, { "아늑함", "feel_cozy" }, { "고요함", "feel_calm" },
    };
    readonly Dictionary<string, Sprite> _feelSprites = new Dictionary<string, Sprite>();

    [Header("연결")]
    public ReceiptManager receiptManager;
    [Tooltip("한글이 들어 있는 TMP 폰트 에셋 (필수). 예) Pretendard-Regular SDF")]
    public TMP_FontAsset font;
    [Tooltip("굵은 글씨용 폰트 (선택). 비우면 font를 굵게 처리")]
    public TMP_FontAsset boldFont;

    [Header("테스트")]
    public bool openOnStart = true;
    public string testWord = "윤슬";
    public string testMeaning = "햇빛이나 달빛에 비치어 반짝이는 잔물결";

    [Header("설정")]
    public int requiredCount = 3;
    public int maxChars = 30;
    [Tooltip("QR이 뜬 뒤 아무도 키를 안 누르면 몇 초 후 우주로 돌아갈지 (0이면 자동으로 안 돌아감)")]
    public float resetAfterSeconds = 60f;

    [Header("단어 뒤 빛")]
    public bool showWordGlow = true;
    [Range(0f, 0.5f)] public float wordGlowAlpha = 0.12f;

    [Tooltip("느낌 단어와 색. 여기 순서대로 5개씩 2줄로 배치된다\n(코드 기본값으로 되돌리려면 컴포넌트 ⋮ → 느낌 목록 기본값으로)")]
    public List<Feeling> feelings = DefaultFeelings();

    [Header("말씀이 그림 (배경 지운 PNG → Texture Type: Sprite (2D and UI))")]
    [Tooltip("비워 두면 Assets/Receipt/Resources/Malsseumi/ 안의 그림을 씀. 느낌별 그림은 아래 말씀이 반응 목록에")] public Sprite malsseumiDefault;
    public Sprite malsseumiHappy;
    public Sprite malsseumiSurprised;
    public Sprite malsseumiSad;
    public Sprite malsseumiMoved;

    [Header("말씀이 반응 (느낌 단어마다 표정·몸짓·대사)")]
    public List<Reaction> reactions = DefaultReactions();

    [Header("한마디")]
    [Tooltip("입력칸이 비어 있을 때 보이는 예시")] public string placeholderText = "예) 바람에 날리는 빨래 같아";
    [Tooltip("'그냥 넘어갈래' 버튼 보이기")] public bool allowSkip = true;
    [Tooltip("이 말이 들어 있으면 ●로 가려서 저장")] public List<string> bannedWords = DefaultBanned();

    [Header("손 인식")]
    [Tooltip("손(커서)을 버튼 위에 이 시간(초)만큼 올려 두면 선택. 0이면 끄고 클릭만")]
    public float dwellSeconds = 0f;

    [Header("말씨 효과")]
    [Tooltip("말풍선 글자가 한 글자씩 나오는 속도 (초당 글자 수, 0이면 한 번에)")]
    public float typeSpeed = 28f;

    static List<Feeling> DefaultFeelings() => new List<Feeling>
    {
        F("설렘", "#F58FB1"), F("가벼움", "#BFE3F7"), F("서늘함", "#7FA8E8"), F("쓸쓸함", "#9B8FD9"), F("풍성함", "#F5B04A"),
        F("날카로움", "#5FD0DC"), F("정겨움", "#F2A07B"), F("생동감", "#8FDB6F"), F("아늑함", "#E8C27A"), F("고요함", "#6E7FE0"),
    };

    static List<Reaction> DefaultReactions() => new List<Reaction>
    {
        R("설렘", MalsseumiFace.웃음, MalsseumiMove.통통, "두근두근! 나도 설레!"),
        R("가벼움", MalsseumiFace.웃음, MalsseumiMove.둥실, "몸이 둥실 떠오르는 것 같아~"),
        R("서늘함", MalsseumiFace.놀람, MalsseumiMove.부르르, "으슬으슬… 나도 몸이 떨려!"),
        R("쓸쓸함", MalsseumiFace.시무룩, MalsseumiMove.축처짐, "조금 외로운 느낌이구나…"),
        R("풍성함", MalsseumiFace.감동, MalsseumiMove.몽글, "마음이 가득 차오르는 느낌!"),
        R("날카로움", MalsseumiFace.놀람, MalsseumiMove.부르르, "앗, 따끔해!"),
        R("정겨움", MalsseumiFace.웃음, MalsseumiMove.몽글, "헤헤, 포근하고 정다워"),
        R("생동감", MalsseumiFace.웃음, MalsseumiMove.통통, "와! 힘이 막 솟아나!"),
        R("아늑함", MalsseumiFace.감동, MalsseumiMove.몽글, "폭 안기고 싶은 느낌이야"),
        R("고요함", MalsseumiFace.기본, MalsseumiMove.둥실, "쉿… 조용하고 차분해"),
    };

    static List<string> DefaultBanned() => new List<string>
    {
        "시발", "씨발", "씨빨", "ㅅㅂ", "ㅆㅂ", "병신", "ㅂㅅ", "좆", "존나", "졸라", "개새", "새끼", "ㅅㄲ", "미친놈", "미친년", "꺼져", "닥쳐", "fuck", "shit",
    };

    // 씬에 이미 저장된 옛 목록을 코드의 새 목록으로 바꿀 때 (Play 멈춘 상태에서 누르고 Ctrl+S)
    [ContextMenu("느낌 목록 기본값으로")]
    void ResetFeelingsToDefault()
    {
#if UNITY_EDITOR
        UnityEditor.Undo.RecordObject(this, "느낌 목록 기본값");
#endif
        feelings = DefaultFeelings();
#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(this);
#endif
    }

    [ContextMenu("말씀이 반응 기본값으로")]
    void ResetReactionsToDefault()
    {
#if UNITY_EDITOR
        UnityEditor.Undo.RecordObject(this, "말씀이 반응 기본값");
#endif
        reactions = DefaultReactions();
#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(this);
#endif
    }

    public event Action Finished; // 체험 끝 → 우주 화면으로 돌아가기

    // ===== 색 (말씀이 별 모자에서 가져옴) =====
    static readonly Color C_SKY_TOP = Hex("#14113A");
    static readonly Color C_SKY_BOT = Hex("#2E2A5E");
    static readonly Color C_CREAM = Hex("#FFFBF2");
    static readonly Color C_INK = Hex("#4A3A5E");          // 말씀이 눈동자 색 = 글자 색
    static readonly Color C_INK_SUB = Hex("#7A7192");
    static readonly Color C_LIGHT = Hex("#F4F1FF");
    static readonly Color C_LIGHT_SUB = Hex("#B9B4DA");
    static readonly Color C_HOOD_Y = Hex("#FCE89A");
    static readonly Color C_HOOD_B = Hex("#C9E2F5");
    static readonly Color C_HOOD_V = Hex("#D9C6F2");
    static readonly Color C_HOOD_P = Hex("#F8BFD8");
    static readonly Color C_LEAF = Hex("#C9DDB8");
    static readonly Color C_GOLD = Hex("#FFD86B");
    static readonly Color C_RED = Hex("#FF6B7D");

    const float SW = 1920f, SH = 1080f;

    enum State { Hidden, Feel, Line, Sending, Result }
    State _state = State.Hidden;

    class Chip
    {
        public Feeling f;
        public RectTransform rt;
        public Image glow, bg, line, star, ring;
        public TextMeshProUGUI label;
        public bool on;
    }

    readonly List<Chip> _chips = new List<Chip>();
    readonly List<Chip> _selected = new List<Chip>();
    readonly List<Image> _slots = new List<Image>();

    string _word, _meaning, _impression;
    CanvasGroup _panelGroup, _feelGroup, _lineGroup, _resultGroup, _nextGroup, _submitGroup;
    TextMeshProUGUI _wordBadge, _bubbleText, _counterText, _charCount, _resultWord, _resultMeaning, _resultLine, _qrStatus;
    RectTransform _badgeRt, _pickedRow, _resultChipRow, _bubbleRt;
    Image _wordGlow;
    TMP_InputField _input;
    Image _inputLine;
    Button _next, _submit;
    RawImage _qrImage;
    MalsseumiReaction _mal;
    bool _receiptReady;
    Coroutine _countdown, _typing;
    Sprite _star, _starLine, _ringSprite;

    // ================================================================
    void Start()
    {
        if (!font) { Debug.LogError("[별말씀] FirstImpressionUI: 한글 TMP 폰트를 넣어 주세요"); enabled = false; return; }
#if UNITY_EDITOR
        // 에디터에서 플레이하면 Dynamic 폰트 파일(Pretendard SDF.asset)에 새 글자가 쌓여서
        // git에 폰트 변경이 계속 뜸 → 플레이 동안만 쓰는 '복사본 폰트'로 바꿔 씀. 원본 파일은 안 바뀜. (빌드엔 영향 없음)
        font = PlayCopy(font);
        if (boldFont) boldFont = PlayCopy(boldFont);
#endif
        if (!receiptManager) { Debug.LogError("[별말씀] FirstImpressionUI: ReceiptManager를 연결해 주세요"); enabled = false; return; }

        Build();
        SyncFeelingColors();

        receiptManager.onReceiptReady.AddListener(OnReceiptReady);
        receiptManager.onReceiptFailed.AddListener(OnReceiptFailed);

        _panelGroup.alpha = 0f;
        _panelGroup.blocksRaycasts = false;
        if (openOnStart) Open(testWord, testMeaning);
    }

    // ===== 외부에서 부르는 함수 (예전과 같음) =====
    public void Open(string word, string meaning)
    {
        StopAllCoroutines();
        _countdown = null;
        _typing = null;
        _word = word;
        _meaning = meaning;
        _impression = "";
        _receiptReady = false;

        _wordBadge.text = word;
        FitBadge();

        foreach (var c in _chips) { c.on = false; c.rt.localScale = Vector3.one; UpdateChip(c); }
        _selected.Clear();
        _input.text = "";
        receiptManager.qr.Hide();
        _qrImage.gameObject.SetActive(false);

        SetGroup(_feelGroup, 1f);
        SetGroup(_lineGroup, 0f);
        SetGroup(_resultGroup, 0f);

        _state = State.Feel;
        _mal.SetFace(MalsseumiFace.기본);
        _mal.Play(MalsseumiMove.통통);
        Say($"‘{word}’ 별이 다시 빛나!\n<size=78%>이 말, 처음 들었을 때 어땠어? 느낌 {requiredCount}개를 골라 줘</size>");
        RefreshState();
        StartCoroutine(Fade(_panelGroup, 1f, 0.6f));
    }

    public void Close()
    {
        if (_state == State.Hidden) return;
        _state = State.Hidden;
        StopAllCoroutines();
        StartCoroutine(CloseRoutine());
    }

    IEnumerator CloseRoutine()
    {
        yield return Fade(_panelGroup, 0f, 0.6f);
        receiptManager.qr.Hide();
        Finished?.Invoke();
    }

    // ===== 상태 =====
    void RefreshState()
    {
        int n = _selected.Count;
        _counterText.text = $"고른 느낌  <b>{n}</b> / {requiredCount}";
        _counterText.color = n == requiredCount ? C_HOOD_P : C_LIGHT_SUB;
        for (int i = 0; i < _slots.Count; i++)
        {
            bool filled = i < n;
            _slots[i].sprite = filled ? _star : _starLine;
            _slots[i].color = filled ? (i < _selected.Count ? Color.Lerp(_selected[i].f.color, Color.white, 0.15f) : C_GOLD) : C_LIGHT_SUB;
        }

        bool feelReady = n == requiredCount && _state == State.Feel;
        _next.interactable = feelReady;
        _nextGroup.alpha = feelReady ? 1f : 0.3f;

        _charCount.text = $"{_input.text.Length} / {maxChars}";
        bool lineReady = _state == State.Line && _input.text.Trim().Length > 0;
        _submit.interactable = lineReady;
        _submitGroup.alpha = lineReady ? 1f : 0.35f;
    }

    // ----- 장면 1: 느낌 고르기 -----
    void Toggle(Chip ch)
    {
        if (_state != State.Feel) return;
        if (ch.on)
        {
            ch.on = false;
            _selected.Remove(ch);
            _mal.SetFace(MalsseumiFace.기본);
            _mal.Play(MalsseumiMove.끄덕);
            Say("앗, 다시 고를래? 천천히 골라도 돼");
        }
        else
        {
            if (_selected.Count >= requiredCount)
            {
                StartCoroutine(Shake(_counterText.rectTransform));
                _mal.Play(MalsseumiMove.끄덕);
                Say($"벌써 {requiredCount}개 다 골랐어! 바꾸고 싶으면 하나를 먼저 빼 줘");
                return;
            }
            ch.on = true;
            _selected.Add(ch);
            React(ch.f.name);
        }
        UpdateChip(ch);
        StartCoroutine(Pop(ch.rt));
        RefreshState();
        if (_selected.Count == requiredCount) StartCoroutine(Pop(_next.transform as RectTransform));
    }

    void React(string feeling)
    {
        var r = reactions.Find(x => x.feeling == feeling);
        string line = r != null && !string.IsNullOrEmpty(r.line) ? r.line : $"‘{feeling}’… 그런 느낌이구나!";
        var face = r != null ? r.face : MalsseumiFace.웃음;
        if (_feelSprites.TryGetValue(feeling, out var spr)) _mal.SetSprite(spr, face);
        else _mal.SetFace(face);
        _mal.Play(r != null ? r.move : MalsseumiMove.통통);
        int left = requiredCount - _selected.Count;
        string tail = left > 0 ? $"\n<size=78%>{left}개 더 골라 줘</size>" : "\n<size=78%>좋아, 다 골랐어! 다음으로 가 볼까?</size>";
        Say(line + tail);
    }

    void GoLine()
    {
        if (_state != State.Feel || _selected.Count != requiredCount) return;
        _state = State.Line;
        BuildPickedRow(_pickedRow, 150f, 56f, 24f);
        StartCoroutine(Fade(_feelGroup, 0f, 0.35f));
        StartCoroutine(FadeInLater(_lineGroup, 0.25f));
        _mal.SetFace(MalsseumiFace.웃음);
        _mal.Play(MalsseumiMove.둥실);
        Say("고마워! 마지막으로 하나만 더.\n<size=78%>이 말을 한마디로 하면?</size>");
        RefreshState();
        StartCoroutine(FocusInputLater());
    }

    void BackToFeel()
    {
        if (_state != State.Line) return;
        _state = State.Feel;
        _input.DeactivateInputField();
        StartCoroutine(Fade(_lineGroup, 0f, 0.3f));
        StartCoroutine(FadeInLater(_feelGroup, 0.2f));
        _mal.SetFace(MalsseumiFace.기본);
        _mal.Play(MalsseumiMove.끄덕);
        Say("좋아, 느낌을 다시 골라 보자!");
        RefreshState();
    }

    IEnumerator FocusInputLater()
    {
        yield return new WaitForSecondsRealtime(0.45f);
        if (_state == State.Line) _input.ActivateInputField();
    }

    // ----- 장면 2: 한마디 -----
    void OnSubmitLine()
    {
        if (_state != State.Line) return;
        string text = _input.text.Trim();
        if (text.Length == 0) return;
        Send(CleanWords(text), false);
    }

    void OnSkip()
    {
        if (_state != State.Line) return;
        Send("", true);
    }

    void Send(string impression, bool skipped)
    {
        _state = State.Sending;
        _impression = impression;
        _input.DeactivateInputField();
        RefreshState();

        var names = new string[_selected.Count];
        for (int i = 0; i < _selected.Count; i++) names[i] = _selected[i].f.name;

        _mal.SetFace(MalsseumiFace.감동);
        _mal.Play(MalsseumiMove.몽글);
        Say(skipped ? "괜찮아! 느낌만으로도 충분해.\n<size=78%>우주에 새겨 둘게…</size>"
                    : $"“<noparse>{impression}</noparse>”\n<size=78%>… 우주에 새겨 둘게!</size>");

        FillResult(names);
        _qrStatus.text = "영수증을 만드는 중…";
        _qrStatus.color = C_LIGHT_SUB;

        receiptManager.qr.target = _qrImage;
        receiptManager.Submit(_word, _meaning, _impression, names);
        StartCoroutine(ShowResult());
    }

    IEnumerator ShowResult()
    {
        yield return new WaitForSecondsRealtime(1.3f);
        if (_state != State.Sending && _state != State.Result) yield break;
        if (_state == State.Sending) _state = State.Result;
        StartCoroutine(Fade(_lineGroup, 0f, 0.4f));
        yield return new WaitForSecondsRealtime(0.25f);
        StartCoroutine(Fade(_resultGroup, 1f, 0.6f));
        _mal.SetFace(MalsseumiFace.감동);
        _mal.Play(MalsseumiMove.통통);
        Say($"고마워! 네 덕분에 ‘{_word}’ 별이 다시 빛나.\n<size=78%>QR을 찍으면 나만의 영수증을 받을 수 있어</size>");
    }

    void FillResult(string[] names)
    {
        _resultWord.text = _word;
        _resultMeaning.text = string.IsNullOrEmpty(_meaning) ? "" : _meaning;
        _resultLine.text = string.IsNullOrEmpty(_impression)
            ? $"<color=#{ColorUtility.ToHtmlStringRGB(C_INK_SUB)}><size=80%>(한마디는 남기지 않았어요)</size></color>"
            : $"“<noparse>{_impression}</noparse>”";
        BuildPickedRow(_resultChipRow, 140f, 52f, 22f);
    }

    void OnReceiptReady(string url)
    {
        if (_state != State.Result && _state != State.Sending) return;
        _receiptReady = true;
        _qrStatus.text = BackHint(0);
        if (_countdown != null) StopCoroutine(_countdown);
        if (resetAfterSeconds > 0f) _countdown = StartCoroutine(Countdown());
    }

    // QR이 뜬 뒤 Space / ESC → 바로 우주로
    void Update()
    {
        if (_state == State.Result && _receiptReady && BackPressed()) Close();
    }

    static bool BackPressed()
    {
#if ENABLE_INPUT_SYSTEM
        var kb = Keyboard.current;
        if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame)) return true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Escape)) return true;
#endif
        return false;
    }

    string BackHint(int secondsLeft)
    {
        string key = $"<color=#{ColorUtility.ToHtmlStringRGB(C_LIGHT)}><b>Space</b></color>를 누르면 우주로 돌아가요";
        return secondsLeft > 0 ? $"{key}  <size=80%>({secondsLeft})</size>" : key;
    }

    void OnReceiptFailed()
    {
        if (_state != State.Result && _state != State.Sending) return;
        StopAllCoroutines();
        _typing = null;
        _state = State.Line;
        SetGroup(_resultGroup, 0f);
        SetGroup(_feelGroup, 0f);
        SetGroup(_lineGroup, 1f);
        _mal.SetFace(MalsseumiFace.시무룩);
        _mal.Play(MalsseumiMove.축처짐);
        Say("앗, 우주에 닿지 않았어…\n<size=78%>‘남기기’를 한 번만 다시 눌러 줄래?</size>");
        if (string.IsNullOrEmpty(_impression)) _input.text = "";
        RefreshState();
        _counterText.color = C_RED;
    }

    IEnumerator Countdown()
    {
        float left = resetAfterSeconds;
        while (left > 0f)
        {
            _qrStatus.text = BackHint(Mathf.CeilToInt(left));
            yield return new WaitForSecondsRealtime(1f);
            left -= 1f;
        }
        Close();
    }

    // 금지어 → ●
    string CleanWords(string s)
    {
        if (bannedWords == null) return s;
        string lower = s.ToLowerInvariant();
        var sb = new StringBuilder(s);
        foreach (var w in bannedWords)
        {
            if (string.IsNullOrEmpty(w)) continue;
            string lw = w.ToLowerInvariant();
            int i = lower.IndexOf(lw, StringComparison.Ordinal);
            while (i >= 0)
            {
                for (int k = 0; k < lw.Length && i + k < sb.Length; k++) sb[i + k] = '●';
                i = lower.IndexOf(lw, i + lw.Length, StringComparison.Ordinal);
            }
        }
        return sb.ToString();
    }

    // ReceiptManager의 행성 색을 이 화면의 느낌 색과 똑같이 맞춘다
    void SyncFeelingColors()
    {
        var list = new List<FeelingColor>();
        foreach (var f in feelings)
        {
            Color.RGBToHSV(f.color, out float h, out _, out _);
            list.Add(new FeelingColor { feeling = f.name, hue = h * 360f });
        }
        receiptManager.feelingColors = list;
    }

    // ----- 말풍선 (한 글자씩) -----
    void Say(string text)
    {
        if (_typing != null) StopCoroutine(_typing);
        _bubbleText.text = text;
        if (typeSpeed <= 0f || !isActiveAndEnabled) { _bubbleText.maxVisibleCharacters = 99999; return; }
        _typing = StartCoroutine(TypeRoutine());
    }

    IEnumerator TypeRoutine()
    {
        _bubbleText.maxVisibleCharacters = 0;
        _bubbleText.ForceMeshUpdate();
        int total = _bubbleText.textInfo.characterCount;
        float shown = 0f;
        StartCoroutine(Pop(_bubbleRt, 0.03f));
        while (shown < total)
        {
            shown += Time.unscaledDeltaTime * typeSpeed;
            _bubbleText.maxVisibleCharacters = Mathf.Min(total, Mathf.CeilToInt(shown));
            yield return null;
        }
        _bubbleText.maxVisibleCharacters = 99999;
        _typing = null;
    }

    // ================================================================
    // 화면 만들기
    // ================================================================
    void Build()
    {
        if (EventSystem.current == null)
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
#else
            Debug.LogWarning("[별말씀] EventSystem이 없어요. Hierarchy 우클릭 → UI → Event System 을 추가해 주세요");
#endif
        }

        _star = StarSprite(false);
        _starLine = StarSprite(true);
        _ringSprite = Ring(40, 6f);

        // Canvas
        var canvasGo = new GameObject("FirstImpressionCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(SW, SH);
        scaler.matchWidthOrHeight = 0.5f;

        // 화면 전체 (1920 x 1080 기준, 왼쪽 위가 0,0)
        var stage = NewRect("Stage", canvasGo.transform);
        stage.anchorMin = stage.anchorMax = stage.pivot = new Vector2(0.5f, 0.5f);
        stage.sizeDelta = new Vector2(SW, SH);
        _panelGroup = stage.gameObject.AddComponent<CanvasGroup>();

        // 밤하늘 배경 (영수증 씬 뒤가 무엇이든 같은 분위기로)
        var sky = NewImage("Sky", stage, VerticalGradient(C_SKY_TOP, C_SKY_BOT), Color.white, false);
        Stretch(sky.rectTransform, -400, -400, -400, -400);
        BuildStars(stage);

        BuildMalsseumi(stage);
        BuildBubble(stage);
        BuildFeelScene(stage);
        BuildLineScene(stage);
        BuildResultScene(stage);

        SetGroup(_feelGroup, 0f);
        SetGroup(_lineGroup, 0f);
        SetGroup(_resultGroup, 0f);
    }

    void BuildMalsseumi(RectTransform stage)
    {
        // 발밑 그림자 + 뒤쪽 은은한 빛
        var glow = NewImage("MalGlow", stage, Soft(120, 120), new Color(C_HOOD_V.r, C_HOOD_V.g, C_HOOD_V.b, 0.22f), true);
        Place(glow.rectTransform, 40, 260, 680, 660);
        var shadow = NewImage("MalShadow", stage, Circle(60), new Color(0f, 0f, 0f, 0.28f), false);
        Place(shadow.rectTransform, 220, 905, 320, 40);

        var root = NewRect("Malsseumi", stage);
        Place(root, 60, 290, 640, 640); // 그림은 정사각형(1024x1024), 발이 아래쪽
        var img = NewImage("Image", root, null, Color.white, false);
        Stretch(img.rectTransform, 0, 0, 0, 0);
        img.preserveAspect = true;

        _mal = root.gameObject.AddComponent<MalsseumiReaction>();
        _mal.image = img;
        // 순서: 인스펙터에 넣은 그림 → Assets/Receipt/Resources/Malsseumi/ 안의 캐릭터 시트 그림 → 코드로 그린 임시 그림
        //   기본 = default, 감동 = moved, 나머지 표정은 느낌 그림을 빌려 씀 (웃음=설렘, 놀람=날카로움, 시무룩=쓸쓸함)
        Sprite def = Face(malsseumiDefault, "default", MalsseumiFace.기본, null);
        _mal.faces = new Sprite[]
        {
            def,
            Face(malsseumiHappy, "feel_flutter", MalsseumiFace.웃음, def),
            Face(malsseumiSurprised, "feel_sharp", MalsseumiFace.놀람, def),
            Face(malsseumiSad, "feel_lonely", MalsseumiFace.시무룩, def),
            Face(malsseumiMoved, "moved", MalsseumiFace.감동, def),
        };

        // 느낌마다 전용 그림
        _feelSprites.Clear();
        foreach (var f in feelings)
        {
            var r = reactions.Find(x => x.feeling == f.name);
            Sprite s = r != null && r.sprite ? r.sprite : null;
            if (!s && FeelFile.TryGetValue(f.name, out var file)) s = Face(null, file, MalsseumiFace.기본, null, false);
            if (s) _feelSprites[f.name] = s;
        }
        _mal.Capture();
        _mal.SetFace(MalsseumiFace.기본);
    }

    static Sprite Face(Sprite assigned, string resName, MalsseumiFace face, Sprite fallback, bool placeholder = true)
    {
        if (assigned) return assigned;
        var tex = Resources.Load<Texture2D>("Malsseumi/" + resName);
        if (tex) return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0f), 100f);
        if (fallback) return fallback;
        return placeholder ? MalsseumiReaction.Placeholder(face) : null;
    }

    void BuildBubble(RectTransform stage)
    {
        // 단어 이름표 (말풍선 위)
        _badgeRt = NewRect("WordBadge", stage);
        Place(_badgeRt, 640, 64, 260, 64);
        _wordGlow = NewImage("Glow", _badgeRt, Soft(32, 36), new Color(C_HOOD_Y.r, C_HOOD_Y.g, C_HOOD_Y.b, wordGlowAlpha * 2.5f), true);
        Stretch(_wordGlow.rectTransform, -36, -36, -36, -36);
        _wordGlow.gameObject.SetActive(showWordGlow);
        var badgeBg = NewImage("Bg", _badgeRt, GradientPill(260, 64, C_HOOD_Y, C_HOOD_P), Color.white, false);
        Stretch(badgeBg.rectTransform, 0, 0, 0, 0);
        var badgeStar = NewImage("Star", _badgeRt, _star, Color.white, false);
        badgeStar.rectTransform.anchorMin = badgeStar.rectTransform.anchorMax = new Vector2(0f, 0.5f);
        badgeStar.rectTransform.pivot = new Vector2(0f, 0.5f);
        badgeStar.rectTransform.sizeDelta = new Vector2(30, 30);
        badgeStar.rectTransform.anchoredPosition = new Vector2(22, 0);
        _wordBadge = NewText("Word", _badgeRt, "", 32, C_INK, TextAlignmentOptions.MidlineLeft, true);
        Stretch(_wordBadge.rectTransform, 62, 0, 20, 0);

        // 말씀이 말풍선
        _bubbleRt = NewRect("Bubble", stage);
        Place(_bubbleRt, 640, 140, 1180, 160);
        var tail = NewImage("Tail", _bubbleRt, TailSprite(), C_CREAM, false);
        tail.rectTransform.anchorMin = tail.rectTransform.anchorMax = new Vector2(0f, 0f);
        tail.rectTransform.pivot = new Vector2(1f, 0f);
        tail.rectTransform.sizeDelta = new Vector2(70, 60);
        tail.rectTransform.anchoredPosition = new Vector2(26, 6);
        var bg = NewImage("Bg", _bubbleRt, RoundFill(40), C_CREAM, true);
        Stretch(bg.rectTransform, 0, 0, 0, 0);
        var line = NewImage("Line", _bubbleRt, RoundLine(40, 3f), C_HOOD_V, true);
        Stretch(line.rectTransform, 0, 0, 0, 0);
        _bubbleText = NewText("Text", _bubbleRt, "", 40, C_INK, TextAlignmentOptions.MidlineLeft, true);
        _bubbleText.lineSpacing = -6;
        _bubbleText.enableAutoSizing = true;
        _bubbleText.fontSizeMax = 40;
        _bubbleText.fontSizeMin = 26;
        Stretch(_bubbleText.rectTransform, 52, 18, 44, 18);
    }

    void FitBadge()
    {
        _wordBadge.ForceMeshUpdate();
        float w = Mathf.Clamp(_wordBadge.GetPreferredValues(_wordBadge.text).x + 62f + 32f, 200f, 640f);
        _badgeRt.sizeDelta = new Vector2(w, _badgeRt.sizeDelta.y);
        var bg = _badgeRt.Find("Bg").GetComponent<Image>();
        bg.sprite = GradientPill(Mathf.RoundToInt(w), 64, C_HOOD_Y, C_HOOD_P);
    }

    // ---------- 장면 1 ----------
    void BuildFeelScene(RectTransform stage)
    {
        var g = NewRect("FeelScene", stage);
        Stretch(g, 0, 0, 0, 0);
        _feelGroup = g.gameObject.AddComponent<CanvasGroup>();

        const float x0 = 680f, y0 = 360f, chipW = 204f, chipH = 96f, gap = 20f;
        for (int i = 0; i < feelings.Count; i++)
        {
            int col = i % 5, row = i / 5;
            var chip = BuildChip(g, feelings[i], chipW, chipH);
            Place(chip.rt, x0 + col * (chipW + gap), y0 + row * (chipH + gap + 8f), chipW, chipH);
            _chips.Add(chip);
        }

        // 고른 개수: 별 칸 3개
        float sy = y0 + 2 * (chipH + gap + 8f) + 40f;
        for (int i = 0; i < requiredCount; i++)
        {
            var s = NewImage("Slot" + i, g, _starLine, C_LIGHT_SUB, false);
            Place(s.rectTransform, x0 + i * 62f, sy, 50, 50);
            _slots.Add(s);
        }
        _counterText = NewText("Counter", g, "", 26, C_LIGHT_SUB, TextAlignmentOptions.MidlineLeft);
        Place(_counterText.rectTransform, x0 + requiredCount * 62f + 18f, sy, 400, 50);

        var next = BuildPill(g, "Next", "다음으로  →", 1430, sy - 18f, 350, 88, C_HOOD_Y, C_HOOD_P, GoLine);
        _next = next.GetComponent<Button>();
        _nextGroup = next.GetComponent<CanvasGroup>();
        AddDwell(next, () => _state == State.Feel && _selected.Count == requiredCount, GoLine);
    }

    Chip BuildChip(Transform parent, Feeling f, float w, float h)
    {
        var ch = new Chip { f = f };
        ch.rt = NewRect("Chip_" + f.name, parent);

        int r = Mathf.RoundToInt(h / 2f);
        ch.glow = NewImage("Glow", ch.rt, Soft(r, 22), f.color, true);
        Stretch(ch.glow.rectTransform, -22, -22, -22, -22);
        ch.bg = NewImage("Bg", ch.rt, RoundFill(r), C_CREAM, true);
        Stretch(ch.bg.rectTransform, 0, 0, 0, 0);
        ch.bg.raycastTarget = true;
        ch.line = NewImage("Line", ch.rt, RoundLine(r, 3f), f.color, true);
        Stretch(ch.line.rectTransform, 0, 0, 0, 0);

        ch.star = NewImage("Star", ch.rt, _star, f.color, false);
        Center(ch.star.rectTransform, 30, 30);

        ch.label = NewText("Label", ch.rt, f.name, 30, C_INK, TextAlignmentOptions.MidlineLeft, true);
        var lr = ch.label.rectTransform;
        lr.anchorMin = lr.anchorMax = new Vector2(0.5f, 0.5f);
        lr.pivot = new Vector2(0f, 0.5f);
        lr.sizeDelta = new Vector2(140, h);

        ch.ring = NewImage("Dwell", ch.rt, _ringSprite, C_INK, false);
        ch.ring.type = Image.Type.Filled;
        ch.ring.fillMethod = Image.FillMethod.Radial360;
        ch.ring.fillOrigin = (int)Image.Origin360.Top;
        ch.ring.fillAmount = 0f;
        ch.ring.enabled = false;
        ch.ring.rectTransform.anchorMin = ch.ring.rectTransform.anchorMax = new Vector2(1f, 0.5f);
        ch.ring.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        ch.ring.rectTransform.sizeDelta = new Vector2(34, 34);
        ch.ring.rectTransform.anchoredPosition = new Vector2(-30, 0);

        var btn = ch.rt.gameObject.AddComponent<Button>();
        btn.transition = Selectable.Transition.None;
        btn.targetGraphic = ch.bg;
        btn.navigation = new Navigation { mode = Navigation.Mode.None };
        btn.onClick.AddListener(() => Toggle(ch));

        if (dwellSeconds > 0f)
        {
            var d = ch.rt.gameObject.AddComponent<DwellSelect>();
            d.seconds = dwellSeconds;
            d.ring = ch.ring;
            d.canUse = () => _state == State.Feel;
            d.onDwell = () => Toggle(ch);
        }

        UpdateChip(ch);
        return ch;
    }

    void UpdateChip(Chip ch)
    {
        Color c = ch.f.color;
        ch.glow.color = new Color(c.r, c.g, c.b, 0.45f);
        ch.glow.gameObject.SetActive(ch.on);
        ch.bg.color = ch.on ? Color.Lerp(Color.white, c, 0.5f) : new Color(C_CREAM.r, C_CREAM.g, C_CREAM.b, 0.94f);
        ch.line.color = ch.on ? Color.white : new Color(c.r, c.g, c.b, 0.85f);
        ch.star.color = ch.on ? Color.white : c;
        ch.star.rectTransform.sizeDelta = ch.on ? new Vector2(34, 34) : new Vector2(28, 28);
        ch.label.color = C_INK;

        // 별 + 글자 묶음을 가운데 정렬
        float labelW = ch.label.GetPreferredValues(ch.label.text).x;
        float starW = ch.star.rectTransform.sizeDelta.x;
        float total = starW + 10f + labelW;
        float x = -total / 2f;
        ch.star.rectTransform.anchoredPosition = new Vector2(x + starW / 2f, 1f);
        ch.label.rectTransform.anchoredPosition = new Vector2(x + starW + 10f, 0f);
        ch.label.rectTransform.sizeDelta = new Vector2(labelW + 4f, ch.label.rectTransform.sizeDelta.y);
    }

    // ---------- 장면 2 ----------
    void BuildLineScene(RectTransform stage)
    {
        var g = NewRect("LineScene", stage);
        Stretch(g, 0, 0, 0, 0);
        _lineGroup = g.gameObject.AddComponent<CanvasGroup>();

        var pickedLabel = NewText("PickedLabel", g, "내가 고른 느낌", 24, C_LIGHT_SUB, TextAlignmentOptions.MidlineLeft, true);
        Place(pickedLabel.rectTransform, 680, 352, 300, 36);
        _pickedRow = NewRect("Picked", g);
        Place(_pickedRow, 680, 396, 1100, 56);

        var myLabel = NewText("MyLabel", g, "나의 한마디", 24, C_LIGHT_SUB, TextAlignmentOptions.MidlineLeft, true);
        Place(myLabel.rectTransform, 680, 486, 300, 36);
        BuildInput(g, 680, 530, 1100, 120);

        float by = 712f;
        var back = BuildTextButton(g, "Back", "←  느낌 다시 고르기", 680, by, 320, 64, BackToFeel);
        AddDwell(back, () => _state == State.Line, BackToFeel);

        if (allowSkip)
        {
            var skip = BuildTextButton(g, "Skip", "그냥 넘어갈래", 1120, by, 260, 64, OnSkip);
            AddDwell(skip, () => _state == State.Line, OnSkip);
        }

        var submit = BuildPill(g, "Submit", "남기기", 1430, by - 12f, 350, 88, C_HOOD_B, C_HOOD_P, OnSubmitLine);
        _submit = submit.GetComponent<Button>();
        _submitGroup = submit.GetComponent<CanvasGroup>();
        AddDwell(submit, () => _state == State.Line && _input.text.Trim().Length > 0, OnSubmitLine);
    }

    void BuildInput(Transform parent, float x, float y, float w, float h)
    {
        var root = NewRect("Input", parent);
        Place(root, x, y, w, h);
        root.gameObject.SetActive(false); // 컴포넌트 다 붙인 뒤 켜기

        // 관객 쪽 말풍선 (꼬리는 오른쪽 아래 = 화면 앞 관객 쪽)
        var tail = NewImage("Tail", root, TailSprite(), Color.white, false);
        tail.rectTransform.anchorMin = tail.rectTransform.anchorMax = new Vector2(1f, 0f);
        tail.rectTransform.pivot = new Vector2(0f, 0f);
        tail.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
        tail.rectTransform.sizeDelta = new Vector2(64, 56);
        tail.rectTransform.anchoredPosition = new Vector2(-30, -40);

        var bg = NewImage("Bg", root, RoundFill(36), Color.white, true);
        Stretch(bg.rectTransform, 0, 0, 0, 0);
        bg.raycastTarget = true;
        _inputLine = NewImage("Line", root, RoundLine(36, 3f), C_HOOD_P, true);
        Stretch(_inputLine.rectTransform, 0, 0, 0, 0);

        var area = NewRect("TextArea", root);
        Stretch(area, 40, 0, 130, 0);
        area.gameObject.AddComponent<RectMask2D>();

        var ph = NewText("Placeholder", area, placeholderText, 34, new Color(C_INK_SUB.r, C_INK_SUB.g, C_INK_SUB.b, 0.6f), TextAlignmentOptions.MidlineLeft);
        Stretch(ph.rectTransform, 0, 0, 0, 0);
        var txt = NewText("Text", area, "", 34, C_INK, TextAlignmentOptions.MidlineLeft);
        txt.richText = false;
        Stretch(txt.rectTransform, 0, 0, 0, 0);

        _charCount = NewText("Count", root, "0 / 30", 22, C_INK_SUB, TextAlignmentOptions.MidlineRight);
        Stretch(_charCount.rectTransform, 0, 0, 36, 0);

        _input = root.gameObject.AddComponent<TMP_InputField>();
        _input.targetGraphic = bg;
        _input.textViewport = area;
        _input.textComponent = txt;
        _input.placeholder = ph;
        _input.characterLimit = maxChars;
        _input.lineType = TMP_InputField.LineType.SingleLine;
        _input.richText = false;
        _input.customCaretColor = true;
        _input.caretColor = C_INK;
        _input.caretWidth = 3;
        _input.selectionColor = new Color(C_HOOD_P.r, C_HOOD_P.g, C_HOOD_P.b, 0.45f);
        _input.transition = Selectable.Transition.None;

        root.gameObject.SetActive(true);

        _input.onValueChanged.AddListener(_ => RefreshState());
        _input.onSubmit.AddListener(_ => OnSubmitLine());
        _input.onSelect.AddListener(_ => _inputLine.color = C_HOOD_V);
        _input.onDeselect.AddListener(_ => _inputLine.color = C_HOOD_P);
    }

    // ---------- 결과 (QR) ----------
    void BuildResultScene(RectTransform stage)
    {
        var g = NewRect("ResultScene", stage);
        Stretch(g, 0, 0, 0, 0);
        _resultGroup = g.gameObject.AddComponent<CanvasGroup>();

        // 영수증 카드
        var card = NewRect("Card", g);
        Place(card, 680, 340, 700, 540);
        var cardGlow = NewImage("Glow", card, Soft(36, 50), new Color(C_HOOD_V.r, C_HOOD_V.g, C_HOOD_V.b, 0.3f), true);
        Stretch(cardGlow.rectTransform, -50, -50, -50, -50);
        Stretch(NewImage("Bg", card, RoundFill(36), C_CREAM, true).rectTransform, 0, 0, 0, 0);
        var stripe = NewImage("Stripe", card, GradientPill(700, 14, C_HOOD_Y, C_HOOD_P), Color.white, false);
        Place(stripe.rectTransform, 36, 0, 628, 10);

        _resultWord = NewText("Word", card, "", 72, C_INK, TextAlignmentOptions.TopLeft, true);
        _resultWord.enableAutoSizing = true;
        _resultWord.fontSizeMax = 72;
        _resultWord.fontSizeMin = 44;
        Place(_resultWord.rectTransform, 48, 40, 604, 90);

        _resultMeaning = NewText("Meaning", card, "", 26, C_INK_SUB, TextAlignmentOptions.TopLeft);
        _resultMeaning.lineSpacing = 6;
        Place(_resultMeaning.rectTransform, 50, 138, 600, 80);

        var div = NewImage("Divider", card, null, new Color(C_HOOD_V.r, C_HOOD_V.g, C_HOOD_V.b, 0.8f), false);
        Place(div.rectTransform, 48, 232, 604, 2);

        var feelLabel = NewText("FeelLabel", card, "나의 첫인상", 22, C_INK_SUB, TextAlignmentOptions.TopLeft, true);
        Place(feelLabel.rectTransform, 48, 252, 300, 30);
        _resultChipRow = NewRect("Chips", card);
        Place(_resultChipRow, 48, 290, 604, 52);

        _resultLine = NewText("Line", card, "", 32, C_INK, TextAlignmentOptions.TopLeft, true);
        _resultLine.enableAutoSizing = true;
        _resultLine.fontSizeMax = 32;
        _resultLine.fontSizeMin = 22;
        Place(_resultLine.rectTransform, 48, 366, 604, 84);

        var msg = NewText("Message", card, "당신만의 의미가 우주에 반영되어 새로운 우주를 만들었어요.\n화면을 바라봐 주세요.", 21, C_INK_SUB, TextAlignmentOptions.BottomLeft);
        msg.lineSpacing = 4;
        Place(msg.rectTransform, 48, 458, 604, 60);

        // QR 카드 (별 모자 색 테두리)
        var qrRoot = NewRect("QrCard", g);
        Place(qrRoot, 1440, 340, 380, 380);
        var qrGlow = NewImage("Glow", qrRoot, Soft(32, 44), new Color(C_HOOD_P.r, C_HOOD_P.g, C_HOOD_P.b, 0.3f), true);
        Stretch(qrGlow.rectTransform, -44, -44, -44, -44);
        var frame = NewImage("Frame", qrRoot, GradientRound(380, 380, 34), Color.white, false);
        Stretch(frame.rectTransform, 0, 0, 0, 0);
        Stretch(NewImage("Bg", qrRoot, RoundFill(28), Color.white, true).rectTransform, 10, 10, 10, 10);

        var qrGo = new GameObject("QR", typeof(RectTransform), typeof(RawImage));
        qrGo.transform.SetParent(qrRoot, false);
        _qrImage = qrGo.GetComponent<RawImage>();
        var qrRt = _qrImage.rectTransform;
        qrRt.anchorMin = qrRt.anchorMax = qrRt.pivot = new Vector2(0.5f, 0.5f);
        qrRt.sizeDelta = new Vector2(320, 320);
        qrGo.SetActive(false);

        var guide = NewText("QrGuide", g, "QR을 찍어 나만의 영수증을 받아 가세요", 24, C_HOOD_P, TextAlignmentOptions.Top, true);
        Place(guide.rectTransform, 1400, 744, 460, 36);
        _qrStatus = NewText("QrStatus", g, "", 22, C_LIGHT_SUB, TextAlignmentOptions.Top);
        Place(_qrStatus.rectTransform, 1400, 790, 460, 64);
    }

    // 고른 느낌 3개를 작은 칩으로 한 줄에
    void BuildPickedRow(RectTransform row, float w, float h, float fontSize)
    {
        for (int i = row.childCount - 1; i >= 0; i--) Destroy(row.GetChild(i).gameObject);
        for (int i = 0; i < _selected.Count; i++)
        {
            var f = _selected[i].f;
            var chip = NewRect("Picked_" + f.name, row);
            Place(chip, i * (w + 14f), 0, w, h);
            int r = Mathf.RoundToInt(h / 2f);
            Stretch(NewImage("Bg", chip, RoundFill(r), Color.Lerp(Color.white, f.color, 0.45f), true).rectTransform, 0, 0, 0, 0);
            var star = NewImage("Star", chip, _star, Color.white, false);
            star.rectTransform.anchorMin = star.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            star.rectTransform.pivot = new Vector2(0f, 0.5f);
            star.rectTransform.sizeDelta = new Vector2(h * 0.42f, h * 0.42f);
            star.rectTransform.anchoredPosition = new Vector2(h * 0.38f, 0);
            var t = NewText("Label", chip, f.name, fontSize, C_INK, TextAlignmentOptions.Midline, true);
            Stretch(t.rectTransform, h * 0.7f, 0, h * 0.25f, 0);
        }
    }

    GameObject BuildPill(Transform parent, string name, string label, float x, float y, float w, float h, Color left, Color right, UnityEngine.Events.UnityAction onClick)
    {
        var root = NewRect(name, parent);
        Place(root, x, y, w, h);
        var group = root.gameObject.AddComponent<CanvasGroup>();

        var glow = NewImage("Glow", root, Soft(Mathf.RoundToInt(h / 2f), 30), new Color(right.r, right.g, right.b, 0.4f), true);
        Stretch(glow.rectTransform, -30, -30, -30, -30);
        var img = NewImage("Bg", root, GradientPill((int)w, (int)h, left, right), Color.white, false);
        Stretch(img.rectTransform, 0, 0, 0, 0);
        img.raycastTarget = true;
        var t = NewText("Label", root, label, 32, C_INK, TextAlignmentOptions.Center, true);
        Stretch(t.rectTransform, 0, 0, 0, 0);

        var btn = root.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.transition = Selectable.Transition.ColorTint;
        var cb = btn.colors;
        cb.highlightedColor = Color.white;
        cb.pressedColor = new Color(0.88f, 0.88f, 0.88f, 1f);
        cb.disabledColor = Color.white; // 비활성은 CanvasGroup 알파로 표현
        btn.colors = cb;
        btn.onClick.AddListener(onClick);
        group.alpha = 1f;
        return root.gameObject;
    }

    GameObject BuildTextButton(Transform parent, string name, string label, float x, float y, float w, float h, UnityEngine.Events.UnityAction onClick)
    {
        var root = NewRect(name, parent);
        Place(root, x, y, w, h);
        var bg = NewImage("Bg", root, RoundFill(Mathf.RoundToInt(h / 2f)), new Color(1f, 1f, 1f, 0.08f), true);
        Stretch(bg.rectTransform, 0, 0, 0, 0);
        bg.raycastTarget = true;
        var line = NewImage("Line", root, RoundLine(Mathf.RoundToInt(h / 2f), 2f), new Color(1f, 1f, 1f, 0.25f), true);
        Stretch(line.rectTransform, 0, 0, 0, 0);
        var t = NewText("Label", root, label, 24, C_LIGHT, TextAlignmentOptions.Center);
        Stretch(t.rectTransform, 0, 0, 0, 0);
        var btn = root.gameObject.AddComponent<Button>();
        btn.targetGraphic = bg;
        btn.transition = Selectable.Transition.ColorTint;
        var cb = btn.colors;
        cb.highlightedColor = new Color(1f, 1f, 1f, 2.5f);
        btn.colors = cb;
        btn.onClick.AddListener(onClick);
        return root.gameObject;
    }

    void AddDwell(GameObject target, Func<bool> canUse, Action action)
    {
        if (dwellSeconds <= 0f) return;
        var rt = (RectTransform)target.transform;
        var ring = NewImage("Dwell", rt, _ringSprite, C_INK, false);
        ring.type = Image.Type.Filled;
        ring.fillMethod = Image.FillMethod.Radial360;
        ring.fillOrigin = (int)Image.Origin360.Top;
        ring.fillAmount = 0f;
        ring.enabled = false;
        ring.rectTransform.anchorMin = ring.rectTransform.anchorMax = new Vector2(1f, 0.5f);
        ring.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        ring.rectTransform.sizeDelta = new Vector2(34, 34);
        ring.rectTransform.anchoredPosition = new Vector2(-34, 0);
        var d = target.AddComponent<DwellSelect>();
        d.seconds = dwellSeconds;
        d.ring = ring;
        d.canUse = canUse;
        d.onDwell = action;
    }

    void BuildStars(RectTransform stage)
    {
        var rnd = new System.Random(7);
        var dot = Circle(2);
        for (int i = 0; i < 120; i++)
        {
            var s = NewImage("Star", stage, dot, new Color(1, 1, 1, 0.08f + (float)rnd.NextDouble() * 0.4f), false);
            float size = rnd.NextDouble() < 0.85 ? 3f : 5f;
            Place(s.rectTransform, (float)rnd.NextDouble() * (SW - 20) + 10, (float)rnd.NextDouble() * (SH - 20) + 10, size, size);
        }
        // 파스텔 별 몇 개
        Color[] cols = { C_HOOD_Y, C_HOOD_B, C_HOOD_V, C_HOOD_P };
        for (int i = 0; i < 10; i++)
        {
            var s = NewImage("PastelStar", stage, StarSprite(false), cols[i % 4], false);
            float size = 14f + (float)rnd.NextDouble() * 14f;
            Place(s.rectTransform, (float)rnd.NextDouble() * (SW - 40) + 20, (float)rnd.NextDouble() * (SH - 40) + 20, size, size);
            s.color = new Color(s.color.r, s.color.g, s.color.b, 0.35f + (float)rnd.NextDouble() * 0.35f);
        }
    }

    // ================================================================
    // 작은 도우미들
    // ================================================================
    static Feeling F(string n, string hex) => new Feeling { name = n, color = Hex(hex) };
    static Reaction R(string f, MalsseumiFace face, MalsseumiMove move, string line) => new Reaction { feeling = f, face = face, move = move, line = line };

    static Color Hex(string hex, float a = 1f)
    {
        ColorUtility.TryParseHtmlString(hex, out var c);
        c.a = a;
        return c;
    }

    static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    // 부모 왼쪽 위 기준 (x, y) 위치에 (w, h) 크기
    static void Place(RectTransform rt, float x, float y, float w, float h)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(x, -y);
        rt.sizeDelta = new Vector2(w, h);
    }

    // 부모를 꽉 채우되 (왼, 위, 오른, 아래) 여백
    static void Stretch(RectTransform rt, float l, float t, float r, float b)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = new Vector2(l, b);
        rt.offsetMax = new Vector2(-r, -t);
    }

    static void Center(RectTransform rt, float w, float h)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(w, h);
    }

    static Image NewImage(string name, Transform parent, Sprite sprite, Color color, bool sliced)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
        img.raycastTarget = false;
        return img;
    }

#if UNITY_EDITOR
    static TMP_FontAsset PlayCopy(TMP_FontAsset src)
    {
        if (!src || !src.sourceFontFile) return src;
        var copy = TMP_FontAsset.CreateFontAsset(src.sourceFontFile, 90, 9,
            UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
        if (!copy) return src;
        copy.name = src.name + " (플레이용 복사본)";
        copy.hideFlags = HideFlags.DontSave;
        return copy;
    }
#endif

    TextMeshProUGUI NewText(string name, Transform parent, string text, float size, Color color, TextAlignmentOptions align, bool bold = false)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var t = go.GetComponent<TextMeshProUGUI>();
        t.font = font;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.raycastTarget = false;
        SetBold(t, bold);
        return t;
    }

    void SetBold(TextMeshProUGUI t, bool bold)
    {
        if (boldFont)
        {
            t.font = bold ? boldFont : font;
            t.fontStyle = FontStyles.Normal;
        }
        else
        {
            t.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        }
    }

    static void SetGroup(CanvasGroup g, float a)
    {
        g.alpha = a;
        g.interactable = g.blocksRaycasts = a > 0.5f;
    }

    // ================================================================
    // 애니메이션
    // ================================================================
    static IEnumerator Fade(CanvasGroup g, float to, float dur)
    {
        float from = g.alpha;
        g.interactable = g.blocksRaycasts = to > 0.5f;
        for (float t = 0; t < dur; t += Time.unscaledDeltaTime)
        {
            g.alpha = Mathf.Lerp(from, to, Mathf.SmoothStep(0, 1, t / dur));
            yield return null;
        }
        g.alpha = to;
    }

    IEnumerator FadeInLater(CanvasGroup g, float delay)
    {
        yield return new WaitForSecondsRealtime(delay);
        yield return Fade(g, 1f, 0.45f);
    }

    static IEnumerator Pop(RectTransform rt, float amount = 0.08f)
    {
        if (!rt) yield break;
        const float dur = 0.22f;
        for (float t = 0; t < dur; t += Time.unscaledDeltaTime)
        {
            float k = Mathf.Sin(t / dur * Mathf.PI);
            rt.localScale = Vector3.one * (1f + amount * k);
            yield return null;
        }
        rt.localScale = Vector3.one;
    }

    static IEnumerator Shake(RectTransform rt)
    {
        Vector2 p = rt.anchoredPosition;
        const float dur = 0.3f;
        for (float t = 0; t < dur; t += Time.unscaledDeltaTime)
        {
            rt.anchoredPosition = p + new Vector2(Mathf.Sin(t * 60f) * 8f * (1 - t / dur), 0);
            yield return null;
        }
        rt.anchoredPosition = p;
    }

    // ================================================================
    // 모양 스프라이트를 코드로 생성 (이미지 파일 불필요)
    // ================================================================
    static readonly Dictionary<string, Sprite> _cache = new Dictionary<string, Sprite>();

    // 둥근 사각형의 '경계까지 거리' (안쪽 음수, 바깥 양수)
    static float RoundRectDist(float px, float py, float w, float h, float r)
    {
        float qx = Mathf.Abs(px - w / 2f) - (w / 2f - r);
        float qy = Mathf.Abs(py - h / 2f) - (h / 2f - r);
        float outside = new Vector2(Mathf.Max(qx, 0), Mathf.Max(qy, 0)).magnitude;
        return outside + Mathf.Min(Mathf.Max(qx, qy), 0) - r;
    }

    static Sprite MakeSprite(string key, int w, int h, Vector4 border, Func<float, float, Color> pixel)
    {
        if (_cache.TryGetValue(key, out var s) && s) return s;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        var px = new Color[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                px[y * w + x] = pixel(x + 0.5f, y + 0.5f);
        tex.SetPixels(px);
        tex.Apply();
        s = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
        _cache[key] = s;
        return s;
    }

    static Sprite RoundFill(int r)
    {
        int size = r * 2 + 2;
        return MakeSprite($"fill{r}", size, size, new Vector4(r, r, r, r), (x, y) =>
            new Color(1, 1, 1, Mathf.Clamp01(0.5f - RoundRectDist(x, y, size, size, r))));
    }

    static Sprite RoundLine(int r, float width)
    {
        int size = r * 2 + 2;
        return MakeSprite($"line{r}_{width}", size, size, new Vector4(r, r, r, r), (x, y) =>
        {
            float d = RoundRectDist(x, y, size, size, r);
            return new Color(1, 1, 1, Mathf.Clamp01(0.5f - (Mathf.Abs(d + width / 2f) - width / 2f)));
        });
    }

    // 바깥으로 퍼지는 부드러운 빛
    static Sprite Soft(int r, int blur)
    {
        int size = (r + blur) * 2 + 2;
        int b = r + blur;
        return MakeSprite($"soft{r}_{blur}", size, size, new Vector4(b, b, b, b), (x, y) =>
        {
            float d = RoundRectDist(x, y, size, size, r + blur) + blur;
            float a = 1f - Mathf.Clamp01(d / blur);
            return new Color(1, 1, 1, a * a);
        });
    }

    static Sprite Circle(int r)
    {
        int size = r * 2 + 2;
        return MakeSprite($"circle{r}", size, size, Vector4.zero, (x, y) =>
        {
            float d = new Vector2(x - size / 2f, y - size / 2f).magnitude - r;
            return new Color(1, 1, 1, Mathf.Clamp01(0.5f - d));
        });
    }

    static Sprite Ring(int r, float width)
    {
        int size = r * 2 + 2;
        return MakeSprite($"ring{r}_{width}", size, size, Vector4.zero, (x, y) =>
        {
            float d = new Vector2(x - size / 2f, y - size / 2f).magnitude - (r - width / 2f);
            return new Color(1, 1, 1, Mathf.Clamp01(0.5f - (Mathf.Abs(d) - width / 2f)));
        });
    }

    // 통통한 별 (line = 테두리만)
    static Sprite StarSprite(bool line)
    {
        const int size = 64;
        var pts = new Vector2[10];
        for (int i = 0; i < 10; i++)
        {
            float a = (90f + 36f * i) * Mathf.Deg2Rad; // 텍스처는 아래→위라 꼭짓점이 위로 가게 +90
            float rr = i % 2 == 0 ? 26f : 14f;
            pts[i] = new Vector2(32f + Mathf.Cos(a) * rr, 31f + Mathf.Sin(a) * rr);
        }
        return MakeSprite(line ? "starLine" : "star", size, size, Vector4.zero, (x, y) =>
        {
            float d = PolyDist(new Vector2(x, y), pts) - 3.5f; // 모서리 둥글게
            float a = line ? Mathf.Clamp01(0.5f - (Mathf.Abs(d + 1.6f) - 1.6f)) : Mathf.Clamp01(0.5f - d);
            return new Color(1, 1, 1, a);
        });
    }

    static float PolyDist(Vector2 p, Vector2[] poly)
    {
        float d = float.MaxValue;
        bool inside = false;
        for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
        {
            d = Mathf.Min(d, SegDist(p, poly[j], poly[i]));
            if (((poly[i].y > p.y) != (poly[j].y > p.y)) &&
                (p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x))
                inside = !inside;
        }
        return inside ? -d : d;
    }

    // 말풍선 꼬리 (오른쪽 위가 몸통에 붙고 왼쪽 아래로 뾰족)
    static Sprite TailSprite()
    {
        const int w = 70, h = 60;
        Vector2 a = new Vector2(70, 60), b = new Vector2(30, 60), c = new Vector2(2, 4);
        return MakeSprite("tail", w, h, Vector4.zero, (x, y) =>
        {
            var p = new Vector2(x, y);
            bool inside = Cross(b - a, p - a) <= 0 && Cross(c - b, p - b) <= 0 && Cross(a - c, p - c) <= 0
                       || Cross(b - a, p - a) >= 0 && Cross(c - b, p - b) >= 0 && Cross(a - c, p - c) >= 0;
            float edge = Mathf.Min(SegDist(p, b, c), SegDist(p, c, a));
            float alpha = inside ? Mathf.Clamp01(0.5f + edge) : Mathf.Clamp01(0.5f - edge);
            if (y > h - 2) alpha = inside ? 1f : alpha;
            return new Color(1, 1, 1, alpha);
        });
    }

    static float Cross(Vector2 u, Vector2 v) => u.x * v.y - u.y * v.x;

    static float SegDist(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
        return (p - (a + ab * t)).magnitude;
    }

    static Sprite GradientPill(int w, int h, Color left, Color right)
    {
        int r = h / 2;
        return MakeSprite($"grad{w}x{h}_{ColorUtility.ToHtmlStringRGB(left)}{ColorUtility.ToHtmlStringRGB(right)}", w, h, Vector4.zero, (x, y) =>
        {
            Color c = Color.Lerp(left, right, x / w);
            c.a = Mathf.Clamp01(0.5f - RoundRectDist(x, y, w, h, r));
            return c;
        });
    }

    // 말씀이 별 모자 색 (노랑 → 하늘 → 연보라 → 분홍) 둥근 사각형
    static Sprite GradientRound(int w, int h, int r)
    {
        return MakeSprite($"hood{w}x{h}_{r}", w, h, Vector4.zero, (x, y) =>
        {
            float v = 1f - y / h;
            Color c = v < 0.35f ? Color.Lerp(C_HOOD_Y, C_HOOD_B, v / 0.35f)
                    : v < 0.68f ? Color.Lerp(C_HOOD_B, C_HOOD_V, (v - 0.35f) / 0.33f)
                    : Color.Lerp(C_HOOD_V, C_HOOD_P, (v - 0.68f) / 0.32f);
            c.a = Mathf.Clamp01(0.5f - RoundRectDist(x, y, w, h, r));
            return c;
        });
    }

    static Sprite VerticalGradient(Color top, Color bottom)
    {
        return MakeSprite($"vgrad{ColorUtility.ToHtmlStringRGB(top)}{ColorUtility.ToHtmlStringRGB(bottom)}", 4, 256, Vector4.zero, (x, y) =>
            Color.Lerp(bottom, top, y / 256f));
    }
}
