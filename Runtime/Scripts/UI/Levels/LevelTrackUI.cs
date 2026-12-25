using System.Collections.Generic;
using MyUnityPackage.Toolkit;
using UnityEngine;

namespace MyUnityPackage.ProgressionSystem
{
    /// <summary>
    /// Optional scrollable list of every level with its rewards. Simply leave it out of the scene if the game does not need it.
    /// </summary>
    public class LevelTrackUI : MonoBehaviour
    {
        [SerializeField] private UnityEngine.UI.ScrollRect scrollRect;
        [Tooltip("Content of the ScrollRect: the nodes are created under it.")]
        [SerializeField] private Transform content;
        [SerializeField] private LevelNodeUI nodeTemplate;
        [SerializeField] private bool scrollToCurrentLevel = true;

        private readonly List<LevelNodeUI> _nodes = new List<LevelNodeUI>();
        private LevelManager _manager;

        private void Start()
        {
            _manager = ServiceLocator.GetService<LevelManager>();
            if (_manager == null)
            {
                MUPLogger.Error("LevelTrackUI : no LevelManager in the scene", this);
                return;
            }

            nodeTemplate.gameObject.SetActive(false);
            for (int level = 1; level <= _manager.MaxLevel; level++)
            {
                var node = Instantiate(nodeTemplate, content);
                node.gameObject.SetActive(true);
                node.Setup(_manager, level);
                _nodes.Add(node);
            }

            _manager.OnLevelUp += OnChanged;
            _manager.OnLevelClaimed += OnChanged;
            _manager.OnStateLoaded += RefreshAll;
            if (scrollToCurrentLevel)
                ScrollToCurrentLevel();
        }

        private void OnDestroy()
        {
            if (_manager == null)
                return;
            _manager.OnLevelUp -= OnChanged;
            _manager.OnLevelClaimed -= OnChanged;
            _manager.OnStateLoaded -= RefreshAll;
        }

        /// <summary>Fills the texts again after a language change.</summary>
        public void RefreshTexts()
        {
            foreach (var node in _nodes)
                node.RefreshTexts();
        }

        private void OnChanged(int level) => RefreshAll();

        private void RefreshAll()
        {
            foreach (var node in _nodes)
                node.Refresh();
        }

        private void ScrollToCurrentLevel()
        {
            if (_manager.MaxLevel < 2)
                return;

            // Layout must be built before a normalized position means anything.
            Canvas.ForceUpdateCanvases();
            float ratio = (_manager.Level - 1f) / (_manager.MaxLevel - 1f);
            if (scrollRect.horizontal)
                scrollRect.horizontalNormalizedPosition = ratio;
            else
                scrollRect.verticalNormalizedPosition = 1f - ratio;
        }
    }
}
