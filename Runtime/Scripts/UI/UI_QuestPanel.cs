using MyUnityPackage.Toolkit;
using TMPro;
using UnityEngine;

namespace MyUnityPackage.ProgressionSystem
{
    /// <summary>
    /// Quest journal, one screen: the list of quests (one card each, tabs "in progress" / "completed") and the
    /// details of the selected quest (title, description, progression, objectives, steps, rewards, track button).
    /// The details area is filled with the quest picked in the list and refreshes while the quest progresses.
    /// Open it with <see cref="UI_Base.Show"/>, or on a given quest with <see cref="QuestManager.ShowQuest"/>.
    /// </summary>
    public class UI_QuestPanel : UI_Base
    {
        [Header("List")]
        [Tooltip("Content of the scroll view. Its first child is the card template (prefab QuestUITemplate, inactive).")]
        [SerializeField] private Transform cardsContainer;
        [SerializeField] private UnityEngine.UI.Button closeButton;

        [Header("Tabs")]
        [Tooltip("The selected tab is the non-interactable button: set its Disabled color as the selected look.")]
        [SerializeField] private UnityEngine.UI.Button inProgressButton;
        [SerializeField] private UnityEngine.UI.Button completedButton;
        [Tooltip("Optional labels. {0} = number of quests in the tab.")]
        [SerializeField] private TextMeshProUGUI inProgressLabel;
        [SerializeField] private TextMeshProUGUI completedLabel;
        [SerializeField] private string inProgressFormat = "En cours ({0})";
        [SerializeField] private string completedFormat = "Terminées ({0})";

        [Header("Details")]
        [Tooltip("Optional. Parent of the whole details area: hidden while no quest is selected.")]
        [SerializeField] private GameObject detailsRoot;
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

        [Header("Track button (optional)")]
        [Tooltip("Tracks / untracks the selected quest. Hidden for completed quests.")]
        [SerializeField] private UnityEngine.UI.Button trackButton;
        [SerializeField] private TextMeshProUGUI trackButtonLabel;
        [SerializeField] private string trackText = "Suivre";
        [SerializeField] private string untrackText = "Ne plus suivre";
        [Tooltip("Off: the button only tracks, it is hidden on the tracked quest (the tracking moves by tracking another one).")]
        [SerializeField] private bool allowUntrack = true;

        [Tooltip("Sorting order of the screen once nested under @UI: it then draws and receives clicks above lower screens (HUD < journal < notifier < popup).")]
        [SerializeField] private int sortingOrder = 5;

        private QuestManager _manager;
        private bool _showCompleted;
        private Quest _selected;

        /// <summary>Container of the quest cards, used by <see cref="QuestManager"/> to create them.</summary>
        public Transform CardsContainer => cardsContainer;

        /// <summary>The quest shown in the details area, or null.</summary>
        public Quest SelectedQuest => _selected;

        protected override void Awake()
        {
            base.Awake();
            ApplySorting();
            ServiceLocator.AddService<UI_QuestPanel>(gameObject, replaceExisting: true);
        }

        protected override void Start()
        {
            base.Start();
            closeButton.onClick.AddListener(Hide);
            inProgressButton.onClick.AddListener(ShowInProgress);
            completedButton.onClick.AddListener(ShowCompleted);
            if (trackButton != null)
                trackButton.onClick.AddListener(OnTrackClicked);

            _manager = ServiceLocator.GetService<QuestManager>();
            if (_manager != null)
                _manager.OnQuestStateChanged += Refresh;
            Refresh();
        }

        private void OnDestroy()
        {
            if (closeButton != null)
                closeButton.onClick.RemoveListener(Hide);
            if (inProgressButton != null)
                inProgressButton.onClick.RemoveListener(ShowInProgress);
            if (completedButton != null)
                completedButton.onClick.RemoveListener(ShowCompleted);
            if (trackButton != null)
                trackButton.onClick.RemoveListener(OnTrackClicked);
            if (_manager != null)
                _manager.OnQuestStateChanged -= Refresh;
            Unsubscribe();
            ServiceLocator.RemoveService<UI_QuestPanel>(this);
        }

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
            Refresh();
        }

        /// <summary>Shows a quest in the details area, on the tab that holds it.</summary>
        public void Select(Quest quest)
        {
            if (quest == null)
            {
                ClearSelection();
                return;
            }

            Unsubscribe();
            _selected = quest;
            _selected.OnProgressionChanged += RefreshDetails;
            _selected.OnTrackChanged += RefreshTrackButton;
            _showCompleted = quest.isCompleted;
            Refresh();
        }

