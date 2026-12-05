using MyUnityPackage.Toolkit;
using TMPro;
using UnityEngine;

namespace MyUnityPackage.ProgressionSystem
{
    /// <summary>HUD screen for the tracked quest: title, description, step count and the live objectives of the current step.</summary>
    public class UI_QuestTracker : UI_Base
    {
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI descriptionText;
        [SerializeField] private TextMeshProUGUI progressionText;

        [Header("Objectives (optional)")]
        [Tooltip("Row with an ObjectiveUI. Left inactive, it is cloned for each objective of the current step.")]
        [SerializeField] private GameObject objectiveTemplate;
        [SerializeField] private Transform objectiveContainer;

        [Tooltip("Sorting order of the screen once nested under @UI: it then draws and receives clicks above lower screens (HUD overlay, below the screens).")]
        [SerializeField] private int sortingOrder = 3;

        private Quest _trackedQuest;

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
            ServiceLocator.AddService<UI_QuestTracker>(gameObject, replaceExisting: true);
        }

        private void OnDestroy()
        {
            if (_trackedQuest != null)
                _trackedQuest.OnProgressionChanged -= Refresh;
            ServiceLocator.RemoveService<UI_QuestTracker>(this);
        }

        /// <summary>Fills the screen with a quest. Call <see cref="UI_Base.Show"/> to display it.</summary>
        public void Setup(Quest quest)
        {
            if (_trackedQuest != null)
                _trackedQuest.OnProgressionChanged -= Refresh;

            _trackedQuest = quest;
            _trackedQuest.OnProgressionChanged += Refresh;
            if (titleText != null)
                titleText.text = ProgressionText.Localize(quest.title);
            if (descriptionText != null)
                descriptionText.text = ProgressionText.Localize(quest.description);
            Refresh();
        }

        // Called at setup and each time a step is completed.
        private void Refresh()
        {
            if (progressionText != null)
                progressionText.text = $"{_trackedQuest.currentProgression} / {_trackedQuest.maxProgression}";
            if (objectiveTemplate != null && objectiveContainer != null)
                ObjectiveUI.Populate(objectiveTemplate, objectiveContainer, _trackedQuest);
        }
    }
}
