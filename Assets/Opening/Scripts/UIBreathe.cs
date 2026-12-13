using UnityEngine;
using UnityEngine.UI;

// [별말씀] 숨 쉬듯 움직이기 — 아무 Image / RawImage / Text에 붙이면 됨
//   · 빛이 밝아졌다 어두워졌다 (투명도)
//   · 커졌다 작아졌다 (크기)
//   · 빙글빙글 (회전)
//   반짝이는 별처럼 '톡' 튀게 하려면 Sharpness를 3~4로 올리기
public class UIBreathe : MonoBehaviour
{
    [Header("투명도 (색의 A값)")]
    public bool animateAlpha = true;
    [Range(0f, 1f)] public float minAlpha = 0.4f;
    [Range(0f, 1f)] public float maxAlpha = 0.7f;

    [Header("크기")]
    public bool animateScale = false;
    public float minScale = 0.95f;
    public float maxScale = 1.05f;

    [Header("회전 (도/초, 0이면 안 돔)")]
    public float rotateSpeed = 0f;

    [Header("속도")]
    [Tooltip("한 번 숨 쉬는 데 걸리는 시간(초)")] public float period = 5f;
    [Tooltip("여러 개를 다르게 움직이게 하려면 0~1 사이로 다르게")] [Range(0f, 1f)] public float offset = 0f;
    [Tooltip("1 = 부드럽게, 3~4 = 반짝 하고 튀게")] [Range(1f, 5f)] public float sharpness = 1f;

    Graphic g;
    Vector3 baseScale;

    void Awake()
    {
        g = GetComponent<Graphic>();
        baseScale = transform.localScale;
    }

    void Update()
    {
        float w = 0.5f + 0.5f * Mathf.Sin((Time.time / Mathf.Max(0.05f, period) + offset) * Mathf.PI * 2f);
        w = Mathf.Pow(w, sharpness);

        if (animateAlpha && g)
        {
            var c = g.color;
            c.a = Mathf.Lerp(minAlpha, maxAlpha, w);
            g.color = c;
        }
        if (animateScale) transform.localScale = baseScale * Mathf.Lerp(minScale, maxScale, w);
        if (rotateSpeed != 0f) transform.Rotate(0f, 0f, rotateSpeed * Time.deltaTime);
    }
}
