using System.Collections;
using System.Collections.Generic;
using MyUnityPackage.Toolkit;
using TMPro;
using UnityEngine;

namespace MyUnityPackage.ProgressionSystem
{
    /// <summary>
    /// Queued banner announcing a quest event: quest unlocked, step completed, quest completed (with its rewards).
    /// </summary>
    public class UI_QuestNotifier : UI_Base
    {
        private readonly struct Notification
        {
            public Notification(string header, Quest quest, string description, IReadOnlyList<RewardSO> rewards, bool showView, SoundSO sound)
            {
                Sound = sound;
                ShowView = showView;
                Quest = quest;
                Header = header;
                Title = quest.title;
                Description = description;
                Rewards = rewards;
            }

            public Quest Quest { get; }
            public string Header { get; }
            public string Title { get; }
            public string Description { get; }
            public IReadOnlyList<RewardSO> Rewards { get; }
            public bool ShowView { get; }
            public SoundSO Sound { get; }
        }

        [Tooltip("The banner (child of the safe area): its height follows the rewards row.")]
        [SerializeField] private RectTransform banner;
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI descriptionText;
        [Tooltip("Optional. Banner title, changes with the event.")]
        [SerializeField] private TextMeshProUGUI headerText;

        [Tooltip("Optional. Closes the banner and opens the announced quest.")]
        [SerializeField] private UnityEngine.UI.Button viewButton;

        [Header("Events")]
        [SerializeField] private string unlockedHeader = "Nouvelle quête !";
        [Tooltip("Optional. Played when the banner announcing a new quest appears.")]
        [SerializeField] private SoundSO unlockedSound;
        [SerializeField] private bool notifyStepCompleted = true;
        [SerializeField] private string stepCompletedHeader = "Étape terminée !";
        [Tooltip("{0} = steps done, {1} = total steps.")]
        [SerializeField] private string stepCompletedFormat = "Étape {0} sur {1} accomplie";
        [SerializeField] private bool notifyQuestCompleted = true;
        [SerializeField] private string completedHeader = "Quête terminée !";

        [Header("Rewards (optional)")]
        [SerializeField] private GameObject rewardTemplate;
        [SerializeField] private Transform rewardsContainer;
        [Tooltip("Banner height without / with the rewards row.")]
        [SerializeField] private float heightWithoutRewards = 110f;
        [SerializeField] private float heightWithRewards = 150f;

        [Header("Timing")]
        [SerializeField] private float hideAfterDelay = 3f;
        [SerializeField] private float timeBetweenQueue = 0.5f;
        [Tooltip("Optional. Fade + scale of the banner when it appears and disappears.")]
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField, Min(0.01f)] private float animationDuration = 0.25f;

        [Tooltip("Sorting order of the screen once nested under @UI: it then draws and receives clicks above lower screens (above the list and the details).")]
        [SerializeField] private int sortingOrder = 7;

