using PokerKing.Core;
using PokerKing.FightingSceneNS.Controllers;
using PokerKing.FightingSceneNS.Views;
using UnityEngine;

namespace PokerKing.FightingSceneNS
{
    /// <summary>
    /// Ensures the game manager is available and locates battle components
    /// when the Inspector has no assigned references.
    /// </summary>
    public class FightingSceneRoot : MonoBehaviour
    {
        [SerializeField] private BattleController battleController;
        [SerializeField] private BattleView battleView;
        [SerializeField] private BattleViewBinder viewBinder;

        private void Awake()
        {
            var _ = GameManager.Instance;
        }

        private void Start()
        {
            if (battleController == null) battleController = FindObjectOfType<BattleController>(true);
            if (battleView == null) battleView = FindObjectOfType<BattleView>(true);
            if (viewBinder == null)
            {
                viewBinder = FindObjectOfType<BattleViewBinder>(true);
                if (viewBinder == null)
                {
                    var go = new GameObject("BattleViewBinder");
                    viewBinder = go.AddComponent<BattleViewBinder>();
                }
            }
        }
    }
}