        /// <summary>Empties the details area (no quest selected).</summary>
        public void ClearSelection()
        {
            Unsubscribe();
            _selected = null;
            if (inProgressButton != null)
                Refresh();
        }

        /// <summary>Writes the shown quest again (language change).</summary>
        public void RefreshTexts()
        {
            if (_selected != null)
                RefreshDetails();
        }

        private void ShowInProgress() => SelectTab(false);
        private void ShowCompleted() => SelectTab(true);

        private void SelectTab(bool completed)
        {
            _showCompleted = completed;
            Refresh();
        }

        private void Refresh()
        {
            int inProgress = 0;
            int completed = 0;
            QuestUI firstOpen = null;
            QuestUI tracked = null;
            QuestUI selectedCard = null;
            foreach (Transform child in cardsContainer)
            {
                var card = child.GetComponent<QuestUI>();
                if (card == null || card.Quest == null)
                    continue; // template

                bool isCompleted = card.Quest.isCompleted;
                if (isCompleted) completed++; else inProgress++;
                bool inTab = isCompleted == _showCompleted;
                child.gameObject.SetActive(inTab);
                if (!inTab)
                    continue;

                if (card.Quest == _selected) selectedCard = card;
                if (!card.Quest.isActive)
                    continue;

                if (firstOpen == null) firstOpen = card;
                if (tracked == null && card.Quest.isTracked) tracked = card;
            }

            if (inProgressButton == null)
                return; // not started yet

            inProgressButton.interactable = _showCompleted;
            completedButton.interactable = !_showCompleted;
            if (inProgressLabel != null)
                inProgressLabel.text = ProgressionText.Format(inProgressFormat, inProgress);
            if (completedLabel != null)
                completedLabel.text = ProgressionText.Format(completedFormat, completed);

            // A quest that left the tab (tab change, completion) is replaced by the tracked one, else the first open one.
            if (selectedCard == null)
            {
                var fallback = tracked != null ? tracked : firstOpen;
                Unsubscribe();
                _selected = fallback != null ? fallback.Quest : null;
                if (_selected != null)
                {
                    _selected.OnProgressionChanged += RefreshDetails;
                    _selected.OnTrackChanged += RefreshTrackButton;
                }
            }

            foreach (Transform child in cardsContainer)
            {
                var card = child.GetComponent<QuestUI>();
                if (card != null && card.Quest != null)
                    card.SetSelected(card.Quest == _selected);
            }

            if (detailsRoot != null)
                detailsRoot.SetActive(_selected != null);
            if (_selected != null)
                RefreshDetails();
        }

        private void RefreshDetails()
        {
            if (_selected == null)
                return;

            titleHead.text = ProgressionText.Localize(_selected.title);
            descriptionHead.text = ProgressionText.Localize(_selected.description);
            stepCount.text = _selected.currentProgression + " / " + _selected.maxProgression;
            if (progressFill != null)
                progressFill.fillAmount = _selected.maxProgression > 0 ? (float)_selected.currentProgression / _selected.maxProgression : 0f;

            if (objectiveTemplate != null && objectiveContainer != null)
                ObjectiveUI.Populate(objectiveTemplate, objectiveContainer, _selected);
            if (stepTemplate != null && stepContainer != null)
                QuestStepUI.Populate(stepTemplate, stepContainer, _selected);

            RewardItemUI.Populate(rewardTemplate, rewardsContainer, _selected.rewards);
            RefreshTrackButton();
        }

        private void RefreshTrackButton()
        {
            if (trackButton == null || _selected == null)
                return;
            trackButton.gameObject.SetActive(_selected.isActive && !_selected.isCompleted && (allowUntrack || !_selected.isTracked));
            if (trackButtonLabel != null)
                trackButtonLabel.text = ProgressionText.Localize(_selected.isTracked ? untrackText : trackText);
        }

        private void OnTrackClicked()
        {
            if (_selected != null && _manager != null)
                _manager.TrackQuest(_selected, !_selected.isTracked);
        }

        private void Unsubscribe()
        {
            if (_selected == null)
                return;
            _selected.OnProgressionChanged -= RefreshDetails;
            _selected.OnTrackChanged -= RefreshTrackButton;
        }
    }
}
