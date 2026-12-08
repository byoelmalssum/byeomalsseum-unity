using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public enum MalsseumiFace { 기본, 웃음, 놀람, 시무룩, 감동 }
public enum MalsseumiMove { 없음, 부르르, 통통, 둥실, 축처짐, 몽글, 끄덕 }

// [역할] 첫인상 화면의 말씀이: 표정 바꾸기 + 몸짓 + 가만히 있을 때 둥실둥실
//   FirstImpressionUI가 실행할 때 알아서 붙인다. 직접 붙일 필요 없음.
//   말씀이 그림(Sprite)이 비어 있으면 코드로 그린 임시 말씀이가 나온다.
public class MalsseumiReaction : MonoBehaviour
{
    public Image image;
    public Sprite[] faces = new Sprite[5]; // MalsseumiFace 순서

    RectTransform _rt;
    Vector2 _basePos;
    Vector3 _baseScale = Vector3.one;
    Vector2 _offset;
    Vector2 _scale = Vector2.one;
    float _rot;
    Coroutine _move;

    public MalsseumiFace Face { get; private set; }

    void Awake()
    {
        _rt = (RectTransform)transform;
    }

    /// <summary>지금 위치·크기를 기준으로 삼는다 (화면을 다 만든 뒤 한 번)</summary>
    public void Capture()
    {
        if (!_rt) _rt = (RectTransform)transform;
        _basePos = _rt.anchoredPosition;
        _baseScale = _rt.localScale;
    }

    public void SetFace(MalsseumiFace f)
    {
        Face = f;
        if (!image) return;
        Sprite s = faces != null && (int)f < faces.Length ? faces[(int)f] : null;
        if (!s && faces != null && faces.Length > 0) s = faces[0];
        if (s) image.sprite = s;
    }

    /// <summary>느낌 전용 그림이 있을 때 그 그림으로 바로 바꾼다</summary>
    public void SetSprite(Sprite s, MalsseumiFace f)
    {
        Face = f;
        if (image && s) image.sprite = s;
        else SetFace(f);
    }

    public void Play(MalsseumiMove m)
    {
        if (_move != null) StopCoroutine(_move);
        _move = StartCoroutine(MoveRoutine(m));
    }

    void LateUpdate()
    {
        if (!_rt) return;
        float t = Time.unscaledTime;
        float idle = Mathf.Sin(t * 2.1f) * 9f;
        _rt.anchoredPosition = _basePos + _offset + new Vector2(0f, idle);
        _rt.localScale = new Vector3(_baseScale.x * _scale.x, _baseScale.y * _scale.y, 1f);
        _rt.localRotation = Quaternion.Euler(0f, 0f, _rot + Mathf.Sin(t * 1.3f) * 1.5f);
    }

