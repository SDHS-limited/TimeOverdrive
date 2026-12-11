using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

public class DungeonGenerator : MonoBehaviour
{
    [Header("던전 설정")]
    [SerializeField] private DungeonRoom roomPrefab;
    [SerializeField, Min(1)] private int roomCount = 11;

    [Header("방 크기")]
    [SerializeField, Min(4)] private int roomWidth = 16;
    [SerializeField, Min(4)] private int roomHeight = 12;

    [Header("복도")]
    [SerializeField, Min(0)] private int corridorLength = 4;

    [Header("적 배치")]
    [SerializeField] private List<GameObject> enemyPrefabs = new();
    [Tooltip("방마다 1마리부터 이 값까지 무작위로 배치합니다. 0이면 배치하지 않습니다.")]
    [SerializeField, Min(0), FormerlySerializedAs("maxEnemiesPerRoom")] private int enemiesPerRoom = 3;

    [Header("플레이어")]
    [SerializeField] private Transform player;

    [Header("방 진입 감지")]
    [SerializeField] private bool logRoomChanges = true;

    [Header("방 카메라")]
    [SerializeField] private Camera roomCamera;

    private List<Vector2Int> roomPositions = new();

    private Dictionary<Vector2Int, DungeonRoom> rooms = new();

    public DungeonRoom CurrentRoom { get; private set; }
    public event System.Action<DungeonRoom> RoomEntered;
    public event System.Action<DungeonRoom> RoomExited;
    public event System.Action<DungeonRoom> RoomCleared;

    private Vector2Int cameraRoomPosition;
    private CameraManager cameraManager;
    private Vector3 cameraFollowPosition;
    private Vector3 cameraVelocity;

    private int RoomStepX => roomWidth + corridorLength;
    private int RoomStepY => roomHeight + corridorLength;

    private Vector2Int[] directions =
    {
        Vector2Int.up,
        Vector2Int.down,
        Vector2Int.left,
        Vector2Int.right
    };

    private void Start()
    {
        GenerateDungeon();
    }

    // 던전 생성
    private void GenerateDungeon()
    {
        GeneratePositions();
        CreateRooms();
        ConnectRooms();
        PlaceEnemies();
        SetPlayerPosition();
        SetUpCamera();
    }

    // 방 좌표 생성
    private void GeneratePositions()
    {
        roomPositions.Clear();

        // 시작 방 생성
        roomPositions.Add(Vector2Int.zero);

        while (roomPositions.Count < roomCount)
        {
            List<Vector2Int> candidates = new();

            foreach (Vector2Int position in roomPositions)
            {
                foreach (Vector2Int direction in directions)
                {
                    Vector2Int nextPosition =
                        position + direction;

                    if (roomPositions.Contains(nextPosition))
                        continue;

                    if (candidates.Contains(nextPosition))
                        continue;

                    candidates.Add(nextPosition);
                }
            }

            if (candidates.Count == 0)
                break;

            int randomIndex =
                Random.Range(0, candidates.Count);

            roomPositions.Add(candidates[randomIndex]);
        }
    }

    // 방 프리팹 생성
    private void CreateRooms()
    {
        foreach (Vector2Int position in roomPositions)
        {
            Vector3 worldPosition = transform.position +
                new Vector3(
                    position.x * RoomStepX,
                    position.y * RoomStepY,
                    0f
                );

            DungeonRoom room = Instantiate(
                roomPrefab,
                worldPosition,
                Quaternion.identity,
                transform
            );

            room.name =
                $"Room_{position.x}_{position.y}";

            rooms.Add(position, room);
            room.RoomCleared += HandleRoomCleared;
        }
    }

    // 방 연결 및 타일맵 생성
    private void ConnectRooms()
    {
        foreach (var entry in rooms)
        {
            Vector2Int position = entry.Key;
            DungeonRoom room = entry.Value;

            bool up = rooms.ContainsKey(
                position + Vector2Int.up);

            bool down = rooms.ContainsKey(
                position + Vector2Int.down);

            bool left = rooms.ContainsKey(
                position + Vector2Int.left);

            bool right = rooms.ContainsKey(
                position + Vector2Int.right);

            room.GenerateRoom(
                roomWidth,
                roomHeight,
                up,
                down,
                left,
                right
            );

            if (corridorLength == 0)
                continue;

            // 위쪽과 오른쪽만 만들면 같은 복도를 두 번 배치하지 않는다.
            if (up)
                CreateCorridor(room, position, false);
            if (right)
                CreateCorridor(room, position, true);
        }
    }

    private void PlaceEnemies()
    {
        if (enemiesPerRoom <= 0)
            return;

        List<GameObject> availablePrefabs = enemyPrefabs.FindAll(prefab => prefab != null);
        if (availablePrefabs.Count == 0)
            return;

        PlayerController playerController = player != null ? player.GetComponent<PlayerController>() : null;
        foreach (var entry in rooms)
        {
            if (entry.Key != Vector2Int.zero)
                entry.Value.PlaceEnemies(availablePrefabs, enemiesPerRoom, playerController);
        }
    }

