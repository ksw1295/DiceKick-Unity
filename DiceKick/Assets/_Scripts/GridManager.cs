using UnityEngine;
using System.Collections.Generic; // Dictionary를 사용하기 위해 추가

public class GridManager : MonoBehaviour
{
    // ### 수정: 생성된 타일들을 좌표로 저장할 Dictionary(사전) 추가 ###
    // static으로 선언하여 다른 스크립트(GameManager)에서 쉽게 접근할 수 있게 합니다.
    public static Dictionary<Vector2Int, GameObject> grid = new Dictionary<Vector2Int, GameObject>();

    [Header("Grid Settings")]
    [SerializeField] private GameObject hexTilePrefab;
    [SerializeField] private int gridWidth = 11;
    [SerializeField] private int gridHeight = 9;

    [Header("Tile Offset")]
    [SerializeField] private float tileXOffset = 0.75f;
    [SerializeField] private float tileYOffset = 0.87f;

    // ### 수정: Awake() 함수로 변경 ###
    // Start()보다 먼저 호출되어, GameManager가 타일 정보를 사용할 때 문제가 없도록 합니다.
    void Awake()
    {
        CreateHexGrid();
    }

    void CreateHexGrid()
    {
        if (hexTilePrefab == null) { /* ... */ return; }

        grid.Clear(); // 게임 시작 시 그리드를 초기화

        for (int x = 0; x < gridWidth; x++)
        {
            for (int y = 0; y < gridHeight; y++)
            {
                float xPos = x * tileXOffset;
                float yPos = y * tileYOffset;
                if (x % 2 != 0) { yPos += tileYOffset / 2f; }
                Vector2 tilePosition = new Vector2(xPos, yPos);
                GameObject tile = Instantiate(hexTilePrefab, tilePosition, Quaternion.identity);
                tile.name = $"Hex_{x}_{y}";
                tile.transform.SetParent(this.transform);

                // ### 수정: 생성된 타일을 grid Dictionary에 추가 ###
                grid.Add(new Vector2Int(x, y), tile);
            }
        }
    }
}