    IEnumerator MoveRoutine(MalsseumiMove m)
    {
        float dur;
        switch (m)
        {
            case MalsseumiMove.부르르: dur = 0.7f; break;
            case MalsseumiMove.통통: dur = 0.8f; break;
            case MalsseumiMove.둥실: dur = 1.4f; break;
            case MalsseumiMove.축처짐: dur = 1.4f; break;
            case MalsseumiMove.몽글: dur = 0.7f; break;
            case MalsseumiMove.끄덕: dur = 0.5f; break;
            default: dur = 0f; break;
        }
        for (float t = 0f; t < dur; t += Time.unscaledDeltaTime)
        {
            float k = t / dur;
            _offset = Vector2.zero; _scale = Vector2.one; _rot = 0f;
            switch (m)
            {
                case MalsseumiMove.부르르: // 몸을 부르르 떨기
                    _offset.x = Mathf.Sin(t * 75f) * 10f * (1f - k);
                    _scale = new Vector2(1f - 0.04f * (1f - k), 1f + 0.03f * (1f - k));
                    break;
                case MalsseumiMove.통통: // 두 번 통통 튀기
                    _offset.y = Mathf.Abs(Mathf.Sin(k * Mathf.PI * 2f)) * 46f * (1f - k * 0.4f);
                    _scale = new Vector2(1f + 0.05f * Mathf.Sin(k * Mathf.PI * 4f), 1f - 0.05f * Mathf.Sin(k * Mathf.PI * 4f));
                    break;
                case MalsseumiMove.둥실: // 가볍게 떠올랐다 내려오기
                    _offset.y = Mathf.Sin(k * Mathf.PI) * 60f;
                    _rot = Mathf.Sin(k * Mathf.PI * 2f) * 5f;
                    break;
                case MalsseumiMove.축처짐: // 축 처졌다 돌아오기
                {
                    float d = k < 0.25f ? k / 0.25f : (k > 0.75f ? (1f - k) / 0.25f : 1f);
                    d = d * d * (3f - 2f * d);
                    _offset.y = -22f * d;
                    _scale = new Vector2(1f + 0.03f * d, 1f - 0.07f * d);
                    _rot = -5f * d;
                    break;
                }
                case MalsseumiMove.몽글: // 몽글몽글 부풀기
                {
                    float s = Mathf.Sin(k * Mathf.PI) * 0.12f * (1f - k * 0.3f) + Mathf.Sin(k * Mathf.PI * 3f) * 0.02f;
                    _scale = new Vector2(1f + s, 1f + s);
                    break;
                }
                case MalsseumiMove.끄덕:
                    _rot = Mathf.Sin(k * Mathf.PI * 2f) * 6f;
                    _offset.y = -Mathf.Sin(k * Mathf.PI) * 8f;
                    break;
            }
            yield return null;
        }
        _offset = Vector2.zero; _scale = Vector2.one; _rot = 0f;
        _move = null;
    }

    // ================================================================
    // 그림이 없을 때 쓰는 임시 말씀이 (코드로 그림)
    // ================================================================
    const int PW = 256, PH = 300;

    public static Sprite Placeholder(MalsseumiFace f)
    {
        var tex = new Texture2D(PW, PH, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        var px = new Color[PW * PH];
        Vector2[] star = StarPoints(128f, 128f, 100f, 60f);
        for (int py = 0; py < PH; py++)
            for (int x = 0; x < PW; x++)
                px[py * PW + x] = Pixel(x + 0.5f, PH - (py + 0.5f), star, f);
        tex.SetPixels(px);
        tex.Apply();
        var s = Sprite.Create(tex, new Rect(0, 0, PW, PH), new Vector2(0.5f, 0.5f), 100f);
        s.name = "임시 말씀이 " + f;
        return s;
    }

    static readonly Color C_LINE = Hex(0x8C8296), C_SKIN = Hex(0xF9E4D4), C_SKIN_L = Hex(0xB39A8C), C_EYE = Hex(0x4A3A5E),
        C_CHEEK = Hex(0xF6B8C4), C_WHITE = Hex(0xFBF8F1), C_WHITE_L = Hex(0xB5AC9F), C_LEAF = Hex(0xC9DDB8), C_LEAF_L = Hex(0x93AE86),
        C_GOLD = Hex(0xFFD86B), C_GOLD_D = Hex(0xE2B23F), C_MOUTH = Hex(0x7A4E52),
        G0 = Hex(0xFCE89A), G1 = Hex(0xC9E2F5), G2 = Hex(0xD9C6F2), G3 = Hex(0xF8BFD8);

    static Color Hex(int rgb) => new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1f);

