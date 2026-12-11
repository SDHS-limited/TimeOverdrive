using UnityEngine;
using TMPro;

public class TimeScaleSelector : MonoBehaviour
{
    [Header("참조")]
    [SerializeField] private DungeonGenerator dungeonGenerator;

    [Header("UI 연결")]
    [SerializeField] private RectTransform YellowBox;
    [SerializeField] private RectTransform[] speedSlots;  // 1, 2, 3, 4 순서대로 연결
    [SerializeField] private TextMeshProUGUI[] slotTexts; // 잠금 색상 표시용
    [SerializeField] private float moveSpeed = 15f;

    [Header("배속 설정")]
    [SerializeField] private float unlockedBaseSpeed = 1.0f; // 방 클리어마다 +0.1
    [SerializeField] private Color unlockedColor = Color.white;
    [SerializeField] private Color lockedColor = new(1f, 1f, 1f, 0.3f);

    private int currentIndex = 0; // 0 = 1배속, 1 = 2배속, 2 = 3배속, 3 = 4배속

    // 해금된 최대 슬롯 인덱스 (2.0 이상이면 인덱스 1 = '2'까지 이동 가능)
    private int MaxUnlockedIndex =>
        Mathf.Clamp(Mathf.FloorToInt(unlockedBaseSpeed) - 1, 0, speedSlots.Length - 1);

    private void OnEnable()
    {
        if (dungeonGenerator != null)
            dungeonGenerator.RoomCleared += OnRoomCleared;
    }

    private void OnDisable()
    {
        if (dungeonGenerator != null)
            dungeonGenerator.RoomCleared -= OnRoomCleared;
    }

    private void Start()
    {
        UpdateSlotVisuals();
        SnapHighlightToCurrent();
        ApplyTimeScale();
    }

    private void Update()
    {
        // Q: 위로(낮은 배속), E: 아래로(높은 배속)
        if (Input.GetKeyDown(KeyCode.Q))
            ChangeIndex(currentIndex - 1);
        else if (Input.GetKeyDown(KeyCode.E))
            ChangeIndex(currentIndex + 1);

        MoveHighlight();
    }

    private void OnRoomCleared(DungeonRoom room)
    {
        // 부동소수점 오차(1.999999f) 방지를 위해 소수 첫째 자리에서 반올림
        unlockedBaseSpeed = Mathf.Round((unlockedBaseSpeed + 0.1f) * 10f) / 10f;
        unlockedBaseSpeed = Mathf.Min(unlockedBaseSpeed, speedSlots.Length);

        UpdateSlotVisuals();
        ApplyTimeScale();
    }

    private void ChangeIndex(int newIndex)
    {
        int clamped = Mathf.Clamp(newIndex, 0, MaxUnlockedIndex);
        if (clamped == currentIndex)
            return;

        currentIndex = clamped;
        ApplyTimeScale();
    }

    private void ApplyTimeScale()
    {
        // [옵션 A] 1, 2, 3, 4 선택한 칸의 정수 배속으로만 동작 (10방 깨면 2배속 해금)
        Time.timeScale = currentIndex + 1;

        // [옵션 B] 만약 방 1개 깰 때마다 실제 속도도 1.1, 1.2... 같이 오르고
        //          Q/E로는 1.0 단위로 내리거나 올리는 방식이라면 위 줄 대신 아래 주석을 사용하세요:
        // float selectedMax = currentIndex + 1;
        // Time.timeScale = Mathf.Min(unlockedBaseSpeed, selectedMax);

        Time.fixedDeltaTime = 0.02f * Time.timeScale;
    }

    private void MoveHighlight()
    {
        if (YellowBox == null || speedSlots.Length == 0)
            return;

        Vector2 targetPos = YellowBox.anchoredPosition;
        targetPos.y = speedSlots[currentIndex].anchoredPosition.y;

        YellowBox.anchoredPosition = Vector2.Lerp(
            YellowBox.anchoredPosition,
            targetPos,
            Time.unscaledDeltaTime * moveSpeed
        );
    }

    private void SnapHighlightToCurrent()
    {
        if (YellowBox == null || speedSlots.Length == 0)
            return;

        Vector2 pos = YellowBox.anchoredPosition;
        pos.y = speedSlots[currentIndex].anchoredPosition.y;
        YellowBox.anchoredPosition = pos;
    }

    private void UpdateSlotVisuals()
    {
        int maxIdx = MaxUnlockedIndex;
        for (int i = 0; i < slotTexts.Length; i++)
        {
            if (slotTexts[i] != null)
                slotTexts[i].color = (i <= maxIdx) ? unlockedColor : lockedColor;
        }
    }
}