using System.Collections.Generic;
using MyUnityPackage.Toolkit;
using UnityEngine;

namespace MyUnityPackage.ProgressionSystem
{
    /// <summary>
    /// Loads the quests, creates their cards, activates them, grants their rewards and drives the quest screens
    /// (<see cref="UI_QuestPanel"/>, <see cref="UI_QuestNotifier"/>,
    /// <see cref="UI_QuestTracker"/>, <see cref="UI_QuestCompletedPopup"/>, all optional). It persists nothing: use <see cref="GetState"/> / <see cref="LoadState"/>.
    /// </summary>
    public class QuestManager : MonoBehaviour
    {
        private const string ResourcesFolder = "Quest/QuestSO";

        [Tooltip("Quests to load. Empty: every QuestDataSO of Resources/" + ResourcesFolder + " is loaded.")]
        [SerializeField] private QuestDataSO[] quests;
        [Tooltip("Optional. Container of the quest cards (first child = card template). Default: the one of UI_QuestPanel.")]
        [SerializeField] private Transform questsContainer;

        private readonly Dictionary<string, Quest> _questDataDict = new Dictionary<string, Quest>();
        private Transform _questTemplate;

        private UI_QuestNotifier _notifierQuestUI;
        private UI_QuestTracker _trackerUI;
        private UI_QuestCompletedPopup _completedPopup;
        private Quest _trackedQuest;
        private bool _loading;

        /// <summary>Raised when a quest is started, completed, tracked or untracked, or when the quests were just loaded.</summary>
        public event System.Action OnQuestStateChanged;

        private void Awake()
        {
            // The next scene may be loaded before the previous one, and its manager, are unloaded.
            ServiceLocator.AddService<QuestManager>(gameObject, replaceExisting: true);
        }

        private void OnDestroy()
        {
            ServiceLocator.RemoveService<QuestManager>(this);
            // The objectives listen to game events that may outlive the scene: they would go on and grant the rewards again.
            foreach (var quest in _questDataDict.Values)
                quest.StopObjectives();
        }

        // Raised once at the end of a load or a reset, not for each quest.
        private void RaiseStateChanged()
        {
            if (!_loading)
                OnQuestStateChanged?.Invoke();
        }

        /// <summary>Loads the quests and creates their cards. Call it once, when the scene is ready.</summary>
        public void Init()
        {
            _notifierQuestUI = ServiceLocator.GetService<UI_QuestNotifier>();
            _trackerUI = ServiceLocator.GetService<UI_QuestTracker>();
            _completedPopup = ServiceLocator.GetService<UI_QuestCompletedPopup>();

            var panel = ServiceLocator.GetService<UI_QuestPanel>();
            Transform container = questsContainer != null ? questsContainer : (panel != null ? panel.CardsContainer : null);
            _questTemplate = container != null && container.childCount > 0 ? container.GetChild(0) : null;
            if (container == null)
                MUPLogger.Info("QuestManager : no UI_QuestPanel nor questsContainer, the quests run without cards", this);
            else if (_questTemplate == null)
                MUPLogger.Error("QuestManager : the quest container has no card template (first child), the quests run without cards", this);

            // Fill the dictionary
            foreach (var data in GetQuestAssets())
            {
                if (data == null)
                {
                    MUPLogger.Warning("QuestManager : an empty slot of the quests list was ignored", this);
                    continue;
                }

                if (!data.IsValid(out string error))
                {
                    MUPLogger.Error("QuestManager : '" + data.name + "' ignored, " + error, data);
                    continue;
                }

                Quest quest = data.CreateRuntimeQuest();
                if (_questDataDict.ContainsKey(quest.id))
                {
                    MUPLogger.Warning("QuestManager : duplicate quest id '" + quest.id + "' in '" + data.name + "', ignored", data);
                    continue;
                }

                _questDataDict.Add(quest.id, quest);
                quest.OnStarted += RaiseStateChanged;
                quest.OnProgressionChanged += () => NotifyStepCompleted(quest);
                quest.OnCompleted += () => OnQuestCompleted(quest);
                MUPLogger.Info(quest.id + " loaded");

                if (_questTemplate == null)
                    continue;

                // Instantiate the quest card
                Transform card = Instantiate(_questTemplate, container);
                card.gameObject.SetActive(true);
                card.GetComponent<QuestUI>().Setup(quest);
            }

            OnQuestStateChanged?.Invoke();
        }

