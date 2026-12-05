using MyUnityPackage.Toolkit;
using TMPro;
using UnityEngine;

namespace MyUnityPackage.ProgressionSystem
{
    /// <summary>
    /// Quest list screen: one card per quest, with the tabs "in progress" / "completed".
    /// Open it with <see cref="UI_Base.Show"/>; closing it also closes the quest details.
    /// </summary>
    public class UI_QuestList : UI_Base
    {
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

        [Tooltip("Sorting order of the screen once nested under @UI: it then draws and receives clicks above lower screens (HUD < list < details < notifier < popup).")]
        [SerializeField] private int sortingOrder = 5;

        private QuestManager _manager;
        private bool _showCompleted;

        /// <summary>Container of the quest cards, used by <see cref="QuestManager"/> to create them.</summary>
        public Transform CardsContainer => cardsContainer;

        protected override void Awake()
        {
            base.Awake();
            ApplySorting();
            ServiceLocator.AddService<UI_QuestList>(gameObject, replaceExisting: true);
        }

        protected override void Start()
        {
            base.Start();
            closeButton.onClick.AddListener(Hide);
            inProgressButton.onClick.AddListener(ShowInProgress);
            completedButton.onClick.AddListener(ShowCompleted);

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
            if (_manager != null)
                _manager.OnQuestStateChanged -= Refresh;
            ServiceLocator.RemoveService<UI_QuestList>(this);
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

        public override void Hide()
        {
            base.Hide();
            // Separate screens: closing the list closes the details opened from it.
            var details = ServiceLocator.GetService<UI_QuestDetails>();
            if (details != null)
                details.Hide();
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
            foreach (Transform child in cardsContainer)
            {
                var card = child.GetComponent<QuestUI>();
                if (card == null || card.Quest == null)
                    continue; // template

                bool isCompleted = card.Quest.isCompleted;
                if (isCompleted) completed++; else inProgress++;
                child.gameObject.SetActive(isCompleted == _showCompleted);
            }

            if (inProgressButton == null)
                return; // not started yet

            inProgressButton.interactable = _showCompleted;
            completedButton.interactable = !_showCompleted;
            if (inProgressLabel != null)
                inProgressLabel.text = ProgressionText.Format(inProgressFormat, inProgress);
            if (completedLabel != null)
                completedLabel.text = ProgressionText.Format(completedFormat, completed);
        }
    }
}
