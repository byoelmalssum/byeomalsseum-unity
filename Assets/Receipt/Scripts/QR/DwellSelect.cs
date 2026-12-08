using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// [역할] 손 인식용 '올려 두면 선택': 커서(손)를 잠깐 올려 두면 동그란 게이지가 차고 클릭한 것처럼 동작
//   FirstImpressionUI가 알아서 붙인다. dwellSeconds가 0이면 꺼짐 (마우스 클릭만).
public class DwellSelect : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public float seconds = 1f;
    public Image ring;          // Filled 타입 이미지 (게이지)
    public Action onDwell;
    public Func<bool> canUse;   // false면 게이지가 안 참

    bool _over;
    float _t;

    public void OnPointerEnter(PointerEventData e) { _over = true; _t = 0f; }
    public void OnPointerExit(PointerEventData e) { _over = false; _t = 0f; SetFill(0f); }

    void OnDisable() { _over = false; _t = 0f; SetFill(0f); }

    void Update()
    {
        if (seconds <= 0f || !_over) return;
        if (canUse != null && !canUse()) { _t = 0f; SetFill(0f); return; }
        _t += Time.unscaledDeltaTime;
        SetFill(_t / seconds);
        if (_t >= seconds)
        {
            _t = -0.6f; // 바로 또 눌리지 않게 잠깐 쉼
            SetFill(0f);
            onDwell?.Invoke();
        }
    }

    void SetFill(float k)
    {
        if (!ring) return;
        ring.fillAmount = Mathf.Clamp01(k);
        ring.enabled = k > 0.001f;
    }
}
