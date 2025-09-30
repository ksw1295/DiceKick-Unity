using UnityEngine;

public enum Team { TeamA, TeamB } // A팀, B팀 선택지

public class PlayerUnit : MonoBehaviour
{
    public Team playerTeam; // 이 선수가 소속된 팀
}