using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 용의자 한 명의 압박도 바. 시작할 때는 숨김(높이 0, 투명).
//  - Open(value)            : 처음 클릭했을 때 펼쳐서 현재 값을 보여 줌
//  - ShowChange(before, after): 채팅 결과로 값이 바뀌었을 때 움직이며 변화 구간 표시
// 한 번 펼친 바는 계속 보이고, 변화 구간 강조만 잠시 후 지워짐.
public class PressureBar : MonoBehaviour
{
    [SerializeField] RectTransform root;      // 이 컴포넌트가 붙은 바 전체 (Pivot 0, 0.5 권장)
    [SerializeField] CanvasGroup group;
    [SerializeField] Image fill;              // Image Type = Filled, Fill Method = Horizontal
    [SerializeField] RectTransform band;      // fill과 같은 트랙 안, Anchor Stretch
    [SerializeField] Image bandImage;
    [SerializeField] TMP_Text valueText;
    [SerializeField] TMP_Text stageText;
    [SerializeField] TMP_Text deltaText;

    [SerializeField] float openTime = 0.25f;
    [SerializeField] float animTime = 0.8f;
    [SerializeField] float bandHoldTime = 1.5f;

    [SerializeField] Color upColor = new Color(1f, 0.54f, 0.4f, 0.9f);     // 올랐을 때
    [SerializeField] Color downColor = new Color(0.31f, 0.76f, 0.97f, 0.9f); // 내렸을 때

    static readonly Color Clear = new Color(0f, 0f, 0f, 0f);
    float shown;

    void Awake()
    {
        group.alpha = 0f;
        root.localScale = new Vector3(1f, 0f, 1f);
        Apply(0f);
        ClearBand();
    }

    // 처음 클릭했을 때 호출: 현재 값으로 펼친다
    public void Open(int value)
    {
        StopAllCoroutines();
        Apply(value);
        ClearBand();
        StartCoroutine(Scale(1f, 1f, openTime));
    }

    // 채팅 결과가 왔을 때 호출. 변화가 없으면 아무 일도 하지 않는다.
    public void ShowChange(int before, int after)
    {
        if (before == after) return;

        StopAllCoroutines();
        StartCoroutine(ChangeSeq(before, after));
    }

    IEnumerator ChangeSeq(int from, int to)
    {
        // 아직 접혀 있으면 먼저 펼침
        if (root.localScale.y < 0.99f)
        {
            Apply(from);
            yield return Scale(1f, 1f, openTime);
        }

        // 움직이는 중에 또 바뀌어도 자연스럽게 이어지도록 현재 보이는 값에서 출발
        float start = shown;
        float t = 0f;
        while (t < animTime)
        {
            t += Time.deltaTime;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / animTime));
            float v = Mathf.Lerp(start, to, k);
            Apply(v);
            DrawBand(from, v, to);
            yield return null;
        }
        Apply(to);
        DrawBand(from, to, to);

        yield return new WaitForSeconds(bandHoldTime);
        ClearBand();   // 바는 펼친 채로 두고 변화 강조만 지움
    }

    // 접기 (필요할 때만 사용)
    public void Close()
    {
        StopAllCoroutines();
        StartCoroutine(Scale(0f, 0f, openTime));
    }

    // Y 스케일과 투명도를 함께 바꿔 펼치기/접기
    IEnumerator Scale(float targetY, float targetAlpha, float time)
    {
        float startY = root.localScale.y;
        float startA = group.alpha;
        float t = 0f;
        while (t < time)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / time);
            root.localScale = new Vector3(1f, Mathf.Lerp(startY, targetY, k), 1f);
            group.alpha = Mathf.Lerp(startA, targetAlpha, k);
            yield return null;
        }
        root.localScale = new Vector3(1f, targetY, 1f);
        group.alpha = targetAlpha;
    }

    void Apply(float v)
    {
        shown = v;
        fill.fillAmount = Mathf.Clamp01(v / 100f);
        valueText.text = Mathf.RoundToInt(v).ToString();
        stageText.text = StageName(v);
    }

    // 이번 변화 구간(시작 ~ 현재 값)을 트랙 위에 강조
    void DrawBand(int from, float cur, int to)
    {
        int net = Mathf.RoundToInt(to - from);
        if (net == 0)
        {
            ClearBand();
            return;
        }

        float lo = Mathf.Min(from, cur) / 100f;
        float hi = Mathf.Max(from, cur) / 100f;
        band.anchorMin = new Vector2(lo, 0f);
        band.anchorMax = new Vector2(hi, 1f);
        band.offsetMin = Vector2.zero;
        band.offsetMax = Vector2.zero;

        bool up = net > 0;
        bandImage.color = up ? upColor : downColor;
        deltaText.text = (up ? "+" : "−") + Mathf.Abs(net);
        deltaText.color = bandImage.color;
    }

    void ClearBand()
    {
        bandImage.color = Clear;
        deltaText.text = "";
    }

    static string StageName(float v)
    {
        if (v <= 29) return "여유";
        if (v <= 59) return "방어";
        if (v <= 89) return "흔들림";
        return "붕괴";
    }
}
