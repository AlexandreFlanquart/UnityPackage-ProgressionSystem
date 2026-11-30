using System.Collections.Generic;
using UnityEngine;

namespace MyUnityPackage.ProgressionSystem
{
    [CreateAssetMenu(fileName = "QuestDataSO", menuName = "ScriptableObjects/Quest/QuestDataSO")]
    public class QuestDataSO : ScriptableObject
    {
        [SerializeField] private string id;    
        [SerializeField] private string title;
        [TextArea] [SerializeField] private string description;
        [SerializeField] private List<QuestStepDataSO> steps;
        [Tooltip("Granted automatically when the quest is completed (XP, currency, items...).")]
        [SerializeField] private List<RewardSO> rewards = new List<RewardSO>();

        /// <summary>A quest needs an id and at least one valid step.</summary>
        public bool IsValid(out string error)
        {
            error = null;
            if (string.IsNullOrWhiteSpace(id))
                error = "empty quest id";
            else if (steps == null || steps.Count == 0)
                error = "quest '" + id + "' has no step";
            else if (steps.Contains(null))
                error = "quest '" + id + "' has an empty step slot";
            else
            {
                foreach (var step in steps)
                {
                    if (!step.IsValid(out error))
                        break;
                }
            }
            return error == null;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (!IsValid(out string error))
                MyUnityPackage.Toolkit.MUPLogger.Warning("QuestDataSO : " + error, this);
        }
#endif

        public Quest CreateRuntimeQuest()
        {
            var runtimeSteps = new List<QuestStep>();
            foreach (var data in steps)
                runtimeSteps.Add(data.CreateRuntimeStep());

            return new Quest(id, title, description, runtimeSteps, rewards);
        }
    }
}