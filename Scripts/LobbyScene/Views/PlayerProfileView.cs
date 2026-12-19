using System.Threading;
using PokerKing.Core;
using PokerKing.Models;
using PokerKing.Services.Assets;
using PokerKing.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PokerKing.LobbyScene.Views
{
    /// <summary>
    /// Displays the player's portrait, nickname, level and chip balance.
    /// Scene path Canvas/PlayerProfile.
    /// Use the regulator portrait and fall back to X1 when the avatar is missing.
    /// Cancel unfinished portrait loads on destruction.
    /// </summary>
    public class PlayerProfileView : MonoBehaviour
    {
        [SerializeField] private Image playerImage;
        [SerializeField] private TMP_Text playerName;
        [SerializeField] private TMP_Text playerLevel;
        [SerializeField] private TMP_Text playerCoins;

        private CancellationTokenSource _portraitCts;
        private int _portraitToken;

        private void Awake()
        {
            if (playerImage == null) playerImage = transform.Find<Image>("PlayerImage");
            if (playerName == null)  playerName = transform.Find<TMP_Text>("PlayerInfo/PlayerName");
            if (playerLevel == null) playerLevel = transform.Find<TMP_Text>("PlayerInfo/PlayerLevel");
            if (playerCoins == null) playerCoins = transform.Find<TMP_Text>("PlayerInfo/PlayerCoins");
        }

        private void OnDestroy()
        {
            CancelOngoingLoad();
        }

        public void Bind(PlayerModel model)
        {
            if (model == null) return;
            if (playerName != null) playerName.text = model.DisplayName;
            if (playerLevel != null) playerLevel.text = $"Lv.{model.Level}";
            if (playerCoins != null) playerCoins.text = model.Chips.ToString();

            var portraitKey = !string.IsNullOrEmpty(model.AvatarId) ? model.AvatarId : "X1";
            LoadPortraitAsync(portraitKey);
        }

        private async void LoadPortraitAsync(string shortId)
        {
            if (playerImage == null || string.IsNullOrEmpty(shortId)) return;

            CancelOngoingLoad();
            _portraitCts = new CancellationTokenSource();
            int myToken = ++_portraitToken;
            var ct = _portraitCts.Token;

            var assets = ServiceLocator.Get<IAssetService>();
            if (assets == null) return;

            try
            {
                var sprite = await assets.LoadSpriteAsync(AssetPaths.Characters.Portrait(shortId), ct);
                if (this == null) return;
                if (myToken != _portraitToken) return;
                if (ct.IsCancellationRequested) return;
                if (sprite != null) playerImage.sprite = sprite;
            }
            catch (System.OperationCanceledException) { }
        }

        private void CancelOngoingLoad()
        {
            if (_portraitCts == null) return;
            try { _portraitCts.Cancel(); } catch { /* ignored */ }
            _portraitCts.Dispose();
            _portraitCts = null;
        }
    }
}
