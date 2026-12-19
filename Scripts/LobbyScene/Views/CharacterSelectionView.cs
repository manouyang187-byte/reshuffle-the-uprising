using System.Threading;
using PokerKing.Core;
using PokerKing.Models;
using PokerKing.Services.Assets;
using PokerKing.Services.Localization;
using PokerKing.UI;
using TMPro;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

namespace PokerKing.LobbyScene.Views
{
    /// <summary>
    /// Two selection columns with independent navigation for X and R.
    /// Scene path Canvas/C_Choice_Panel.
    ///
    /// Resource lifetime
    ///   Pair locale subscriptions in OnEnable and OnDisable.
    ///   Keep separate cancellation sources for each faction and cancel both on destruction.
    ///   Discard obsolete requests and check the view before applying a sprite.
    /// </summary>
    public class CharacterSelectionView : PanelBase
    {
        [Header("X side")]
        [SerializeField] private Image xPortrait;
        [SerializeField] private TMP_Text xName;
        [SerializeField] private TMP_Text xSkill;
        [SerializeField] private Button xLeft;
        [SerializeField] private Button xRight;

        [Header("R side")]
        [SerializeField] private Image rPortrait;
        [SerializeField] private TMP_Text rName;
        [SerializeField] private TMP_Text rSkill;
        [SerializeField] private Button rLeft;
        [SerializeField] private Button rRight;

        public event System.Action<int> OnXIndexDelta;
        public event System.Action<int> OnRIndexDelta;

        private CharacterModel _currentRegulator;
        private CharacterModel _currentLiberator;

        private CancellationTokenSource _xCts;
        private CancellationTokenSource _rCts;
        private int _xToken;
        private int _rToken;

        private void Awake()
        {
            if (xPortrait == null) xPortrait = transform.Find<Image>("X_C_Background/X_C_Image");
            if (xName == null) xName = transform.Find<TMP_Text>("X_C_Background/X_C_Info/X_NameText");
            if (xSkill == null) xSkill = transform.Find<TMP_Text>("X_C_Background/X_C_Info/X_SkillText");
            if (xLeft == null) xLeft = transform.Find<Button>("X_C_Background/X_LeftBtn");
            if (xRight == null) xRight = transform.Find<Button>("X_C_Background/X_RightBtn");

            if (rPortrait == null) rPortrait = transform.Find<Image>("R_C_Background/R_C_Image");
            if (rName == null) rName = transform.Find<TMP_Text>("R_C_Background/R_C_Info/R_NameText");
            if (rSkill == null) rSkill = transform.Find<TMP_Text>("R_C_Background/R_C_Info/R_SkillText");
            if (rLeft == null) rLeft = transform.Find<Button>("R_C_Background/R_LeftBtn");
            if (rRight == null) rRight = transform.Find<Button>("R_C_Background/R_RightBtn");

            xLeft.SafeBind(() => OnXIndexDelta?.Invoke(-1));
            xRight.SafeBind(() => OnXIndexDelta?.Invoke(+1));
            rLeft.SafeBind(() => OnRIndexDelta?.Invoke(-1));
            rRight.SafeBind(() => OnRIndexDelta?.Invoke(+1));
        }

        private void OnEnable()
        {
            LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
        }

        private void OnDisable()
        {
            LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
        }

        private void OnDestroy()
        {
            CancelLoad(ref _xCts);
            CancelLoad(ref _rCts);
            OnXIndexDelta = null;
            OnRIndexDelta = null;
        }

        public void DisplayRegulator(CharacterModel model)
        {
            _currentRegulator = model;
            ApplyTexts(model, xName, xSkill);
            CancelLoad(ref _xCts);
            _xCts = new CancellationTokenSource();
            int myToken = ++_xToken;
            ApplyPortraitAsync(model, xPortrait, _xCts.Token, myToken, isX: true);
        }

        public void DisplayLiberator(CharacterModel model)
        {
            _currentLiberator = model;
            ApplyTexts(model, rName, rSkill);
            CancelLoad(ref _rCts);
            _rCts = new CancellationTokenSource();
            int myToken = ++_rToken;
            ApplyPortraitAsync(model, rPortrait, _rCts.Token, myToken, isX: false);
        }

        // Internal helpers

        private void OnLocaleChanged(UnityEngine.Localization.Locale _)
        {
            if (_currentRegulator != null) ApplyTexts(_currentRegulator, xName, xSkill);
            if (_currentLiberator != null) ApplyTexts(_currentLiberator, rName, rSkill);
        }

        private static void ApplyTexts(CharacterModel model, TMP_Text nameText, TMP_Text skillText)
        {
            if (model == null) return;
            var loc = ServiceLocator.Get<ILocalizationService>();
            if (loc == null) return;

            if (nameText != null)
            {
                nameText.text = loc.Get(LocalizationKeys.Tables.Char, LocalizationKeys.Characters.Name(model.Id));
            }
            if (skillText != null)
            {
                var skillName = loc.Get(LocalizationKeys.Tables.Char, LocalizationKeys.Characters.Skill(model.Id));
                var skillIntro = loc.Get(LocalizationKeys.Tables.Char, LocalizationKeys.Characters.SkillIntro(model.Id));
                skillText.text = $"{skillName}\n{skillIntro}";
            }
        }

        private async void ApplyPortraitAsync(CharacterModel model, Image target,
            CancellationToken ct, int myToken, bool isX)
        {
            if (model == null || target == null) return;
            var assets = ServiceLocator.Get<IAssetService>();
            if (assets == null) return;

            try
            {
                var sprite = await assets.LoadSpriteAsync(AssetPaths.Characters.Portrait(model.ShortId), ct);
                if (this == null) return;
                if (ct.IsCancellationRequested) return;
                // Check the current token for this faction in case the selection changed.
                int latest = isX ? _xToken : _rToken;
                if (myToken != latest) return;
                if (sprite != null) target.sprite = sprite;
            }
            catch (System.OperationCanceledException) { }
        }

        private static void CancelLoad(ref CancellationTokenSource cts)
        {
            if (cts == null) return;
            try { cts.Cancel(); } catch { /* ignored */ }
            cts.Dispose();
            cts = null;
        }
    }
}
