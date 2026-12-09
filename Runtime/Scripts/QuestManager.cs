using System.Collections.Generic;
using MyUnityPackage.Toolkit;
using UnityEngine;

namespace MyUnityPackage.ProgressionSystem
{
    /// <summary>
    /// Loads the quests, creates their cards, activates them, grants their rewards and drives the quest screens
    /// (<see cref="UI_QuestList"/>, <see cref="UI_QuestDetails"/>, <see cref="UI_QuestNotifier"/>,
    /// <see cref="UI_QuestTracker"/>, <see cref="UI_QuestCompletedPopup"/>, all optional). It persists nothing: use <see cref="GetState"/> / <see cref="LoadState"/>.
    /// </summary>
    public class QuestManager : MonoBehaviour
    {
        private const string ResourcesFolder = "Quest/QuestSO";

        [Tooltip("Quests to load. Empty: every QuestDataSO of Resources/" + ResourcesFolder + " is loaded.")]
        [SerializeField] private QuestDataSO[] quests;
        [Tooltip("Optional. Container of the quest cards (first child = card template). Default: the one of UI_QuestList.")]
        [SerializeField] private Transform questsContainer;

        private readonly Dictionary<string, Quest> _questDataDict = new Dictionary<string, Quest>();
        private Transform _questTemplate;

        private UI_QuestNotifier _notifierQuestUI;
        private UI_QuestDetails _detailsUI;
        private UI_QuestTracker _trackerUI;
        private UI_QuestCompletedPopup _completedPopup;
        private Quest _trackedQuest;
        private bool _loading;

        /// <summary>Raised when a quest is started, completed, tracked or untracked, or when the quests were just loaded.</summary>
        public event System.Action OnQuestStateChanged;

        private void Awake()
        {
            ServiceLocator.AddService<QuestManager>(gameObject);
        }

        private void OnDestroy()
        {
            ServiceLocator.RemoveService<QuestManager>(this);
        }

        /// <summary>Loads the quests and creates their cards. Call it once, when the scene is ready.</summary>
        public void Init()
        {
            _notifierQuestUI = ServiceLocator.GetService<UI_QuestNotifier>();
            _detailsUI = ServiceLocator.GetService<UI_QuestDetails>();
            _trackerUI = ServiceLocator.GetService<UI_QuestTracker>();
            _completedPopup = ServiceLocator.GetService<UI_QuestCompletedPopup>();

            var list = ServiceLocator.GetService<UI_QuestList>();
            Transform container = questsContainer != null ? questsContainer : (list != null ? list.CardsContainer : null);
            if (container == null || container.childCount == 0)
            {
                MUPLogger.Error("QuestManager : no quest container, add a UI_QuestList or set questsContainer (first child = card template)", this);
                return;
            }
            _questTemplate = container.GetChild(0);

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
                quest.OnStarted += () => OnQuestStateChanged?.Invoke();
                quest.OnProgressionChanged += () => NotifyStepCompleted(quest);
                quest.OnCompleted += () => OnQuestCompleted(quest);
                MUPLogger.Info(quest.id + " loaded");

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
            OnQuestStateChanged?.Invoke();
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

            quest.Active(true);
            if (_notifierQuestUI != null)
                _notifierQuestUI.ShowQuestUnlocked(quest, showViewButton);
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
                    OnQuestStateChanged?.Invoke();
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
            OnQuestStateChanged?.Invoke();
        }

        /// <summary>Fills the cards and the quest screens again, after the game language changed.</summary>
        public void RefreshTexts()
        {
            var list = ServiceLocator.GetService<UI_QuestList>();
            Transform container = questsContainer != null ? questsContainer : (list != null ? list.CardsContainer : null);
            if (container != null)
            {
                foreach (var card in container.GetComponentsInChildren<QuestUI>(true))
                    card.RefreshTexts();
            }

            if (_trackedQuest != null && _trackerUI != null)
                _trackerUI.Setup(_trackedQuest);
            if (_detailsUI != null)
                _detailsUI.RefreshTexts();
            OnQuestStateChanged?.Invoke();
        }

        /// <summary>Opens the details screen of a quest.</summary>
        public void ShowQuestDetails(Quest quest)
        {
            if (_detailsUI == null)
                return;
            _detailsUI.Setup(quest);
            _detailsUI.Show();
        }

        public void HideQuestDetails()
        {
            if (_detailsUI != null)
                _detailsUI.Hide();
        }

        [System.Obsolete("Use ShowQuestDetails.")]
        public void ShowExtendedQuestUI(Quest quest) => ShowQuestDetails(quest);

        [System.Obsolete("Use HideQuestDetails.")]
        public void HideExtendedQuestUI() => HideQuestDetails();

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
            HideQuestDetails();
            MUPLogger.Info("QuestManager : progression reset");
            OnQuestStateChanged?.Invoke();
        }

        /// <summary>Opens the quest list with the details of this quest.</summary>
        public void ShowQuest(Quest quest)
        {
            var list = ServiceLocator.GetService<UI_QuestList>();
            if (list != null)
                list.Show();
            ShowQuestDetails(quest);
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
        /// Restores a snapshot taken by <see cref="GetState"/>, after <see cref="Init"/>. Nothing is granted or announced.
        /// Quests missing from the snapshot stay as they are.
        /// </summary>
        public void LoadState(QuestsState state)
        {
            if (state == null || state.quests == null)
                return;

            _loading = true;
            try
            {
                foreach (var questState in state.quests)
                {
                    if (questState == null)
                        continue;
                    if (_questDataDict.TryGetValue(questState.id, out var quest))
                        quest.LoadState(questState);
                    else
                        MUPLogger.Warning("QuestManager : saved quest '" + questState.id + "' no longer exists, ignored", this);
                }
            }
            finally
            {
                _loading = false;
            }

            if (!string.IsNullOrEmpty(state.trackedQuestId) && _questDataDict.TryGetValue(state.trackedQuestId, out var tracked) && !tracked.isCompleted)
                TrackQuest(tracked, true);
            else if (_trackedQuest != null)
                TrackQuest(_trackedQuest, false);

            OnQuestStateChanged?.Invoke();
        }
    }
}
