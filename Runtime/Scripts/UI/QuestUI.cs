using UnityEngine;
using TMPro;
using UnityEngine.EventSystems;
using MyUnityPackage.Toolkit;

namespace MyUnityPackage.ProgressionSystem
{
    /// <summary>
    /// QuestUI is a UI component that displays a quest in the list of quests (title, description, progression,
    /// rewards) with three states: locked, in progress and completed.
    /// A tap selects the quest in the journal (<see cref="UI_QuestPanel"/>), whose details area shows it and lets the
    /// player track it.
    /// </summary>
    public class QuestUI : MonoBehaviour, IPointerClickHandler
    {
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI descriptionText;
        [SerializeField] private TextMeshProUGUI progressionText;
        [Tooltip("Shown while the quest is locked (not started).")]
        [SerializeField] private GameObject lockImage;
        [Tooltip("Shown while the quest is tracked.")]
        [SerializeField] private GameObject trackImage;
        [Tooltip("Optional. Shown once the quest is completed.")]
        [SerializeField] private GameObject completedImage;
        [Tooltip("Optional. Image (type Filled) showing the step progression.")]
        [SerializeField] private UnityEngine.UI.Image progressFill;

        [Header("Rewards (optional)")]
        [SerializeField] private GameObject rewardTemplate;
        [SerializeField] private Transform rewardsContainer;

        [Tooltip("Optional. Shown while this card is the quest selected in the journal.")]
        [SerializeField] private GameObject selectedImage;

        private Quest quest;
        private QuestManager questManager;

        /// <summary>The quest displayed by this card (null on the template).</summary>
        public Quest Quest => quest;

        private bool IsLocked => !quest.isActive;

        public void Setup(Quest _quest)
        {
            questManager = ServiceLocator.GetService<QuestManager>();
            quest = _quest;
            MUPLogger.Info("Setup QuestUI - " + " id : " + quest.id + " title : " + quest.title);
            RefreshTexts();

            quest.OnStarted += RefreshState;
            quest.OnProgressionChanged += UpdateQuestUI;
            quest.OnCompleted += OnQuestCompleted;
            quest.OnTrackChanged += RefreshState;
            UpdateQuestUI();
            RefreshState();
        }

        /// <summary>Writes the quest texts and rewards again (language change). Does nothing on the template.</summary>
        public void RefreshTexts()
        {
            if (quest == null)
                return;
            titleText.text = ProgressionText.Localize(quest.title);
            descriptionText.text = ProgressionText.Localize(quest.description);
            if (rewardTemplate != null && rewardsContainer != null)
                RewardItemUI.Populate(rewardTemplate, rewardsContainer, quest.rewards);
        }

        private void OnDestroy()
        {
            if (quest == null)
                return;
            quest.OnStarted -= RefreshState;
            quest.OnProgressionChanged -= UpdateQuestUI;
            quest.OnCompleted -= OnQuestCompleted;
            quest.OnTrackChanged -= RefreshState;
        }

        public void UpdateQuestUI()
        {
            progressionText.text = quest.currentProgression + " / " + quest.maxProgression;
            if (progressFill != null)
                progressFill.fillAmount = quest.maxProgression > 0 ? (float)quest.currentProgression / quest.maxProgression : 0f;
        }

        /// <summary>Marks this card as the quest shown in the journal's details area.</summary>
        public void SetSelected(bool selected)
        {
            if (selectedImage != null)
                selectedImage.SetActive(selected);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (IsLocked) return;
            ServiceLocator.GetService<UI_QuestPanel>()?.Select(quest);
        }

        private void OnQuestCompleted()
        {
            questManager.TrackQuest(quest, false);
            RefreshState();
        }

        private void RefreshState()
        {
            lockImage.SetActive(IsLocked);
            if (completedImage != null)
                completedImage.SetActive(quest.isCompleted);
            trackImage.SetActive(quest.isTracked && !quest.isCompleted);
        }
    }
}