        private IEnumerable<QuestDataSO> GetQuestAssets()
        {
            if (quests != null && quests.Length > 0)
                return quests;

            var fromResources = Resources.LoadAll<QuestDataSO>(ResourcesFolder);
            MUPLogger.Info(fromResources.Length + " QuestDataSO loaded from Resources/" + ResourcesFolder);
            return fromResources;
        }

        private void OnQuestCompleted(Quest quest)
        {
            GrantRewards(quest);
            // A quest completed while a save is restored (objectives counting facts already owned) is not announced.
            if (!_loading)
            {
                if (_notifierQuestUI != null)
                    _notifierQuestUI.ShowQuestCompleted(quest);
                if (_completedPopup != null)
                    _completedPopup.ShowQuestCompleted(quest);
            }
            TrackQuest(quest, false);
            RaiseStateChanged();
        }

        private void NotifyStepCompleted(Quest quest)
        {
            // The last step is announced as a completed quest instead; a loaded save announces nothing.
            if (!_loading && !quest.isCompleted && _notifierQuestUI != null)
                _notifierQuestUI.ShowStepCompleted(quest);
        }

        private void GrantRewards(Quest quest)
        {
            MUPLogger.Info("Quest " + quest.id + " rewards : " + quest.rewards.Count);
            foreach (var reward in quest.rewards)
            {
                if (reward != null)
                    reward.Grant();
            }
        }

        public Quest GetQuestDataByID(string questID)
        {
            if (!_questDataDict.TryGetValue(questID, out var quest))
            {
                MUPLogger.Error("quest : " + questID + " not found");
                return null;
            }
            return quest;
        }

        /// <summary>Starts a quest and announces it. Does nothing if it is already active or completed.</summary>
        /// <param name="questID">Id of the quest data.</param>
        /// <param name="showViewButton">False hides the notifier's "view" button for this announcement,
        /// e.g. when the quest journal is not reachable yet.</param>
        public void ActivateQuest(string questID, bool showViewButton = true)
        {
            var quest = GetQuestDataByID(questID);
            if (quest == null)
                return;

            if (quest.isCompleted || quest.isActive)
            {
                MUPLogger.Info("QuestManager : '" + questID + "' is already " + (quest.isCompleted ? "completed" : "active"));
                return;
            }

            // Announced first: a quest whose objectives are already done completes as soon as it is activated.
            if (_notifierQuestUI != null)
                _notifierQuestUI.ShowQuestUnlocked(quest, showViewButton);
            quest.Active(true);
        }

        /// <summary>Tracks a quest in the tracker screen (only one tracked quest at a time) or stops tracking it.</summary>
        public void TrackQuest(Quest quest, bool track = true)
        {
            if (quest == null) return;

            if (!track)
            {
                quest.Track(false);
                if (_trackedQuest == quest)
                {
                    _trackedQuest = null;
                    if (_trackerUI != null)
                        _trackerUI.Hide();
                    RaiseStateChanged();
                }
                return;
            }

            if (_trackedQuest != null && _trackedQuest != quest)
                _trackedQuest.Track(false);

            _trackedQuest = quest;
            quest.Track(true);
            MUPLogger.Info("Tracking quest: " + quest.id);

            if (_trackerUI != null)
            {
                _trackerUI.Setup(quest);
                _trackerUI.Show();
            }
            RaiseStateChanged();
        }

        /// <summary>Fills the cards and the quest screens again, after the game language changed.</summary>
        public void RefreshTexts()
        {
            var panel = ServiceLocator.GetService<UI_QuestPanel>();
            Transform container = questsContainer != null ? questsContainer : (panel != null ? panel.CardsContainer : null);
            if (container != null)
            {
                foreach (var card in container.GetComponentsInChildren<QuestUI>(true))
                    card.RefreshTexts();
            }

            if (_trackedQuest != null && _trackerUI != null)
                _trackerUI.Setup(_trackedQuest);
            if (panel != null)
                panel.RefreshTexts();
            OnQuestStateChanged?.Invoke();
        }

