using System.Collections.Generic;
using System.Threading;
using MyUnityPackage.Toolkit;
using TMPro;
using UnityEngine;

namespace MyUnityPackage.ProgressionSystem
{
    /// <summary>
    /// Full-screen popup view for the levels gained: shows each new level and its rewards, one after the other.
    /// In Claim mode a Claim button grants them. <see cref="Play"/> completes once the popup is closed.
    /// <para>Driven by an <see cref="XpGainPresenter"/> (Show On Level Up off), or standalone: it then opens by itself at each level up.</para>
    /// </summary>
    public class UI_LevelUpPopup : UI_Base
    {
        [Tooltip("CanvasGroup of the screen root: its alpha is animated.")]
        [SerializeField] private CanvasGroup canvasGroup;
        [Tooltip("Animated (scale) card.")]
        [SerializeField] private RectTransform card;
        [SerializeField] private TextMeshProUGUI levelText;
        [Tooltip("Format of the level text. {0} = level.")]
        [SerializeField] private string levelFormat = "Niveau {0}";
        [Tooltip("Optional: shows the message of the level, hidden when it has none.")]
        [SerializeField] private TextMeshProUGUI messageText;
        [Tooltip("Optional: played each time a level is shown.")]
        [SerializeField] private SoundSO showSound;

        [Header("Rewards")]
        [SerializeField] private GameObject rewardTemplate;
        [SerializeField] private Transform rewardsContainer;

        [Header("Buttons")]
        [Tooltip("Shown only in Claim mode when the level has unclaimed rewards.")]
        [SerializeField] private UnityEngine.UI.Button claimButton;
        [Tooltip("Closes the popup. In Claim mode the rewards stay claimable later.")]
        [SerializeField] private UnityEngine.UI.Button continueButton;

        [Header("Animation")]
        [SerializeField, Min(0.05f)] private float animationDuration = 0.4f;
        [Tooltip("Card scale over the entrance (0 -> 1). Values above 1 give an overshoot.")]
        [SerializeField] private AnimationCurve scaleCurve = new AnimationCurve(
            new Keyframe(0f, 0f), new Keyframe(0.7f, 1.15f), new Keyframe(1f, 1f));
        [Tooltip("Seconds before closing by itself when there is nothing to claim (Auto mode, or no reward). 0 = wait for the button.")]
        [SerializeField, Min(0f)] private float autoHideDelay = 3f;

        [Header("Playback")]
        [Tooltip("On: opens by itself at each level up (standalone). Off: an XpGainPresenter calls Play() after the XP bar.")]
        [SerializeField] private bool showOnLevelUp = true;

        [Tooltip("Sorting order of the screen once nested under @UI: it then draws and receives clicks above lower screens (above every other screen).")]
        [SerializeField] private int sortingOrder = 10;

        private readonly List<int> _standaloneLevels = new List<int>();
        private LevelManager _manager;
        private bool _playing;
        private bool _dismissed;
        private bool _closeRequested;
        private int _currentLevel;

        /// <summary>Raised when the popup closes: its levels were shown, or <see cref="Hide"/> was called.</summary>
        public event System.Action Closed;

        /// <summary>True when the popup opens by itself at each level up.</summary>
        public bool ShowOnLevelUp => showOnLevelUp;

        // Applied again on every Show: Unity drops overrideSorting set while the canvas is disabled.
        private void ApplySorting()
        {
            var canvas = GetComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = sortingOrder;
        }

        public override void Show()
        {
            base.Show();
            ApplySorting();
        }

        /// <summary>Closes the popup: the levels not shown yet are dropped and <see cref="Play"/> completes.</summary>
        public override void Hide()
        {
            _closeRequested = true;
            _dismissed = true;
            _standaloneLevels.Clear();
            base.Hide();
        }

        protected override void Awake()
        {
            base.Awake();
            ApplySorting();
            ServiceLocator.AddService<UI_LevelUpPopup>(gameObject, replaceExisting: true);
        }

        protected override void Start()
        {
            base.Start();

            if (claimButton != null)
                claimButton.onClick.AddListener(OnClaimClicked);
            if (continueButton != null)
                continueButton.onClick.AddListener(OnContinueClicked);

            _manager = ServiceLocator.GetService<LevelManager>();
            if (_manager == null)
            {
                MUPLogger.Error("UI_LevelUpPopup : no LevelManager in the scene", this);
                return;
            }

            if (showOnLevelUp)
            {
                _manager.OnLevelUp += OnLevelUp;
                _manager.OnStateLoaded += OnStateLoaded;
            }
        }

