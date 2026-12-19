using PokerKing.Core;
using PokerKing.FightingSceneNS.Events;
using UnityEngine;

namespace PokerKing.FightingSceneNS.Controllers
{
    /// <summary>
    /// Counts down a phase and invokes the timeout callback at zero.
    /// </summary>
    public class PhaseTimerController : MonoBehaviour
    {
        public float Remaining { get; private set; }
        public bool Running { get; private set; }

        private System.Action _onTimeout;

        public void Begin(float seconds, System.Action onTimeout)
        {
            Remaining = seconds;
            Running = seconds > 0f;
            _onTimeout = onTimeout;
        }

        public void Stop()
        {
            Running = false;
            _onTimeout = null;
        }

        private void Update()
        {
            if (!Running) return;
            Remaining -= Time.deltaTime;
            EventBus.Publish(new TimerTickEvent { RemainingSeconds = Mathf.Max(0f, Remaining) });
            if (Remaining <= 0f)
            {
                Running = false;
                var cb = _onTimeout;
                _onTimeout = null;
                cb?.Invoke();
            }
        }
    }
}
