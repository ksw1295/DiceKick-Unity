using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Collections; // 코루틴을 사용하기 위해 필요
using System.Collections.Generic;
using UnityEngine.EventSystems;

public enum ActionType { None, Move, Pass, Shoot }

public class GameManager : MonoBehaviour
{
    [Header("Prefabs")]
    public GameObject teamA_Prefab;
    public GameObject teamB_Prefab;
    public GameObject ballPrefab;

    [Header("Team Settings")]
    public List<Vector2Int> teamA_StartCoords;
    public List<Vector2Int> teamB_StartCoords;

    [Header("UI Elements")]
    public TextMeshProUGUI apText;
    public TextMeshProUGUI turnText;
    public TextMeshProUGUI actionResultText; // ### 새로 추가: 행동 결과 텍스트 ###
    public Button diceRollButton;
    public Button turnEndButton;
    public List<Button> actionButtons;

    [Header("Game State")]
    public Team currentTurn;
    public int currentAP = 0;
    public ActionType currentAction;
    
    [Header("Internal Variables")]
    public GameObject selectedPlayer;
    public GameObject playerWithBall;
    private GameObject ballInstance;
    private Camera mainCamera;
    private bool hasRolledDice = false;

    void Start()
    {
        mainCamera = Camera.main;
        if(actionResultText != null) actionResultText.gameObject.SetActive(false);
        SpawnTeamsAndBall();
        currentTurn = Team.TeamA;
        StartNewTurn();
    }

    void LateUpdate() { /* 이전과 동일 */ if (playerWithBall != null && ballInstance != null) { ballInstance.transform.position = playerWithBall.transform.position; } }
    void Update() { /* 이전과 동일 */ if (!hasRolledDice) return; if (Input.GetMouseButtonDown(0)) { if (EventSystem.current.IsPointerOverGameObject()) return; Vector2 mousePos = mainCamera.ScreenToWorldPoint(Input.mousePosition); RaycastHit2D hit = Physics2D.Raycast(mousePos, Vector2.zero); if (hit.collider != null) { if (selectedPlayer != null && (currentAction == ActionType.Pass || currentAction == ActionType.Shoot)) { int cost = GetActionCost(currentAction); TryPerformAction(cost, hit.collider.transform.position); } else if (hit.collider.CompareTag("Player")) { SelectPlayer(hit.collider.gameObject); } else if (hit.collider.CompareTag("HexTile") && selectedPlayer != null) { int cost = GetActionCost(currentAction); TryPerformAction(cost, hit.collider.transform.position); } } else { DeselectPlayer(); } } }
    void SpawnTeamsAndBall() { /* 이전과 동일 */ foreach (var coords in teamA_StartCoords) { if (GridManager.grid.TryGetValue(coords, out GameObject tile)) { GameObject player = Instantiate(teamA_Prefab, tile.transform.position, Quaternion.identity); if (playerWithBall == null) { playerWithBall = player; } } } foreach (var coords in teamB_StartCoords) { if (GridManager.grid.TryGetValue(coords, out GameObject tile)) { Instantiate(teamB_Prefab, tile.transform.position, Quaternion.identity); } } if (playerWithBall != null && ballPrefab != null) { ballInstance = Instantiate(ballPrefab, playerWithBall.transform.position, Quaternion.identity); ballInstance.GetComponent<Collider2D>().enabled = false; } Debug.Log("모든 팀 선수와 공 생성 완료!"); }
    
    void TryPerformAction(int cost, Vector2 targetPosition)
    {
        // AP 및 비용 체크
        if (currentAP < cost || cost == 0)
        {
            Debug.Log("AP가 부족하거나 액션이 선택되지 않았습니다.");
            return;
        }

        // AP 선불 소모
        currentAP -= cost;
        UpdateUI();

        // '이동' 액션일 경우, 거리 체크 후 항상 성공
        if (currentAction == ActionType.Move)
        {
            float distance = Vector2.Distance(selectedPlayer.transform.position, targetPosition);
            if (distance > 1.1f)
            {
                Debug.Log("너무 멀리 이동할 수 없습니다!");
                DeselectPlayer();
                return;
            }
            StartCoroutine(ShowResultAndPerformAction(true, targetPosition));
        }
        // '패스'와 '슛'은 주사위 굴려서 성공 여부 결정
        else
        {
            int diceRoll = Random.Range(1, 7);
            bool isSuccess = diceRoll >= 4; // 4, 5, 6이면 성공으로 간주
            
            Debug.Log("액션 주사위 굴림: " + diceRoll + " -> " + (isSuccess ? "성공!" : "실패!"));
            
            StartCoroutine(ShowResultAndPerformAction(isSuccess, targetPosition));
        }
    }

