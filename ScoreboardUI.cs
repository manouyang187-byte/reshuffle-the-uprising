using UnityEngine;
using UnityEngine.UI;
using TMPro; // 推荐使用 TextMeshPro

public class ScoreboardUI : MonoBehaviour
{
    [Header("Player A UI")]
    [SerializeField] private TMP_Text playerAScoreText;

    [Header("Player B UI")]
    [SerializeField] private TMP_Text playerBScoreText;


    public void UpdateScoreboard(PlayerProfile playerA, PlayerProfile playerB)
    {
        UpdatePlayerUI(playerA, playerAScoreText);
        UpdatePlayerUI(playerB, playerBScoreText);
    }


    private void UpdatePlayerUI(PlayerProfile profile, TMP_Text scoreText)
    {
        // 1. 更新分数
        scoreText.text = $" {profile.Score}";
    }
 
}

