using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// [별말씀] 버튼에 커서(손)를 올리면 밝아지고 살짝 커짐 — 버튼 오브젝트에 붙이기
//   Glow / Fill / Line 칸에 버튼 안의 이미지를 연결하고, 평소·올렸을 때 투명도를 정하기
//   Glow에 UIBreathe가 붙어 있으면 올려 둔 동안만 잠깐 멈춤
public class UIButtonHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public Graphic glow;
    public Graphic fill;
    public Graphic line;

    [Header("올렸을 때")]
    [Range(0f, 1f)] public float glowAlpha = 0.75f;
    [Range(0f, 1f)] public float fillAlpha = 0.18f;
    [Range(0f, 1f)] public float lineAlpha = 0.95f;
    public float scale = 1.05f;
    [Tooltip("바뀌는 빠르기")] public float speed = 10f;

    float fillA0, lineA0;
    bool over;
    UIBreathe glowBreathe;

    void Awake()
    {
        if (fill) fillA0 = fill.color.a;
        if (line) lineA0 = line.color.a;
        if (glow) glowBreathe = glow.GetComponent<UIBreathe>();
    }

    public void OnPointerEnter(PointerEventData e) { over = true; if (glowBreathe) glowBreathe.enabled = false; }
    public void OnPointerExit(PointerEventData e) { over = false; if (glowBreathe) glowBreathe.enabled = true; }
    void OnDisable() { over = false; if (glowBreathe) glowBreathe.enabled = true; }

    void Update()
    {
        float k = Time.unscaledDeltaTime * speed;
        transform.localScale = Vector3.Lerp(transform.localScale, Vector3.one * (over ? scale : 1f), k);
        Fade(fill, over ? fillAlpha : fillA0, k);
        Fade(line, over ? lineAlpha : lineA0, k);
        if (over) Fade(glow, glowAlpha, k);
    }

    static void Fade(Graphic gr, float a, float k)
    {
        if (!gr) return;
        var c = gr.color;
        c.a = Mathf.Lerp(c.a, a, k);
        gr.color = c;
    }
}
