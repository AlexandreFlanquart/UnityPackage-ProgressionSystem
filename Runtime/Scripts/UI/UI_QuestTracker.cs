using System;
using MyUnityPackage.Toolkit;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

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

        [Serializable]
        private struct StepPanel
        {
            [Tooltip("Index of the quest step (0 = first) during which the panel is shown.")]
            [SerializeField, Min(0)] private int stepIndex;
            [Tooltip("Panel shown while the tracked quest is on that step, hidden otherwise. Put one under the expanded panel and one under the collapsed panel to cover both states.")]
            [SerializeField] private GameObject panel;

            public int StepIndex => stepIndex;
            public GameObject Panel => panel;
        }

        [Header("Step panels (optional)")]
        [Tooltip("Panels tied to a step of the tracked quest. Several entries may share a step. A step without entry shows none; a completed quest shows none.")]
        [SerializeField] private StepPanel[] stepPanels;

        [Header("Collapse (optional)")]
        [Tooltip("Full tracker (title, description, objectives), shown while expanded.")]
        [SerializeField] private GameObject expandedPanel;
        [Tooltip("Compact tracker (title and progression), shown while collapsed.")]
        [SerializeField] private GameObject collapsedPanel;
        [Tooltip("Clicking it collapses the tracker. Usually on the expanded panel.")]
        [SerializeField] private Button collapseButton;
        [Tooltip("Clicking it expands the tracker. Usually on the collapsed panel.")]
        [SerializeField] private Button expandButton;
        [Tooltip("Quest title on the collapsed panel.")]
        [SerializeField] private TextMeshProUGUI collapsedTitleText;
        [Tooltip("Step count (\"1 / 3\") on the collapsed panel.")]
        [SerializeField] private TextMeshProUGUI collapsedProgressText;
        [Tooltip("Start with the collapsed panel instead of the full one.")]
        [SerializeField] private bool startCollapsed;

        [Tooltip("Sorting order of the screen once nested under @UI: it then draws and receives clicks above lower screens (HUD overlay, below the screens).")]
        [SerializeField] private int sortingOrder = 3;

        private Quest _trackedQuest;
        // Null until the first switch: SetCollapsed may be called before Awake, which must not undo it.
        private bool? _collapsed;

        /// <summary>True while the compact panel is shown instead of the full one.</summary>
        public bool IsCollapsed => _collapsed ?? startCollapsed;

        /// <summary>Raised when the tracker is collapsed (true) or expanded (false).</summary>
        public event Action<bool> CollapsedChanged;

        /// <summary>Switches between the compact and the full panel. Kept when the tracked quest changes.</summary>
        public void SetCollapsed(bool collapsed)
        {
            if (IsCollapsed == collapsed) return;
            _collapsed = collapsed;
            ApplyCollapsed();
            CollapsedChanged?.Invoke(collapsed);
        }

        public void ToggleCollapsed() => SetCollapsed(!IsCollapsed);

        private void ApplyCollapsed()
        {
            if (expandedPanel != null) expandedPanel.SetActive(!IsCollapsed);
            if (collapsedPanel != null) collapsedPanel.SetActive(IsCollapsed);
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
        }

        protected override void Awake()
        {
            base.Awake();
            ApplySorting();
            ServiceLocator.AddService<UI_QuestTracker>(gameObject, replaceExisting: true);

            if (collapseButton != null) collapseButton.onClick.AddListener(ToggleCollapsed);
            if (expandButton != null) expandButton.onClick.AddListener(ToggleCollapsed);
            ApplyCollapsed();
        }

        private void OnDestroy()
        {
            if (collapseButton != null) collapseButton.onClick.RemoveListener(ToggleCollapsed);
            if (expandButton != null) expandButton.onClick.RemoveListener(ToggleCollapsed);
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
            if (collapsedTitleText != null)
                collapsedTitleText.text = ProgressionText.Localize(quest.title);
            Refresh();
        }

        // Called at setup and each time a step is completed.
        private void Refresh()
        {
            if (stepPanels != null)
                foreach (StepPanel entry in stepPanels)
                    if (entry.Panel != null) entry.Panel.SetActive(_trackedQuest.IsOnStep(entry.StepIndex));

            string progression = $"{_trackedQuest.currentProgression} / {_trackedQuest.maxProgression}";
            if (progressionText != null) progressionText.text = progression;
            if (collapsedProgressText != null) collapsedProgressText.text = progression;
            if (objectiveTemplate != null && objectiveContainer != null)
                ObjectiveUI.Populate(objectiveTemplate, objectiveContainer, _trackedQuest);
        }
    }
}