        private readonly Queue<Notification> _queue = new Queue<Notification>();
        private bool _isRunning;
        private bool _dismissed;
        private Quest _displayedQuest;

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
            ServiceLocator.AddService<UI_QuestNotifier>(gameObject, replaceExisting: true);
            if (viewButton != null)
                viewButton.onClick.AddListener(OnViewClicked);
        }

        private void OnEnable()
        {
            TryRun();
        }

        private void OnDisable()
        {
            // Disabling only this component does not stop the coroutine. It restarts in OnEnable (the notification on
            // screen and the queued ones are kept).
            StopAllCoroutines();
            _isRunning = false;
        }

        private void OnDestroy()
        {
            if (viewButton != null)
                viewButton.onClick.RemoveListener(OnViewClicked);
            ServiceLocator.RemoveService<UI_QuestNotifier>(this);
        }

        /// <summary>Announces that a quest was unlocked. <paramref name="showViewButton"/> false hides the "view" button.</summary>
        public void ShowQuestUnlocked(Quest quest, bool showViewButton = true)
        {
            Enqueue(unlockedHeader, quest, quest.description, null, showViewButton, unlockedSound);
        }

        /// <summary>Announces a completed step (not the last one).</summary>
        public void ShowStepCompleted(Quest quest)
        {
            if (!notifyStepCompleted)
                return;
            Enqueue(stepCompletedHeader, quest,
                ProgressionText.Format(stepCompletedFormat, quest.currentProgression, quest.maxProgression), null, true);
        }

        /// <summary>Announces a completed quest and its rewards.</summary>
        public void ShowQuestCompleted(Quest quest)
        {
            if (!notifyQuestCompleted)
                return;
            Enqueue(completedHeader, quest, quest.description, quest.rewards, true);
        }

        /// <summary>Hides the banner and drops the pending notifications.</summary>
        public override void Hide()
        {
            StopAllCoroutines();
            _queue.Clear();
            _isRunning = false;
            banner.gameObject.SetActive(false);
            base.Hide();
        }

        private void OnViewClicked()
        {
            var manager = ServiceLocator.GetService<QuestManager>();
            if (manager == null || _displayedQuest == null)
                return;
            _dismissed = true;
            manager.ShowQuest(_displayedQuest);
        }

        private void Enqueue(string header, Quest quest, string description, IReadOnlyList<RewardSO> rewards, bool showView, SoundSO sound = null)
        {
            MUPLogger.Info("UI_QuestNotifier - " + header + " " + quest.title);
            _queue.Enqueue(new Notification(header, quest, description, rewards, showView, sound));
            TryRun();
        }

        // Does nothing while already running, when the queue is empty, or when the object is disabled
        // (the queue is then served as soon as it is enabled).
        private void TryRun()
        {
            if (_isRunning || _queue.Count == 0 || !isActiveAndEnabled)
                return;

            _isRunning = true;
            StartCoroutine(Run());
        }

        private IEnumerator Run()
        {
            Show();
            while (_queue.Count > 0)
            {
                Display(_queue.Peek());
                yield return Animate(true);
                for (float t = 0f; t < hideAfterDelay && !_dismissed; t += Time.unscaledDeltaTime)
                    yield return null;
                yield return Animate(false);
                banner.gameObject.SetActive(false);
                // Only now: disabling the object stops this coroutine, and the banner must be shown again.
                _queue.Dequeue();
                yield return new WaitForSecondsRealtime(timeBetweenQueue);
            }

            _isRunning = false;
            base.Hide();
        }

        private void Display(Notification notification)
        {
            _displayedQuest = notification.Quest;
            _dismissed = false;
            if (headerText != null)
                headerText.text = ProgressionText.Localize(notification.Header);
            titleText.text = ProgressionText.Localize(notification.Title);
            if (viewButton != null)
                viewButton.gameObject.SetActive(notification.ShowView);
            descriptionText.text = ProgressionText.Localize(notification.Description);

            bool hasRewards = notification.Rewards != null && notification.Rewards.Count > 0
                && rewardTemplate != null && rewardsContainer != null;
            if (rewardsContainer != null)
                rewardsContainer.gameObject.SetActive(hasRewards);
            if (hasRewards)
                RewardItemUI.Populate(rewardTemplate, rewardsContainer, notification.Rewards);
            banner.sizeDelta = new Vector2(banner.sizeDelta.x, hasRewards ? heightWithRewards : heightWithoutRewards);

            banner.gameObject.SetActive(true);
            if (notification.Sound != null)
                notification.Sound.PlayUI();
        }

        private IEnumerator Animate(bool entering)
        {
            if (canvasGroup == null)
                yield break;

            float t = 0f;
            while (t < 1f)
            {
                t += Time.unscaledDeltaTime / animationDuration;
                float k = Mathf.Clamp01(t);
                float v = entering ? k : 1f - k;
                canvasGroup.alpha = v;
                banner.localScale = Vector3.one * Mathf.Lerp(0.9f, 1f, v);
                yield return null;
            }
        }
    }
}
