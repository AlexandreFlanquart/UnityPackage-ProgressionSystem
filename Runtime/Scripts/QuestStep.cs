using System;
using System.Collections.Generic;
using MyUnityPackage.Toolkit;

namespace MyUnityPackage.ProgressionSystem
{
    public class QuestStep
    {
        public int currentProgression {get; private set;}
        public int maxProgression {get; private set;} 
        public bool isCompleted => currentProgression >= maxProgression;

        public List<IQuestObjective> objectives { get; private set; }
        public event Action<int, int> OnProgress;
        public event Action OnCompleted;

        private bool _started;

        /// <summary>Name of the step; falls back to the title of its first objective.</summary>
        public string Title => !string.IsNullOrEmpty(_title) ? _title : objectives.Count > 0 ? objectives[0].Title : string.Empty;

        private readonly string _title;

        public QuestStep(List<IQuestObjective> _objectives, string title = null)
        {
            _title = title;
            objectives = _objectives;
            currentProgression = 0;
            maxProgression = _objectives.Count;
            foreach (IQuestObjective _objective in objectives){
                _objective.OnCompleted += OnProgressChange;
            }
        }

        /// <summary>
        /// Starts every objective. Idempotent: objectives are never started twice (no double subscription).
        /// A step restored with all its objectives done completes at once.
        /// </summary>
        public void Start()
        {
            if (_started)
                return;

            if (isCompleted)
            {
                OnCompleted?.Invoke();
                return;
            }

            _started = true;
            MUPLogger.Info("QuestStep : Start");
            foreach (var objective in objectives)
            {
                objective.Start();
                // An objective already done may complete the step, which stops it: the next ones must not start.
                if (!_started)
                    return;
            }
        }

        /// <summary>Stops every objective. Does nothing if the step is not started.</summary>
        public void Stop()
        {
            if (!_started)
                return;
            _started = false;
            MUPLogger.Info("QuestStep : Stop");
            foreach (var objective in objectives)
                objective.Stop();
        }

        /// <summary>
        /// Restores the progress of each objective silently (a saved quest). Ignored if the objective count
        /// differs from the save (the quest data changed since).
        /// </summary>
        public void Restore(int[] progress)
        {
            if (progress == null || progress.Length != objectives.Count)
            {
                if (progress != null && progress.Length > 0)
                    MUPLogger.Warning("QuestStep : saved progress ignored, objective count changed");
                return;
            }

            int done = 0;
            for (int i = 0; i < objectives.Count; i++)
            {
                objectives[i].Restore(progress[i]);
                if (objectives[i].IsCompleted)
                    done++;
            }
            currentProgression = done;
        }

        private void OnProgressChange(){
            if(isCompleted) return;

            MUPLogger.Info("QuestStep - OnProgressChange");
            currentProgression++;
            MUPLogger.Info("QuestStep - currentProgress : " + currentProgression);
            OnProgress?.Invoke(currentProgression, maxProgression);

            if (isCompleted)
            {
                OnCompleted?.Invoke();
                MUPLogger.Info("QuestStep - OnCompleted");
            }
        }
    }
}