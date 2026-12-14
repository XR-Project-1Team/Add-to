using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class SuspectSlot
{
    public int suspectId;          // 규칙 모듈의 suspect_id (0, 1, 2)
    public Transform faceAnchor;   // 얼굴 근처 빈 오브젝트 (예: Head 본의 자식)
    public PressureBar bar;        // 이 용의자 전용 바 (Screen Space - Overlay 캔버스 아래)

    [HideInInspector] public int value;
    [HideInInspector] public bool revealed;
}

// 용의자 3명의 압박도 바를 관리한다. 바는 "포커스 중에만" 보인다.
//  - 좌클릭해서 한 명을 확대(포커스)하면: OnSuspectClicked(id) → 그 사람 바만 펼침
//  - 전체 화면으로 축소하면:            OnFocusCleared()    → 모든 바 접힘(숨김)
//  - 채팅 응답 중에는:                   OnChatResult(...)   → 포커스 중인 사람이면 변화 표시
// 값은 용의자별로 계속 저장되므로, 다시 포커스하면 마지막 값이 그대로 보인다.
public class SuspectPressureUI : MonoBehaviour
{
    [SerializeField] Camera worldCamera;
    [SerializeField] Vector2 screenOffset = new Vector2(150f, 0f); // 얼굴 기준 오른쪽 픽셀 거리
    [SerializeField] List<SuspectSlot> slots = new List<SuspectSlot>();

    readonly Dictionary<int, SuspectSlot> byId = new Dictionary<int, SuspectSlot>();
    int focusedId = -1;

    void Awake()
    {
        foreach (var s in slots) byId[s.suspectId] = s;
    }

    void LateUpdate()
    {
        foreach (var s in slots)
        {
            if (!s.revealed || s.faceAnchor == null) continue;

            Vector3 sp = worldCamera.WorldToScreenPoint(s.faceAnchor.position);
            // Screen Space - Overlay 캔버스에서는 transform.position이 화면 픽셀 좌표
            s.bar.transform.position = new Vector3(sp.x + screenOffset.x, sp.y + screenOffset.y, 0f);
        }
    }

    // 게임 시작 시 또는 저장값 복원 시 호출
    public void SetInitial(int id, int value)
    {
        byId[id].value = value;
    }

    // 좌클릭으로 한 명을 확대(포커스)할 때 호출.
    // 그 사람 바만 펼치고, 나머지는 접어 둔다.
    public void OnSuspectClicked(int id)
    {
        if (focusedId == id) return;
        focusedId = id;

        foreach (var s in slots)
        {
            bool isTarget = s.suspectId == id;
            s.revealed = isTarget;
            if (isTarget) s.bar.Open(s.value);
            else s.bar.Close();
        }
    }

    // 전체 화면으로 축소할 때 호출 (축소 연출을 시작하는 시점에 부르면 됨).
    // 모든 바를 접어서 숨긴다.
    public void OnFocusCleared()
    {
        focusedId = -1;

        foreach (var s in slots)
        {
            s.revealed = false;
            s.bar.Close();
        }
    }

    // 채팅 한 번의 서버 응답(handle_question 결과)을 받았을 때 호출.
    // 포커스 중인 용의자일 때만 바가 움직이고, 아니면 값만 저장한다.
    public void OnChatResult(int id, int before, int after)
    {
        var s = byId[id];
        s.value = after;

        if (focusedId == id)
            s.bar.ShowChange(before, after);   // 변화 없으면 아무 일도 안 함
    }
}
