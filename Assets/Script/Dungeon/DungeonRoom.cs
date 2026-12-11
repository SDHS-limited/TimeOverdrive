using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public class DungeonRoom : MonoBehaviour
{
    [Header("타일맵")]
    [SerializeField] private Tilemap floorTilemap;
    [SerializeField] private Tilemap wallTilemap;

    [Header("바닥 스프라이트")]
    [SerializeField] private Sprite[] floorSprites;

    [Header("벽 스프라이트")]
    [SerializeField] private Sprite topWall;
    [SerializeField] private Sprite bottomWall;
    [SerializeField] private Sprite leftWall;
    [SerializeField] private Sprite rightWall;

    [Header("모서리 스프라이트")]
    [SerializeField] private Sprite topLeftCorner;
    [SerializeField] private Sprite topRightCorner;
    [SerializeField] private Sprite bottomLeftCorner;
    [SerializeField] private Sprite bottomRightCorner;

    [Header("출입구")]
    [SerializeField, Min(1)] private int doorSize = 2;

    private static readonly Color PassageColor = new(1f, 0.86f, 0.72f, 1f);

    private int width;
    private int height;

    // 생성된 타일 저장
    private Dictionary<Sprite, Tile> floorTiles = new();
    private Dictionary<Sprite, Tile> wallTiles = new();

    private readonly List<Enemy> aliveEnemies = new();
    public bool IsCleared { get; private set; }
    public event System.Action<DungeonRoom> RoomCleared;

    public void GenerateRoom(
        int roomWidth,
        int roomHeight,
        bool up,
        bool down,
        bool left,
        bool right)
    {
        width = roomWidth;
        height = roomHeight;

        floorTilemap.ClearAllTiles();
        wallTilemap.ClearAllTiles();

        GenerateFloor();
        GenerateWalls(up, down, left, right);
    }

    public void GenerateCorridor(int length, int passageWidth, bool horizontal)
    {
        floorTilemap.ClearAllTiles();
        wallTilemap.ClearAllTiles();

        // 복도에는 기본 바닥을 반복해서 출입구로 이어지는 길을 보여 준다.
        Sprite floor = floorSprites == null
            ? null
            : System.Array.Find(floorSprites, sprite => sprite != null);

        for (int step = 0; step < length; step++)
        {
            for (int across = 0; across < passageWidth; across++)
            {
                Vector3Int cell = horizontal
                    ? new Vector3Int(step, across, 0)
                    : new Vector3Int(across, step, 0);
                SetSprite(floorTilemap, cell, floor, false);
                TintPassage(cell);
            }

            // 복도 양옆에만 벽을 세워 양쪽 방으로 통과할 수 있게 한다.
            if (horizontal)
            {
                SetSprite(wallTilemap, new Vector3Int(step, -1, 0), bottomWall, true);
                SetSprite(wallTilemap, new Vector3Int(step, passageWidth, 0), topWall, true);
            }
            else
            {
                SetSprite(wallTilemap, new Vector3Int(-1, step, 0), leftWall, true);
                SetSprite(wallTilemap, new Vector3Int(passageWidth, step, 0), rightWall, true);
            }
        }
    }

    // 바닥 생성
    private void GenerateFloor()
    {
        if (floorSprites == null || floorSprites.Length == 0)
            return;

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                // 랜덤 바닥 스프라이트 선택
                Sprite sprite = floorSprites[
                    Random.Range(0, floorSprites.Length)
                ];

                SetSprite(
                    floorTilemap,
                    GetTilePosition(x, y),
                    sprite,
                    false
                );
            }
        }
    }

    // 벽 생성
    private void GenerateWalls(
        bool up,
        bool down,
        bool left,
        bool right)
    {
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                bool isTop = y == height - 1;
                bool isBottom = y == 0;
                bool isLeft = x == 0;
                bool isRight = x == width - 1;

                // 내부 공간은 벽 생성 X
                if (!isTop && !isBottom &&
                    !isLeft && !isRight)
                    continue;

                Vector3Int cell = GetTilePosition(x, y);
                bool isHorizontalDoor = ((isTop && up) || (isBottom && down)) && IsDoor(cell.x, width);
                bool isVerticalDoor = ((isLeft && left) || (isRight && right)) && IsDoor(cell.y, height);
                if (isHorizontalDoor || isVerticalDoor)
                {
                    TintPassage(cell);
                    continue;
                }

                Sprite wallSprite = GetWallSprite(
                    isTop,
                    isBottom,
                    isLeft,
                    isRight
                );

                SetSprite(
                    wallTilemap,
                    cell,
                    wallSprite,
                    true
                );
            }
        }
    }

    // 위치에 맞는 벽 스프라이트 반환
    private Sprite GetWallSprite(
        bool top,
        bool bottom,
        bool left,
        bool right)
    {
        // 모서리
        if (top && left)
            return topLeftCorner != null
                ? topLeftCorner : topWall;

        if (top && right)
            return topRightCorner != null
                ? topRightCorner : topWall;

        if (bottom && left)
            return bottomLeftCorner != null
                ? bottomLeftCorner : bottomWall;

        if (bottom && right)
            return bottomRightCorner != null
                ? bottomRightCorner : bottomWall;

        // 일반 벽
        if (top)
            return topWall;

        if (bottom)
            return bottomWall;

        if (left)
            return leftWall;

        if (right)
            return rightWall;

        return null;
    }

    // 스프라이트를 타일로 변환 후 배치
    private void SetSprite(
        Tilemap tilemap,
        Vector3Int position,
        Sprite sprite,
        bool hasCollider)
    {
        if (sprite == null)
            return;

        Dictionary<Sprite, Tile> cache =
            hasCollider ? wallTiles : floorTiles;

        // 기존에 만들어진 타일이 없다면 생성
        if (!cache.TryGetValue(sprite, out Tile tile))
        {
            tile = ScriptableObject.CreateInstance<Tile>();

            tile.sprite = sprite;

            tile.colliderType = hasCollider
                ? Tile.ColliderType.Grid
                : Tile.ColliderType.None;

            cache.Add(sprite, tile);
        }

        tilemap.SetTile(position, tile);
    }

    // 방의 출입구와 복도에 같은 너비와 시작 칸을 사용한다.
    public int GetDoorWidth(int wallLength)
    {
        return Mathf.Clamp(doorSize, 1, Mathf.Max(1, wallLength - 2));
    }

    public int GetDoorStartCell(int wallLength)
    {
        return (wallLength - GetDoorWidth(wallLength)) / 2 - wallLength / 2;
    }

    public bool ContainsInterior(Vector3 worldPosition)
    {
        // 벽과 출입구가 놓인 테두리 한 칸을 제외한다.
        Vector3Int cell = floorTilemap.WorldToCell(worldPosition);
        Vector3Int min = GetTilePosition(1, 1);
        Vector3Int max = GetTilePosition(width - 1, height - 1);
        return cell.x >= min.x && cell.x < max.x
            && cell.y >= min.y && cell.y < max.y;
    }

    public void PlaceEnemies(IReadOnlyList<GameObject> enemyPrefabs, int enemiesPerRoom, PlayerController player = null)
    {
        // 좁은 방에서도 벽을 피하고, 여유가 있으면 출입구에서 한 칸 더 띄운다.
        int marginX = width >= 5 ? 2 : 1;
        int marginY = height >= 5 ? 2 : 1;
        List<Vector3Int> freeCells = new();
        for (int x = marginX; x < width - marginX; x++)
        {
            for (int y = marginY; y < height - marginY; y++)
            {
                Vector3Int cell = GetTilePosition(x, y);
                if (floorTilemap.HasTile(cell))
                    freeCells.Add(cell);
            }
        }

        int limit = Mathf.Min(enemiesPerRoom, freeCells.Count);
        if (limit <= 0)
            return;

        int count = Random.Range(1, limit + 1);

        // 몬스터 종류는 매번 뽑고, 사용한 칸은 목록에서 뺀다.
        for (int i = 0; i < count; i++)
        {
            int index = Random.Range(0, freeCells.Count);
            GameObject enemyPrefab = enemyPrefabs[Random.Range(0, enemyPrefabs.Count)];
            Vector3 position = floorTilemap.GetCellCenterWorld(freeCells[index]);
            GameObject spawnedEnemy = Instantiate(enemyPrefab, position, Quaternion.identity, transform);
            if (spawnedEnemy.TryGetComponent(out Enemy enemy))
                enemy.Initialize(player, this);
                aliveEnemies.Add(enemy);
            freeCells.RemoveAt(index);
        }
    }

    private bool IsDoor(int cell, int wallLength)
    {
        int start = GetDoorStartCell(wallLength);
        return cell >= start && cell < start + GetDoorWidth(wallLength);
    }

    private void TintPassage(Vector3Int cell)
    {
        floorTilemap.RemoveTileFlags(cell, TileFlags.LockColor);
        floorTilemap.SetColor(cell, PassageColor);
    }

    // 방 중심을 원점으로 설정
    private Vector3Int GetTilePosition(int x, int y)
    {
        return new Vector3Int(
            x - width / 2,
            y - height / 2,
            0
        );
    }
    // DungeonRoom 클래스 하단(OnDestroy 위 등)에 메서드 추가
    public void NotifyEnemyDefeated(Enemy enemy)
    {
        if (IsCleared)
            return;
    
        aliveEnemies.Remove(enemy);
        if (aliveEnemies.Count == 0)
        {
            IsCleared = true;
            RoomCleared?.Invoke(this);
        }
    }
    // 런타임에 생성한 타일 정리
    private void OnDestroy()
    {
        foreach (Tile tile in floorTiles.Values)
            Destroy(tile);

        foreach (Tile tile in wallTiles.Values)
            Destroy(tile);
    }
}
