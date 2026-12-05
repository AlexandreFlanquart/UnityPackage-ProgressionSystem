using TMPro;
using UnityEngine;

namespace MyUnityPackage.ProgressionSystem
{
    /// <summary>One row of the step list of the quest details: done, current (with its live count) or upcoming.</summary>
    public class QuestStepUI : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI titleText;
        [Tooltip("\"Fait\" / \"Ensuite\", or the count of the current step.")]
        [SerializeField] private TextMeshProUGUI statusText;
        [Header("State markers (optional)")]
        [SerializeField] private GameObject doneMarker;
        [SerializeField] private GameObject currentMarker;
        [SerializeField] private GameObject upcomingMarker;
        [SerializeField] private string doneText = "Fait";
        [SerializeField] private string upcomingText = "Ensuite";

        private QuestStep _step;
        private bool _isCurrent;

        /// <summary>Fills <paramref name="container"/> with one row per step (the template is left inactive).</summary>
        public static void Populate(GameObject template, Transform container, Quest quest)
        {
            for (int i = container.childCount - 1; i >= 0; i--)
            {
                var child = container.GetChild(i).gameObject;
                if (child != template)
                    Destroy(child);
            }
            template.SetActive(false);

            for (int i = 0; i < quest.steps.Count; i++)
            {
                var row = Instantiate(template, container);
                row.SetActive(true);
                row.GetComponent<QuestStepUI>().Setup(quest.steps[i], i < quest.currentProgression, i == quest.currentProgression);
            }
        }

        public void Setup(QuestStep step, bool done, bool current)
        {
            Unsubscribe();
            _step = step;
            _isCurrent = current;
            titleText.text = ProgressionText.Localize(step.Title);

            if (doneMarker != null)
                doneMarker.SetActive(done);
            if (currentMarker != null)
                currentMarker.SetActive(current);
            if (upcomingMarker != null)
                upcomingMarker.SetActive(!done && !current);

            if (!current)
            {
                statusText.text = ProgressionText.Localize(done ? doneText : upcomingText);
                return;
            }

            foreach (var objective in step.objectives)
                objective.OnProgress += RefreshCount;
            RefreshCount(0, 0);
        }

        private void OnDestroy() => Unsubscribe();

        // Count of the whole step: the sum of its objectives.
        private void RefreshCount(int _, int __)
        {
            int count = 0;
            int max = 0;
            foreach (var objective in _step.objectives)
            {
                count += objective.CurrentProgression;
                max += objective.MaxProgression;
            }
            statusText.text = count + " / " + max;
        }

        private void Unsubscribe()
        {
            if (_step == null || !_isCurrent)
                return;
            foreach (var objective in _step.objectives)
                objective.OnProgress -= RefreshCount;
        }
    }
}