    // (x, y): 그림 왼쪽 위 기준 픽셀 좌표 (y는 아래로 증가)
    static Color Pixel(float x, float y, Vector2[] star, MalsseumiFace f)
    {
        Color c = new Color(0, 0, 0, 0);

        // 몸 (하얀 우주복) + 발
        float body = Ellipse(x, y, 128f, 250f, 56f, 42f);
        float footL = Ellipse(x, y, 104f, 288f, 20f, 11f), footR = Ellipse(x, y, 152f, 288f, 20f, 11f);
        float bodyAll = Mathf.Min(body, Mathf.Min(footL, footR));
        c = Over(c, Fill(bodyAll, C_WHITE, C_WHITE_L, 2f));

        // 잎 칼라
        float collar = Ellipse(x, y, 128f, 212f, 52f, 13f);
        c = Over(c, Fill(collar, C_LEAF, C_LEAF_L, 1.6f));

        // 별 모자 (무지개 젤리)
        float sd = StarDist(new Vector2(x, y), star) - 12f;
        if (sd < 2f)
        {
            float v = Mathf.Clamp01((y - 20f) / 200f);
            Color g = v < 0.35f ? Color.Lerp(G0, G1, v / 0.35f) : v < 0.68f ? Color.Lerp(G1, G2, (v - 0.35f) / 0.33f) : Color.Lerp(G2, G3, (v - 0.68f) / 0.32f);
            // 젤리 반짝임
            float hl = Ellipse(x, y, 92f, 66f, 22f, 7f);
            if (hl < 0f) g = Color.Lerp(g, Color.white, 0.6f);
            c = Over(c, Fill(sd, g, C_LINE, 2.4f));
        }

        // 얼굴
        float face = Circle(x, y, 128f, 140f, 56f);
        c = Over(c, Fill(face, C_SKIN, C_SKIN_L, 2f));
        if (face < 0f)
        {
            // 돌돌 앞머리
            float curl = Mathf.Abs(Circle(x, y, 128f, 102f, 7f));
            if (curl < 1.3f) c = Over(c, new Color(C_SKIN_L.r, C_SKIN_L.g, C_SKIN_L.b, 1f - curl / 1.3f));
            // 볼
            float ch = Mathf.Min(Ellipse(x, y, 90f, 162f, 10f, 6f), Ellipse(x, y, 166f, 162f, 10f, 6f));
            if (ch < 0f) c = Over(c, new Color(C_CHEEK.r, C_CHEEK.g, C_CHEEK.b, 0.85f));
            c = Over(c, Eyes(x, y, f));
            c = Over(c, Mouth(x, y, f));
        }

        // 더듬이 + 방울
        float stem = SegDist(new Vector2(x, y), new Vector2(128f, 30f), new Vector2(146f, 8f)) - 1.4f;
        if (stem < 1f && y < 34f) c = Over(c, new Color(C_LINE.r, C_LINE.g, C_LINE.b, Mathf.Clamp01(0.5f - stem)));
        c = Over(c, Fill(Circle(x, y, 148f, 9f, 7f), C_GOLD, C_GOLD_D, 1.5f));
        return c;
    }

    static Color Eyes(float x, float y, MalsseumiFace f)
    {
        Color c = new Color(0, 0, 0, 0);
        foreach (float ex in new[] { 104f, 152f })
        {
            const float ey = 146f;
            switch (f)
            {
                case MalsseumiFace.웃음:
                {
                    float d = Mathf.Abs(Circle(x, y, ex, ey + 4f, 9f));
                    if (y < ey + 4f && d < 1.8f) c = Over(c, new Color(C_EYE.r, C_EYE.g, C_EYE.b, Mathf.Clamp01(1.8f - d)));
                    break;
                }
                case MalsseumiFace.감동:
                {
                    float dx = Mathf.Abs(x - ex) / 12f, dy = Mathf.Abs(y - ey) / 12f;
                    float v = Mathf.Sqrt(dx) + Mathf.Sqrt(dy);
                    if (v < 1f) c = Over(c, C_EYE);
                    if (Circle(x, y, ex + 1f, ey - 1f, 2f) < 0f) c = Over(c, Color.white);
                    break;
                }
                default:
                {
                    float rx = f == MalsseumiFace.놀람 ? 11f : f == MalsseumiFace.시무룩 ? 8f : 9.5f;
                    float ry = f == MalsseumiFace.놀람 ? 11f : f == MalsseumiFace.시무룩 ? 9f : 12f;
                    float oy = f == MalsseumiFace.시무룩 ? 3f : 0f;
                    float e = Ellipse(x, y, ex, ey + oy, rx, ry);
                    if (e < 1f) c = Over(c, new Color(C_EYE.r, C_EYE.g, C_EYE.b, Mathf.Clamp01(0.5f - e)));
                    if (Circle(x, y, ex + 3f, ey + oy - 4f, 3f) < 0f) c = Over(c, Color.white);
                    if (Circle(x, y, ex - 3f, ey + oy + 4f, 1.3f) < 0f) c = Over(c, Color.white);
                    if (f == MalsseumiFace.시무룩)
                    {
                        float brow = SegDist(new Vector2(x, y), new Vector2(ex - 9f, ey - 14f + (ex < 128f ? 3f : -3f)), new Vector2(ex + 9f, ey - 14f + (ex < 128f ? -3f : 3f))) - 1f;
                        if (brow < 0.8f) c = Over(c, new Color(C_SKIN_L.r, C_SKIN_L.g, C_SKIN_L.b, 1f));
                    }
                    break;
                }
            }
        }
        return c;
    }