        private void OnDestroy()
        {
            ServiceLocator.RemoveService<UI_LevelUpPopup>(this);
            if (claimButton != null)
                claimButton.onClick.RemoveListener(OnClaimClicked);
            if (continueButton != null)
                continueButton.onClick.RemoveListener(OnContinueClicked);
            if (_manager != null)
            {
                _manager.OnLevelUp -= OnLevelUp;
                _manager.OnStateLoaded -= OnStateLoaded;
            }
        }

        /// <summary>
        /// Shows the given levels one after the other and completes once the popup is closed. Cancelled, the popup
        /// hides at once. A call made while the popup is open waits for it to close first.
        /// </summary>
        public async Awaitable Play(IReadOnlyList<int> levels, CancellationToken cancellationToken = default)
        {
            while (_playing)
                await Awaitable.NextFrameAsync(cancellationToken);
            if (levels == null || levels.Count == 0)
                return;

            _playing = true;
            _closeRequested = false;
            Show();
            try
            {
                foreach (int level in levels)
                {
                    if (_closeRequested)
                        break;

                    _currentLevel = level;
                    _dismissed = false;
                    Setup(level);
                    if (showSound != null)
                        showSound.PlayUI();

                    await Animate(true, cancellationToken);
                    await WaitForDismiss(cancellationToken);
                    await Animate(false, cancellationToken);
                }
            }
            finally
            {
                base.Hide();
                _playing = false;
            }

            Closed?.Invoke();
        }

        // Standalone: the levels gained meanwhile are shown in the same opening.
        private void OnLevelUp(int level)
        {
            _standaloneLevels.Add(level);
            if (!_playing)
                _ = PlayStandalone();
        }

        // Another progression was loaded (other account): the levels waiting are not its own.
        private void OnStateLoaded()
        {
            if (_playing)
                Hide();
        }

        private async Awaitable PlayStandalone()
        {
            try
            {
                while (_standaloneLevels.Count > 0)
                {
                    var levels = new List<int>(_standaloneLevels);
                    _standaloneLevels.Clear();
                    await Play(levels, destroyCancellationToken);
                }
            }
            catch (System.OperationCanceledException)
            {
                // Destroyed with the scene.
            }
        }

        private void OnClaimClicked()
        {
            _manager.Claim(_currentLevel);
            _dismissed = true;
        }

        private void OnContinueClicked()
        {
            _dismissed = true;
        }

        private void Setup(int level)
        {
            levelText.text = ProgressionText.Format(levelFormat, level);
            if (messageText != null)
            {
                string message = _manager.GetMessage(level);
                messageText.gameObject.SetActive(!string.IsNullOrEmpty(message));
                messageText.text = ProgressionText.Localize(message);
            }
            RewardItemUI.Populate(rewardTemplate, rewardsContainer, _manager.GetRewards(level));

            bool needClaim = _manager.ClaimMode == RewardClaimMode.Claim && _manager.IsClaimable(level);
            if (claimButton != null)
                claimButton.gameObject.SetActive(needClaim);
        }

        private async Awaitable WaitForDismiss(CancellationToken token)
        {
            bool canAutoHide = autoHideDelay > 0f && !(claimButton != null && claimButton.gameObject.activeSelf);
            for (float timer = 0f; !_dismissed; timer += Time.unscaledDeltaTime)
            {
                if (canAutoHide && timer >= autoHideDelay)
                    return;
                await Awaitable.NextFrameAsync(token);
            }
        }

        private async Awaitable Animate(bool entering, CancellationToken token)
        {
            for (float t = 0f; t < 1f && !_closeRequested; )
            {
                t += Time.unscaledDeltaTime / animationDuration;
                float k = Mathf.Clamp01(t);
                canvasGroup.alpha = entering ? k : 1f - k;
                card.localScale = Vector3.one * (entering ? scaleCurve.Evaluate(k) : Mathf.Lerp(1f, 0.8f, k));
                await Awaitable.NextFrameAsync(token);
            }

            canvasGroup.alpha = entering ? 1f : 0f;
            card.localScale = entering ? Vector3.one : Vector3.one * 0.8f;
        }
    }
}
