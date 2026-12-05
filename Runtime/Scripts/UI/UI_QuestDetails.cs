using MyUnityPackage.Toolkit;
using TMPro;
using UnityEngine;

namespace MyUnityPackage.ProgressionSystem
{
    /// <summary>
    /// Quest details screen: title, description, progression, objectives of the current step and rewards.
    /// Lets the player track the quest and close the screen. Refreshes itself while the quest progresses.
    /// </summary>
    public class UI_QuestDetails : UI_Base
    {
        [Header("Head")]
        [SerializeField] private TextMeshProUGUI titleHead;
        [SerializeField] private TextMeshProUGUI descriptionHead;
        [SerializeField] private TextMeshProUGUI stepCount;
        [Tooltip("Optional. Image (type Filled) showing the step progression.")]
        [SerializeField] private UnityEngine.UI.Image progressFill;

        [Header("Objective")]
        [SerializeField] private GameObject objectiveTemplate;
        [SerializeField] private Transform objectiveContainer;

        [Header("Steps (optional)")]
        [Tooltip("Row with a QuestStepUI. Left inactive, it is cloned for each step of the quest.")]
        [SerializeField] private GameObject stepTemplate;
        [SerializeField] private Transform stepContainer;

        [Header("Rewards")]
        [SerializeField] private Transform rewardsContainer;
        [SerializeField] private GameObject rewardTemplate;

        [Header("Buttons (optional)")]
        [Tooltip("Tracks / untracks the quest. Hidden for completed quests.")]
        [SerializeField] private UnityEngine.UI.Button trackButton;
        [SerializeField] private TextMeshProUGUI trackButtonLabel;
        [SerializeField] private string trackText = "Suivre";
        [SerializeField] private string untrackText = "Ne plus suivre";
        [SerializeField] private UnityEngine.UI.Button closeButton;

        [Tooltip("Sorting order of the screen once nested under @UI: it then draws and receives clicks above lower screens (above the quest list).")]
        [SerializeField] private int sortingOrder = 6;

        private Quest _quest;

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
            ServiceLocator.AddService<UI_QuestDetails>(gameObject, replaceExisting: true);
        }

        protected override void Start()
        {
            base.Start();
            if (trackButton != null)
                trackButton.onClick.AddListener(OnTrackClicked);
            if (closeButton != null)
                closeButton.onClick.AddListener(Hide);
        }

        private void OnDestroy()
        {
            if (trackButton != null)
                trackButton.onClick.RemoveListener(OnTrackClicked);
            if (closeButton != null)
                closeButton.onClick.RemoveListener(Hide);
            Unsubscribe();
            ServiceLocator.RemoveService<UI_QuestDetails>(this);
        }

        /// <summary>Fills the screen with a quest. Call <see cref="UI_Base.Show"/> to display it.</summary>
        public void Setup(Quest quest)
        {
            Unsubscribe();
            _quest = quest;
            _quest.OnProgressionChanged += Refresh;
            _quest.OnTrackChanged += RefreshTrackButton;
            Refresh();
        }

        /// <summary>Writes the shown quest again (language change).</summary>
        public void RefreshTexts()
        {
            if (_quest != null)
                Refresh();
        }

        private void Refresh()
        {
            titleHead.text = ProgressionText.Localize(_quest.title);
            descriptionHead.text = ProgressionText.Localize(_quest.description);
            stepCount.text = _quest.currentProgression + " / " + _quest.maxProgression;
            if (progressFill != null)
                progressFill.fillAmount = _quest.maxProgression > 0 ? (float)_quest.currentProgression / _quest.maxProgression : 0f;

            if (objectiveTemplate != null && objectiveContainer != null)
                ObjectiveUI.Populate(objectiveTemplate, objectiveContainer, _quest);
            if (stepTemplate != null && stepContainer != null)
                QuestStepUI.Populate(stepTemplate, stepContainer, _quest);

            RewardItemUI.Populate(rewardTemplate, rewardsContainer, _quest.rewards);
            RefreshTrackButton();
        }

        private void RefreshTrackButton()
        {
            if (trackButton == null)
                return;
            trackButton.gameObject.SetActive(_quest.isActive && !_quest.isCompleted);
            if (trackButtonLabel != null)
                trackButtonLabel.text = ProgressionText.Localize(_quest.isTracked ? untrackText : trackText);
        }

        private void OnTrackClicked()
        {
            var questManager = ServiceLocator.GetService<QuestManager>();
            if (questManager != null)
                questManager.TrackQuest(_quest, !_quest.isTracked);
        }

        private void Unsubscribe()
        {
            if (_quest == null)
                return;
            _quest.OnProgressionChanged -= Refresh;
            _quest.OnTrackChanged -= RefreshTrackButton;
        }
    }
}
