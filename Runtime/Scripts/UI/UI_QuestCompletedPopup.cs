using System.Collections;
using System.Collections.Generic;
using MyUnityPackage.Toolkit;
using TMPro;
using UnityEngine;

namespace MyUnityPackage.ProgressionSystem
{
    /// <summary>
    /// Full-screen popup shown by <see cref="QuestManager"/> when a quest is completed during play (never while a save
    /// is loaded). Shows the quest title, its <see cref="Quest.completionMessage"/> and its rewards; several completions
    /// are queued. Optional: without it in the scene, only the notifier banner announces the completion.
    /// </summary>
    public class UI_QuestCompletedPopup : UI_Base
    {
        [Tooltip("CanvasGroup of the screen root: its alpha is animated.")]
        [SerializeField] private CanvasGroup canvasGroup;
        [Tooltip("Animated (scale) card.")]
        [SerializeField] private RectTransform card;
        [Tooltip("Optional: popup header, e.g. \"Quest completed!\" (text or localization term).")]
        [SerializeField] private TextMeshProUGUI headerText;
        [Tooltip("Header text, or a localization term.")]
        [SerializeField] private string header = "Quête terminée !";
        [Tooltip("Shows the quest title.")]
        [SerializeField] private TextMeshProUGUI titleText;
        [Tooltip("Optional: shows the completion message of the quest, hidden when the quest has none.")]
        [SerializeField] private TextMeshProUGUI messageText;
        [Tooltip("Optional: played each time a quest is shown.")]
        [SerializeField] private SoundSO showSound;

        [Header("Rewards (optional)")]
        [Tooltip("Template of a reward item (RewardItemUI), hidden child of the container.")]
        [SerializeField] private GameObject rewardTemplate;
        [Tooltip("Parent of the reward items, hidden when the quest has no reward.")]
        [SerializeField] private Transform rewardsContainer;

        [Header("Buttons")]
        [Tooltip("Closes the popup (or shows the next completed quest).")]
        [SerializeField] private UnityEngine.UI.Button continueButton;

        [Header("Animation")]
        [Tooltip("Duration of the entrance and of the exit, in seconds.")]
        [SerializeField, Min(0.05f)] private float animationDuration = 0.4f;
        [Tooltip("Card scale over the entrance (0 -> 1). Values above 1 give an overshoot.")]
        [SerializeField] private AnimationCurve scaleCurve = new AnimationCurve(
            new Keyframe(0f, 0f), new Keyframe(0.7f, 1.15f), new Keyframe(1f, 1f));
        [Tooltip("Seconds before closing by itself. 0 = wait for the Continue button.")]
        [SerializeField, Min(0f)] private float autoHideDelay;

        [Tooltip("Sorting order of the screen once nested under @UI: it then draws and receives clicks above lower screens.")]
        [SerializeField] private int sortingOrder = 60;

        private readonly Queue<Quest> _queue = new Queue<Quest>();
        private bool _running;
        private bool _dismissed;

        /// <summary>Raised when the popup closes: every queued quest was shown, or <see cref="Hide"/> was called.</summary>
        public event System.Action Closed;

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

        /// <summary>Closes the popup and drops the queued quests.</summary>
        public override void Hide()
        {
            bool wasOpen = IsVisible;
            StopAllCoroutines();
            _queue.Clear();
            _running = false;
            base.Hide();
            if (wasOpen)
                Closed?.Invoke();
        }

        protected override void Awake()
        {
            base.Awake();
            ApplySorting();
            ServiceLocator.AddService<UI_QuestCompletedPopup>(gameObject, replaceExisting: true);
            if (continueButton != null)
                continueButton.onClick.AddListener(OnContinueClicked);
        }

        private void OnEnable()
        {
            // Shown now: the completions received while the object was disabled, and the one it interrupted.
            TryRun();
        }

        private void OnDisable()
        {
            // Disabling only this component does not stop the coroutine. It restarts in OnEnable (queued quests are kept).
            StopAllCoroutines();
            _running = false;
        }

        private void OnDestroy()
        {
            ServiceLocator.RemoveService<UI_QuestCompletedPopup>(this);
            if (continueButton != null)
                continueButton.onClick.RemoveListener(OnContinueClicked);
        }

        /// <summary>Queues a completed quest; shown after the ones already waiting.</summary>
        public void ShowQuestCompleted(Quest quest)
        {
            if (quest == null)
                return;
            MUPLogger.Info("UI_QuestCompletedPopup - " + quest.id);
            _queue.Enqueue(quest);
            TryRun();
        }

        private void OnContinueClicked()
        {
            _dismissed = true;
        }

        private void TryRun()
        {
            if (_running || _queue.Count == 0 || !isActiveAndEnabled)
                return;
            StartCoroutine(ProcessQueue());
        }

        private IEnumerator ProcessQueue()
        {
            _running = true;
            Show();

            while (_queue.Count > 0)
            {
                _dismissed = false;
                Setup(_queue.Peek());
                if (showSound != null)
                    showSound.PlayUI();

                yield return Animate(true);
                for (float t = 0f; !_dismissed && (autoHideDelay <= 0f || t < autoHideDelay); t += Time.unscaledDeltaTime)
                    yield return null;
                yield return Animate(false);
                // Only now: disabling the object stops this coroutine, and the quest must be shown again.
                _queue.Dequeue();
            }

            Hide();
        }

        private void Setup(Quest quest)
        {
            if (headerText != null)
                headerText.text = ProgressionText.Localize(header);
            titleText.text = ProgressionText.Localize(quest.title);
            if (messageText != null)
            {
                bool hasMessage = !string.IsNullOrEmpty(quest.completionMessage);
                messageText.gameObject.SetActive(hasMessage);
                messageText.text = hasMessage ? ProgressionText.Localize(quest.completionMessage) : string.Empty;
            }

            bool hasRewards = quest.rewards.Count > 0 && rewardTemplate != null && rewardsContainer != null;
            if (rewardsContainer != null)
                rewardsContainer.gameObject.SetActive(hasRewards);
            if (hasRewards)
                RewardItemUI.Populate(rewardTemplate, rewardsContainer, quest.rewards);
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
