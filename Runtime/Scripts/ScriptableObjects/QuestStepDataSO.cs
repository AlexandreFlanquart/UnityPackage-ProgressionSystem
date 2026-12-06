using System.Collections.Generic;
using UnityEngine;

namespace MyUnityPackage.ProgressionSystem
{   
    [CreateAssetMenu(fileName = "QuestStepDataSO", menuName = "ScriptableObjects/Quest/QuestStepDataSO")]
    public class QuestStepDataSO : ScriptableObject
    {
        [Tooltip("Name of the step in the quest details. Empty: the title of its first objective.")]
        [SerializeField] private string title;
        [Tooltip("Objectives of the step: all of them must be done, in any order, to move to the next step.")]
        [SerializeField] private List<ObjectiveDataSO> objectives;

        /// <summary>A step needs at least one objective, and none of them may be empty.</summary>
        public bool IsValid(out string error)
        {
            error = null;
            if (objectives == null || objectives.Count == 0)
                error = "step '" + name + "' has no objective";
            else if (objectives.Contains(null))
                error = "step '" + name + "' has an empty objective slot";
            return error == null;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (!IsValid(out string error))
                MyUnityPackage.Toolkit.MUPLogger.Warning("QuestStepDataSO : " + error, this);
        }
#endif

        public QuestStep CreateRuntimeStep()
        {
            var runtimeObjectives = new List<IQuestObjective>();
            foreach (var data in objectives)
                runtimeObjectives.Add(data.CreateRuntimeObjective());

            return new QuestStep(runtimeObjectives, title);
        }


    }
}