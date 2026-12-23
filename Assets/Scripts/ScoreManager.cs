using UnityEngine;

public class ScoreManager : MonoBehaviour
{
    public int teamOneScore;
    public int teamTwoScore;

    public void ResetScore()
    {
        teamOneScore = 0;
        teamTwoScore = 0;
    }

    public void AddPoints(int winningSeat, int points)
    {
        if (winningSeat % 2 == 0)
            teamOneScore += points;
        else
            teamTwoScore += points;
    }

    public int GetWinningTeam()
    {
        if (teamOneScore > teamTwoScore) return 1;
        if (teamTwoScore > teamOneScore) return 2;
        return 0;
    }
}
