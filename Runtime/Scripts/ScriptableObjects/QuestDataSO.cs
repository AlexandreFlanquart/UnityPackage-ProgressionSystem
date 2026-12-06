using System.Collections.Generic;
using UnityEngine;

namespace MyUnityPackage.ProgressionSystem
{
    [CreateAssetMenu(fileName = "QuestDataSO", menuName = "ScriptableObjects/Quest/QuestDataSO")]
    public class QuestDataSO : ScriptableObject
    {
        [Tooltip("Stable id of the quest, used to start it and in the save. Never change it once shipped.")]
        [SerializeField] private string id;
        [Tooltip("Quest name, or a localization term (translated through ProgressionText).")]
        [SerializeField] private string title;
        [Tooltip("Quest description shown in the journal and the notifier, or a localization term.")]
        [TextArea] [SerializeField] private string description;
        [Tooltip("Steps in order: the quest moves to the next step once every objective of the current one is done.")]
        [SerializeField] private List<QuestStepDataSO> steps;
        [Tooltip("Granted automatically when the quest is completed (XP, currency, items...).")]
        [SerializeField] private List<RewardSO> rewards = new List<RewardSO>();
        [Tooltip("Optional text shown by UI_QuestCompletedPopup when the quest is completed (e.g. what to do next), " +
                 "or a localization term. Empty: the popup shows no message.")]
        [TextArea] [SerializeField] private string completionMessage;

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

            return new Quest(id, title, description, runtimeSteps, rewards, completionMessage);
        }
    }
}