    IEnumerator ShowResultAndPerformAction(bool success, Vector2 targetPosition)
    {
        // '이동'은 결과를 보여줄 필요 없으니 바로 실행
        if (currentAction == ActionType.Move)
        {
            PerformAction(targetPosition);
            yield break; // 코루틴 즉시 종료
        }

        actionResultText.text = success ? "SUCCESS!" : "FAIL...";
        actionResultText.gameObject.SetActive(true);

        yield return new WaitForSeconds(1.5f);

        if (success)
        {
            PerformAction(targetPosition);
        }
        else
        {
            Debug.Log(currentAction + " 행동 실패! (AP만 소모)");
            DeselectPlayer(); // 행동 실패 시 선수 선택만 해제
        }

        actionResultText.gameObject.SetActive(false);
    }
    
    void PerformAction(Vector2 targetPosition) { /* 이전과 동일 */ switch(currentAction) { case ActionType.Move: selectedPlayer.transform.position = targetPosition; if (ballInstance != null && Vector2.Distance(selectedPlayer.transform.position, ballInstance.transform.position) < 0.1f) { playerWithBall = selectedPlayer; Debug.Log(selectedPlayer.name + "이(가) 공을 획득했습니다!"); ballInstance.GetComponent<Collider2D>().enabled = false; } break; case ActionType.Pass: case ActionType.Shoot: Collider2D[] colliders = Physics2D.OverlapCircleAll(targetPosition, 0.1f); GameObject receiver = null; foreach (var collider in colliders) { if (collider.CompareTag("Player")) { receiver = collider.gameObject; break; } } if (receiver != null) { playerWithBall = receiver; ballInstance.GetComponent<Collider2D>().enabled = false; Debug.Log(receiver.name + "이(가) 공을 받았습니다!"); } else { if (ballInstance != null) ballInstance.transform.position = targetPosition; playerWithBall = null; ballInstance.GetComponent<Collider2D>().enabled = true; Debug.Log("빈 공간으로 보냈습니다."); } break; } DeselectPlayer(); }
    public void StartNewTurn() { /* 이전과 동일 */ currentAP = 0; hasRolledDice = false; currentAction = ActionType.None; DeselectPlayer(); UpdateUI(); diceRollButton.interactable = true; turnEndButton.interactable = false; SetActionButtonsInteractable(false); Debug.Log("--- " + currentTurn + "의 턴 시작! ---"); }
    public void EndTurn() { /* 이전과 동일 */ if (currentTurn == Team.TeamA) { currentTurn = Team.TeamB; } else { currentTurn = Team.TeamA; } StartNewTurn(); }
    public void RollDiceForAP() { /* 이전과 동일 */ if (hasRolledDice) return; int diceResult = Random.Range(1, 7); currentAP = diceResult + 2; hasRolledDice = true; Debug.Log("주사위 결과: " + diceResult + ", 총 AP: " + currentAP); UpdateUI(); diceRollButton.interactable = false; turnEndButton.interactable = true; }
    void UpdateUI() { /* 이전과 동일 */ apText.text = "AP: " + currentAP; turnText.text = currentTurn.ToString() + "'s Turn"; }
    void SelectPlayer(GameObject player) { /* 이전과 동일 */ PlayerUnit playerUnit = player.GetComponent<PlayerUnit>(); if (playerUnit != null && playerUnit.playerTeam == currentTurn) { selectedPlayer = player; currentAction = ActionType.Move; Debug.Log(player.name + " 선택됨."); bool hasBall = (selectedPlayer == playerWithBall); actionButtons[0].interactable = hasBall; actionButtons[1].interactable = hasBall; } else { Debug.Log("현재 " + currentTurn + "의 턴입니다. 상대 팀 선수는 선택할 수 없습니다."); } }
    public void SelectAction_Pass() { /* 이전과 동일 */ currentAction = ActionType.Pass; Debug.Log("액션 선택: 패스 (2 AP)"); }
    public void SelectAction_Shoot() { /* 이전과 동일 */ currentAction = ActionType.Shoot; Debug.Log("액션 선택: 슛 (3 AP)"); }
    int GetActionCost(ActionType action) { /* 이전과 동일 */ switch (action) { case ActionType.Move: return 1; case ActionType.Pass: return 2; case ActionType.Shoot: return 3; default: return 0; } }
    void DeselectPlayer() { /* 이전과 동일 */ if (selectedPlayer != null) { selectedPlayer = null; currentAction = ActionType.None; Debug.Log("선택 해제."); SetActionButtonsInteractable(false); } }
    void SetActionButtonsInteractable(bool isInteractable) { /* 이전과 동일 */ if (actionButtons == null) return; foreach (Button button in actionButtons) { button.interactable = isInteractable; } }
}