using PokerKing.Core;
using UnityEngine;

namespace PokerKing.LobbyScene
{
    /// <summary>
    /// The lobby launcher ensures that the persistent game manager is initialized.
    /// </summary>
    public class LobbySceneRoot : MonoBehaviour
    {
        private void Awake()
        {
            var _ = GameManager.Instance;
        }
    }
}