    static Color Mouth(float x, float y, MalsseumiFace f)
    {
        switch (f)
        {
            case MalsseumiFace.놀람:
                return Ellipse(x, y, 128f, 172f, 5f, 6f) < 0f ? C_MOUTH : new Color(0, 0, 0, 0);
            case MalsseumiFace.시무룩:
            {
                float d = Mathf.Abs(Circle(x, y, 128f, 180f, 8f));
                return y < 176f && d < 1.4f ? new Color(C_MOUTH.r, C_MOUTH.g, C_MOUTH.b, Mathf.Clamp01(1.4f - d)) : new Color(0, 0, 0, 0);
            }
            case MalsseumiFace.웃음:
            {
                if (y > 161f && Circle(x, y, 128f, 161f, 8f) < 0f) return C_MOUTH;
                return new Color(0, 0, 0, 0);
            }
            default:
            {
                float d = Mathf.Abs(Circle(x, y, 128f, 160f, 8f));
                return y > 162f && d < 1.4f ? new Color(C_MOUTH.r, C_MOUTH.g, C_MOUTH.b, Mathf.Clamp01(1.4f - d)) : new Color(0, 0, 0, 0);
            }
        }
    }

    // ----- 모양 계산 도우미 -----
    static Color Fill(float sd, Color inside, Color line, float lineW)
    {
        if (sd > 1f) return new Color(0, 0, 0, 0);
        float a = Mathf.Clamp01(0.5f - sd);
        Color c = sd > -lineW ? line : inside;
        c.a = a;
        return c;
    }

    static Color Over(Color under, Color top)
    {
        float a = top.a + under.a * (1f - top.a);
        if (a <= 0f) return new Color(0, 0, 0, 0);
        Color c = (top * top.a + under * under.a * (1f - top.a)) / a;
        c.a = a;
        return c;
    }

    static float Circle(float x, float y, float cx, float cy, float r) => new Vector2(x - cx, y - cy).magnitude - r;

    // 대략적인 타원 거리 (픽셀 단위)
    static float Ellipse(float x, float y, float cx, float cy, float rx, float ry)
    {
        float dx = (x - cx) / rx, dy = (y - cy) / ry;
        float k = Mathf.Sqrt(dx * dx + dy * dy);
        return (k - 1f) * Mathf.Min(rx, ry);
    }

    static Vector2[] StarPoints(float cx, float cy, float R, float r)
    {
        var p = new Vector2[10];
        for (int i = 0; i < 10; i++)
        {
            float a = (-90f + 36f * i) * Mathf.Deg2Rad;
            float rr = i % 2 == 0 ? R : r;
            p[i] = new Vector2(cx + Mathf.Cos(a) * rr, cy + Mathf.Sin(a) * rr);
        }
        return p;
    }

    static float StarDist(Vector2 p, Vector2[] poly)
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

    static float SegDist(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
        return (p - (a + ab * t)).magnitude;
    }
}
