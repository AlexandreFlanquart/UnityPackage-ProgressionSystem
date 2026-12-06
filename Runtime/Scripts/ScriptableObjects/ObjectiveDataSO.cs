using UnityEngine;

namespace MyUnityPackage.ProgressionSystem
{
    public abstract class ObjectiveDataSO : ScriptableObject
    {
        [Tooltip("Objective name shown in the quest details and the tracker, or a localization term.")]
        [SerializeField] private string title;
        public string Title => title;
        [Tooltip("Optional longer text of the objective, or a localization term.")]
        [TextArea][SerializeField] private string description;
        public string Description => description;

        public abstract IQuestObjective CreateRuntimeObjective();

    }
}
