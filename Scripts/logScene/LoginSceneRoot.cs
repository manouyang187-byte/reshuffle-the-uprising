using PokerKing.Core;
using UnityEngine;

namespace PokerKing.LoginSceneNS
{
    /// <summary>
    /// Entry point attached to a persistent object in LoginScene.
    /// Ensure that GameManager bootstraps services on the first launch.
    /// </summary>
    [DefaultExecutionOrder(-500)]
    public class LoginSceneRoot : MonoBehaviour
    {
        private void Awake()
        {
            var _ = GameManager.Instance; // Trigger singleton initialization.
        }
    }
}