        [System.Obsolete("The details are part of UI_QuestPanel: use ShowQuest, or UI_QuestPanel.Select.")]
        public void ShowQuestDetails(Quest quest) => ServiceLocator.GetService<UI_QuestPanel>()?.Select(quest);

        [System.Obsolete("The details are part of UI_QuestPanel: use UI_QuestPanel.ClearSelection.")]
        public void HideQuestDetails() => ServiceLocator.GetService<UI_QuestPanel>()?.ClearSelection();

        [System.Obsolete("Use ShowQuest.")]
        public void ShowExtendedQuestUI(Quest quest) => ShowQuest(quest);

        [System.Obsolete("Use UI_QuestPanel.ClearSelection.")]
        public void HideExtendedQuestUI() => ServiceLocator.GetService<UI_QuestPanel>()?.ClearSelection();

        /// <summary>
        /// Puts every quest back to never started and clears the tracked quest and the quest screens. Call it when
        /// the player changes (sign out, account switch) and before <see cref="LoadState"/>, which leaves the quests
        /// missing from its snapshot untouched.
        /// </summary>
        public void ResetProgress()
        {
            _loading = true;
            try
            {
                if (_trackedQuest != null)
                    TrackQuest(_trackedQuest, false);
                foreach (var quest in _questDataDict.Values)
                    quest.Reset();
            }
            finally
            {
                _loading = false;
            }

            if (_notifierQuestUI != null)
                _notifierQuestUI.Hide();
            if (_completedPopup != null)
                _completedPopup.Hide();
            ServiceLocator.GetService<UI_QuestPanel>()?.ClearSelection();
            MUPLogger.Info("QuestManager : progression reset");
            OnQuestStateChanged?.Invoke();
        }

        /// <summary>Opens the quest journal on this quest.</summary>
        public void ShowQuest(Quest quest)
        {
            var panel = ServiceLocator.GetService<UI_QuestPanel>();
            if (panel == null)
                return;
            panel.Show();
            panel.Select(quest);
        }

        /// <summary>Snapshot of every quest and of the tracked quest, to save with your own backend.</summary>
        public QuestsState GetState()
        {
            var state = new QuestsState { quests = new QuestState[_questDataDict.Count] };
            int i = 0;
            foreach (var quest in _questDataDict.Values)
                state.quests[i++] = quest.GetState();
            state.trackedQuestId = _trackedQuest != null ? _trackedQuest.id : null;
            return state;
        }

        /// <summary>
        /// Restores a snapshot taken by <see cref="GetState"/>, after <see cref="Init"/>. Nothing is announced, and what
        /// was already completed grants nothing. A quest whose objectives turn out to be done once restored completes
        /// and grants its rewards: load the levels and the wallet first. Quests missing from the snapshot stay as they are.
        /// </summary>
        public void LoadState(QuestsState state)
        {
            if (state == null || state.quests == null)
                return;

            var restored = new List<Quest>();
            _loading = true;
            try
            {
                foreach (var questState in state.quests)
                {
                    if (questState == null)
                        continue;
                    if (_questDataDict.TryGetValue(questState.id, out var quest))
                    {
                        quest.Restore(questState);
                        restored.Add(quest);
                    }
                    else
                        MUPLogger.Warning("QuestManager : saved quest '" + questState.id + "' no longer exists, ignored", this);
                }

                if (!string.IsNullOrEmpty(state.trackedQuestId) && _questDataDict.TryGetValue(state.trackedQuestId, out var tracked) && !tracked.isCompleted)
                    TrackQuest(tracked, true);
                else if (_trackedQuest != null)
                    TrackQuest(_trackedQuest, false);

                // Once every quest is restored: one completing as it resumes may make the game activate or track another one.
                foreach (var quest in restored)
                    quest.Resume();
            }
            finally
            {
                _loading = false;
            }

            OnQuestStateChanged?.Invoke();
        }
    }
}
