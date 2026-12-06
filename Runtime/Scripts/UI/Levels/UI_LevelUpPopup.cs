using System.Collections;
using System.Collections.Generic;
using MyUnityPackage.Toolkit;
using TMPro;
using UnityEngine;

namespace MyUnityPackage.ProgressionSystem
{
    /// <summary>
    /// Full-screen popup shown at each level up (queued when several levels are gained at once).
    /// Shows the new level and its rewards. In Claim mode a Claim button grants them.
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

        [Tooltip("Sorting order of the screen once nested under @UI: it then draws and receives clicks above lower screens (above every other screen).")]
        [SerializeField] private int sortingOrder = 10;

        private readonly Queue<int> _queue = new Queue<int>();
        private LevelManager _manager;

        /// <summary>Raised once every queued level has been shown and the popup is hidden.</summary>
        public event System.Action Closed;
        private bool _running;
        private bool _dismissed;
        private int _currentLevel;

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

            _manager.OnLevelUp += OnLevelUp;
        }

        private void OnEnable()
        {
            // Level-ups received while the object was disabled are shown now.
            if (_queue.Count > 0 && !_running)
                StartCoroutine(ProcessQueue());
        }

        private void OnDisable()
        {
            // The coroutine stops with the object: reset the state so that the next level-up can show again.
            _running = false;
        }

        private void OnDestroy()
        {
            ServiceLocator.RemoveService<UI_LevelUpPopup>(this);
            if (claimButton != null)
                claimButton.onClick.RemoveListener(OnClaimClicked);
            if (continueButton != null)
                continueButton.onClick.RemoveListener(OnContinueClicked);
            if (_manager != null)
                _manager.OnLevelUp -= OnLevelUp;
        }

        private void OnLevelUp(int level)
        {
            _queue.Enqueue(level);
            if (!_running && isActiveAndEnabled)
                StartCoroutine(ProcessQueue());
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

        private IEnumerator ProcessQueue()
        {
            _running = true;
            Show();

            while (_queue.Count > 0)
            {
                _currentLevel = _queue.Dequeue();
                _dismissed = false;
                Setup(_currentLevel);
                if (showSound != null)
                    showSound.PlayUI();

                yield return Animate(true);
                yield return WaitForDismiss();
                yield return Animate(false);
            }

            Hide();
            _running = false;
            Closed?.Invoke();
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

        private IEnumerator WaitForDismiss()
        {
            bool canAutoHide = autoHideDelay > 0f && !(claimButton != null && claimButton.gameObject.activeSelf);
            float timer = 0f;
            while (!_dismissed)
            {
                timer += Time.unscaledDeltaTime;
                if (canAutoHide && timer >= autoHideDelay)
                    break;
                yield return null;
            }
        }

        private IEnumerator Animate(bool entering)
        {
            float t = 0f;
            while (t < 1f)
            {
                t += Time.unscaledDeltaTime / animationDuration;
                float k = Mathf.Clamp01(t);
                canvasGroup.alpha = entering ? k : 1f - k;
                card.localScale = Vector3.one * (entering ? scaleCurve.Evaluate(k) : Mathf.Lerp(1f, 0.8f, k));
                yield return null;
            }

            canvasGroup.alpha = entering ? 1f : 0f;
            card.localScale = entering ? Vector3.one : Vector3.one * 0.8f;
        }
    }
}
