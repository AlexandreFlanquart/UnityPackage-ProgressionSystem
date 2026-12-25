using System;

namespace MyUnityPackage.ProgressionSystem
{
    /// <summary>Serializable snapshot of one <see cref="Quest"/> (JsonUtility compatible).</summary>
    [Serializable]
    public class QuestState
    {
        public string id;
        public bool active;
        /// <summary>
        /// Stays true if an update adds steps to the quest. False in the saves made before this field (schema 1): they
        /// are completed when <see cref="step"/> is the number of steps.
        /// </summary>
        public bool completed;
        /// <summary>Index of the current step (the number of steps for a completed quest).</summary>
        public int step;
        /// <summary>Progress of each objective of the current step, in order. Empty for a completed quest.</summary>
        public int[] objectives = Array.Empty<int>();
    }

    /// <summary>Serializable snapshot of every quest and of the tracked quest (JsonUtility compatible).</summary>
    [Serializable]
    public class QuestsState
    {
        /// <summary>Bump when the shape changes so that loaders can migrate older saves.</summary>
        public int schemaVersion = 2;
        public QuestState[] quests = Array.Empty<QuestState>();
        public string trackedQuestId;
    }
}