    private void CreateCorridor(DungeonRoom room, Vector2Int position, bool horizontal)
    {
        int wallLength = horizontal ? roomHeight : roomWidth;
        int doorStart = room.GetDoorStartCell(wallLength);
        int doorWidth = room.GetDoorWidth(wallLength);

        // 방 바깥 첫 칸에서 시작하고, 반대편 출입구 앞에서 끝난다.
        Vector3 offset = horizontal
            ? new Vector3(roomWidth - roomWidth / 2, doorStart, 0f)
            : new Vector3(doorStart, roomHeight - roomHeight / 2, 0f);

        DungeonRoom corridor = Instantiate(
            roomPrefab,
            room.transform.position + offset,
            Quaternion.identity,
            transform
        );
        string direction = horizontal ? "Right" : "Up";
        corridor.name = $"Corridor_{position.x}_{position.y}_{direction}";
        corridor.GenerateCorridor(corridorLength, doorWidth, horizontal);
    }

    // 플레이어 시작 위치
    private void SetPlayerPosition()
    {
        if (player == null)
            return;

        player.position =
            rooms[Vector2Int.zero].transform.position;
    }

    private void SetUpCamera()
    {
        if (roomCamera == null)
            return;

        cameraManager = roomCamera.GetComponent<CameraManager>();
        if (cameraManager == null)
        {
            float fitHeight = (roomHeight + 1f) / 2f;
            float fitWidth = (roomWidth + 1f) / (2f * roomCamera.aspect);
            roomCamera.orthographicSize = Mathf.Max(roomCamera.orthographicSize, fitHeight, fitWidth);
        }

        cameraRoomPosition = Vector2Int.zero;
        SetCameraPosition(GetRoomCameraPosition(cameraRoomPosition));
    }

    private void LateUpdate()
    {
        if (player == null || rooms.Count == 0)
        {
            SetCurrentRoom(null);
            return;
        }

        Vector3 position = player.position - transform.position;
        Vector2Int closestRoom = new Vector2Int(
            Mathf.RoundToInt((position.x - (roomWidth % 2) * 0.5f) / RoomStepX),
            Mathf.RoundToInt((position.y - (roomHeight % 2) * 0.5f) / RoomStepY)
        );

        // 카메라는 복도에서도 움직이지만 진입은 방 안쪽에 들어갔을 때만 감지한다.
        DungeonRoom enteredRoom = rooms.TryGetValue(closestRoom, out DungeonRoom nearbyRoom)
            && nearbyRoom.ContainsInterior(player.position) ? nearbyRoom : null;
        SetCurrentRoom(enteredRoom);

        if (roomCamera == null)
            return;

        if (rooms.ContainsKey(closestRoom))
            cameraRoomPosition = closestRoom;

        Vector3 nextPosition = Vector3.SmoothDamp(
            cameraFollowPosition, GetCameraTarget(), ref cameraVelocity, 0.16f);
        SetCameraPosition(nextPosition);
    }

    private void SetCurrentRoom(DungeonRoom nextRoom)
    {
        if (CurrentRoom == nextRoom)
            return;

        DungeonRoom previousRoom = CurrentRoom;
        CurrentRoom = nextRoom;

        if (previousRoom != null)
        {
            if (logRoomChanges)
                Debug.Log($"방 이탈 · {previousRoom.name}", this);
            RoomExited?.Invoke(previousRoom);
        }

        if (nextRoom != null)
        {
            if (logRoomChanges)
                Debug.Log($"방 진입 · {nextRoom.name}", this);
            RoomEntered?.Invoke(nextRoom);
        }
        }

    // SetCurrentRoom 근처에 핸들러 추가
    private void HandleRoomCleared(DungeonRoom room)
    {
        if (logRoomChanges)
            Debug.Log($"방 클리어 · {room.name}", this);

        RoomCleared?.Invoke(room);
    }

    private void SetCameraPosition(Vector3 position)
    {
        cameraFollowPosition = position;
        if (cameraManager != null)
            cameraManager.SetBasePosition(position);
        else
            roomCamera.transform.position = position;
    }

    private Vector3 GetCameraTarget()
    {
        Vector3 center = GetRoomCameraPosition(cameraRoomPosition);
        Vector3 offset = player.position - center;
        float pastSideWall = Mathf.Abs(offset.x) - roomWidth / 2f;
        float pastEndWall = Mathf.Abs(offset.y) - roomHeight / 2f;

        if (corridorLength == 0 || (pastSideWall <= 0f && pastEndWall <= 0f))
            return center;

        // 복도에서는 플레이어가 이동한 거리에 맞춰 다음 방을 보여 준다.
        bool horizontal = pastSideWall > 0f;
        float distance = horizontal ? pastSideWall : pastEndWall;
        float direction = horizontal ? offset.x : offset.y;
        Vector2Int step = horizontal ? Vector2Int.right : Vector2Int.up;
        Vector2Int nextRoom = cameraRoomPosition + step * (direction > 0f ? 1 : -1);
        if (!rooms.ContainsKey(nextRoom))
            return center;

        return Vector3.Lerp(center, GetRoomCameraPosition(nextRoom), distance / corridorLength);
    }

    private Vector3 GetRoomCameraPosition(Vector2Int roomPosition)
    {
        Vector3 center = rooms[roomPosition].transform.position;
        center.x += (roomWidth % 2) * 0.5f;
        center.y += (roomHeight % 2) * 0.5f;
        center.z = roomCamera.transform.position.z;
        return center;
    }
}
