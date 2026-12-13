using TMPro;
using UnityEngine;

namespace MyUnityPackage.ProgressionSystem
{
    public class ObjectiveUI : MonoBehaviour
    {
        public TextMeshProUGUI titleText;
        [Tooltip("Optional (compact rows may only show the title and the count).")]
        public TextMeshProUGUI descriptionText;
        public TextMeshProUGUI countText;
        [Tooltip("Optional. Image (type Filled) showing the objective progression.")]
        [SerializeField] private UnityEngine.UI.Image progressFill;

        [Tooltip("Hides the count and the progress bar when the objective needs a single action (max = 1): the row then shows its text only.")]
        [SerializeField] private bool hideCountIfSingle;

        private IQuestObjective _objective;

        /// <summary>
        /// Fills <paramref name="container"/> with one row per objective of the current step of the quest
        /// (template is left untouched, inactive). Nothing is shown for a completed quest.
        /// </summary>
        public static void Populate(GameObject template, Transform container, Quest quest)
        {
            for (int i = container.childCount - 1; i >= 0; i--)
            {
                var child = container.GetChild(i).gameObject;
                if (child != template)
                    Destroy(child);
            }
            template.SetActive(false);

            // A completed quest has no current step anymore.
            if (quest.isCompleted)
                return;

            foreach (var objective in quest.steps[quest.currentProgression].objectives)
            {
                var row = Instantiate(template, container);
                row.SetActive(true);
                row.GetComponent<ObjectiveUI>().Setup(objective);
            }
        }

        public void Setup(IQuestObjective objective)
        {
            if (_objective != null)
                _objective.OnProgress -= UpdateProgression;

            _objective = objective;
            titleText.text = ProgressionText.Localize(objective.Title);
            if (descriptionText != null)
                descriptionText.text = ProgressionText.Localize(objective.Description);
            objective.OnProgress += UpdateProgression;
            UpdateProgression(objective.CurrentProgression, objective.MaxProgression);
        }

        private void OnDestroy()
        {
            if (_objective != null)
                _objective.OnProgress -= UpdateProgression;
        }

        public void UpdateProgression(int count, int max)
        {
            countText.text = count + " / " + max;
            if (hideCountIfSingle && max <= 1)
            {
                countText.gameObject.SetActive(false);
                if (progressFill != null) progressFill.gameObject.SetActive(false);
                return;
            }

            if (progressFill != null)
                progressFill.fillAmount = max > 0 ? (float)count / max : 0f;
        }
    }
}
