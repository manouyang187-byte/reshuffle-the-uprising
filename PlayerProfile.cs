using System; // 需要引用 System 来使用 Action
using System.Collections.Generic;
using UnityEngine;
using System.Linq;

public class PlayerProfile : MonoBehaviour
{
    [SerializeField] private HandManager handManager; // 拖拽 HandManager 组件到此
    [SerializeField] private HandUI handUI; // 拖拽 HandUI 组件到此（Unity中需要配置）
    [SerializeField] private int playerID = 1; // 玩家 1 或 2
    public int PlayerID => playerID;
    public int Score { get; private set; } = 0;
    public HandManager Hand => handManager;
    public HandUI HandUI => handUI; // 暴露 HandUI 供外部访问


    // 下一回合生效的惩罚

    private void Awake()
    {
        // 确保 HandManager 和 HandUI 都已配置
        if (handManager == null)
        {
            Debug.LogError($"Player {playerID}: HandManager 未配置!");
        }
        if (handUI == null)
        {
            Debug.LogError($"Player {playerID}: HandUI 未配置!");
        }
    }

    private void Start()
    {
        // 订阅 HandManager 的手牌更新事件，当手牌更新时自动更新 UI
        if (handManager != null && handUI != null)
        {
            handManager.OnHandUpdated += handUI.DealNewHand;
            Debug.Log($"Player {playerID}: HandManager 和 HandUI 已连接");
        }
    }

    private void OnDestroy()
    {
        // 取消订阅，避免内存泄漏
        if (handManager != null && handUI != null)
        {
            handManager.OnHandUpdated -= handUI.DealNewHand;
        }
    }

    public void AddScore(int points)
    {
        Score += points;

        // 通知 ScoreboardUI 更新
        GameManager.Instance.UpdateScoreboard();
    }
}
