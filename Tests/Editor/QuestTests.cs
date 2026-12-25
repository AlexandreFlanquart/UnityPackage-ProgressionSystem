using System.Collections.Generic;
using MyUnityPackage.ProgressionSystem;
using MyUnityPackage.Toolkit;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class QuestTests
{
    // Objective double: counts Start/Stop calls and lets the test make progress by hand.
    private class FakeObjective : ObjectiveBase
    {
        public int Starts { get; private set; }
        public int Stops { get; private set; }

        public FakeObjective(int max = 1) : base("title", "description", max) { }
        public override void Start() => Starts++;
        public override void Stop() => Stops++;
        public void Hit(int amount = 1) => AddProgress(amount);
    }

    // Counts facts the player already owns: done as soon as it starts.
    private class OwnedFactObjective : FakeObjective
    {
        public override void Start()
        {
            base.Start();
            Hit(MaxProgression);
        }
    }

    private class FakeObjectiveSO : ObjectiveDataSO
    {
        public override IQuestObjective CreateRuntimeObjective() => new FakeObjective();
    }

    private static QuestStep Step(params FakeObjective[] objectives)
    {
        return new QuestStep(new List<IQuestObjective>(objectives));
    }

    private static Quest NewQuest(params QuestStep[] steps)
    {
        return new Quest("q", "title", "description", new List<QuestStep>(steps));
    }

    [Test]
    public void Reset_CompletedQuest_IsLockedAndCanBePlayedAgain()
    {
        var o = new FakeObjective();
        var quest = NewQuest(Step(o));
        quest.Active(true);
        quest.Track(true);
        o.Hit();

        quest.Reset();

        Assert.IsFalse(quest.isCompleted);
        Assert.IsFalse(quest.isActive);
        Assert.IsFalse(quest.isTracked);
        Assert.AreEqual(0, o.CurrentProgression);

        quest.Active(true);
        o.Hit();
        Assert.IsTrue(quest.isCompleted);
    }

    [Test]
    public void IsOnStep_IsTrueOnlyDuringThatStep()
    {
        var first = new FakeObjective();
        var quest = NewQuest(Step(first), Step(new FakeObjective()));
        quest.Active(true);

        Assert.IsTrue(quest.IsOnStep(0));
        Assert.IsFalse(quest.IsOnStep(1));

        first.Hit();

        Assert.IsFalse(quest.IsOnStep(0));
        Assert.IsTrue(quest.IsOnStep(1));
    }

    [Test]
    public void IsOnStep_CompletedQuest_IsFalse()
    {
        var o = new FakeObjective();
        var quest = NewQuest(Step(o));
        quest.Active(true);
        o.Hit();

        Assert.IsFalse(quest.IsOnStep(0));
    }

    [Test]
    public void Reset_ActiveQuest_StopsObjectives()
    {
        var o = new FakeObjective();
        var quest = NewQuest(Step(o));
        quest.Active(true);
        quest.Reset();
        Assert.AreEqual(1, o.Stops);
    }

    [Test]
    public void StepTitle_FallsBackToFirstObjective()
    {
        Assert.AreEqual("title", Step(new FakeObjective()).Title);
        Assert.AreEqual("named", new QuestStep(new List<IQuestObjective> { new FakeObjective() }, "named").Title);
    }

    [Test]
    public void Translator_IsUsed_AndEmptyKeepsTheText()
    {
        ProgressionText.Translator = term => term == "known" ? "connu" : null;
        try
        {
            Assert.AreEqual("connu", ProgressionText.Localize("known"));
            Assert.AreEqual("other", ProgressionText.Localize("other"));
        }
        finally
        {
            ProgressionText.Translator = null;
        }
    }

    [Test]
    public void Localize_FallsBackToTheToolkitTranslator()
    {
        ToolkitLocalization.Translator = term => term == "known" ? "toolkit" : null;
        try
        {
            Assert.AreEqual("toolkit", ProgressionText.Localize("known"));
            Assert.AreEqual("other", ProgressionText.Localize("other"));

            ProgressionText.Translator = term => "package";
            Assert.AreEqual("package", ProgressionText.Localize("known"));
        }
        finally
        {
            ToolkitLocalization.Translator = null;
            ProgressionText.Translator = null;
        }
    }

    [Test]
    public void Active_Twice_StartsObjectivesOnce()
    {
        var o = new FakeObjective();
        var quest = NewQuest(Step(o));
        quest.Active(true);
        quest.Active(true);
        Assert.AreEqual(1, o.Starts);
    }

    [Test]
    public void Active_OnCompletedQuest_DoesNothing()
    {
        var o = new FakeObjective();
        var quest = NewQuest(Step(o));
        quest.Active(true);
        o.Hit();
        Assert.IsTrue(quest.isCompleted);

        Assert.DoesNotThrow(() => quest.Active(true));
        Assert.AreEqual(1, o.Starts);
    }

    [Test]
    public void Active_False_StopsObjectives_AndTrueRestartsThem()
    {
        var o = new FakeObjective();
        var quest = NewQuest(Step(o));
        quest.Active(true);
        quest.Active(false);
        Assert.AreEqual(1, o.Stops);
        Assert.IsFalse(quest.isActive);

        quest.Active(true);
        Assert.AreEqual(2, o.Starts);
    }

    [Test]
    public void Active_False_OnInactiveQuest_DoesNothing()
    {
        var o = new FakeObjective();
        var quest = NewQuest(Step(o));
        quest.Active(false);
        Assert.AreEqual(0, o.Stops);
    }

    [Test]
    public void CompletedStep_IsStopped_AndNextStepStarted()
    {
        var first = new FakeObjective();
        var second = new FakeObjective();
        var quest = NewQuest(Step(first), Step(second));
        quest.Active(true);

        first.Hit();

        Assert.AreEqual(1, first.Stops);
        Assert.AreEqual(1, second.Starts);
        Assert.AreEqual(1, quest.currentProgression);
        Assert.IsFalse(quest.isCompleted);
    }

    [Test]
    public void LastStep_CompletesQuest_Once()
    {
        var first = new FakeObjective();
        var second = new FakeObjective();
        var quest = NewQuest(Step(first), Step(second));
        int progressEvents = 0, completedEvents = 0;
        quest.OnProgressionChanged += () => progressEvents++;
        quest.OnCompleted += () => completedEvents++;
        quest.Active(true);

        first.Hit();
        second.Hit();
        second.Hit(); // extra progress after completion is ignored

        Assert.IsTrue(quest.isCompleted);
        Assert.AreEqual(2, progressEvents);
        Assert.AreEqual(1, completedEvents);
        Assert.AreEqual(1, second.Stops);
    }

    [Test]
    public void Step_NeedsEveryObjective()
    {
        var a = new FakeObjective();
        var b = new FakeObjective(2);
        var quest = NewQuest(Step(a, b));
        quest.Active(true);

        a.Hit();
        Assert.AreEqual(0, quest.currentProgression);
        b.Hit();
        Assert.AreEqual(0, quest.currentProgression);
        b.Hit();
        Assert.IsTrue(quest.isCompleted);
    }

    [Test]
    public void Active_ObjectiveAlreadyDone_IsStartedThenCompleted()
    {
        var quest = NewQuest(Step(new OwnedFactObjective()));
        var events = new List<string>();
        quest.OnStarted += () => events.Add("started");
        quest.OnCompleted += () => events.Add("completed");

        quest.Active(true);

        CollectionAssert.AreEqual(new[] { "started", "completed" }, events);
    }

    [Test]
    public void Active_False_BetweenTwoSteps_PausesTheNextStep()
    {
        var first = new FakeObjective();
        var second = new FakeObjective();
        var quest = NewQuest(Step(first), Step(second));
        System.Action pause = () => quest.Active(false);
        quest.OnProgressionChanged += pause;
        quest.Active(true);

        first.Hit();
        Assert.IsFalse(quest.isActive);
        Assert.AreEqual(0, second.Starts);

        quest.Active(true);
        Assert.AreEqual(1, second.Starts);
    }

    [Test]
    public void RestartedByAProgressionHandler_CompletesOnce()
    {
        var first = new FakeObjective();
        var quest = NewQuest(Step(first), Step(new OwnedFactObjective()));
        int completed = 0;
        quest.OnCompleted += () => completed++;
        quest.OnProgressionChanged += () =>
        {
            if (quest.currentProgression != 1)
                return;
            quest.Active(false);
            quest.Active(true);
        };
        quest.Active(true);

        first.Hit();

        Assert.IsTrue(quest.isCompleted);
        Assert.AreEqual(1, completed);
    }

    [Test]
    public void Step_StartAndStop_AreIdempotent()
    {
        var o = new FakeObjective();
        var step = Step(o);
        step.Stop();
        Assert.AreEqual(0, o.Stops, "stop before start");

        step.Start();
        step.Start();
        Assert.AreEqual(1, o.Starts);

        step.Stop();
        step.Stop();
        Assert.AreEqual(1, o.Stops);
    }

    [Test]
    public void Track_RaisesEventOnlyOnChange()
    {
        var quest = NewQuest(Step(new FakeObjective()));
        int events = 0;
        quest.OnTrackChanged += () => events++;

        quest.Track(true);
        quest.Track(true);
        quest.Track(false);

        Assert.AreEqual(2, events);
        Assert.IsFalse(quest.isTracked);
    }

    [Test]
    public void QuestWithoutStep_IsCompleted_AndActivationDoesNotThrow()
    {
        var quest = NewQuest();
        Assert.IsTrue(quest.isCompleted);
        Assert.DoesNotThrow(() => quest.Active(true));
    }

    // ---- State (save / load)

    [Test]
    public void State_RoundTrip_RestoresStepAndObjectiveProgress()
    {
        var a = new FakeObjective(3);
        var b = new FakeObjective();
        var quest = NewQuest(Step(a, b), Step(new FakeObjective()));
        quest.Active(true);
        a.Hit(2);

        var state = quest.GetState();
        Assert.IsTrue(state.active);
        Assert.AreEqual(0, state.step);
        CollectionAssert.AreEqual(new[] { 2, 0 }, state.objectives);

        var a2 = new FakeObjective(3);
        var b2 = new FakeObjective();
        var restored = NewQuest(Step(a2, b2), Step(new FakeObjective()));
        restored.LoadState(state);

        Assert.AreEqual(2, a2.CurrentProgression);
        Assert.IsTrue(restored.isActive);
        Assert.AreEqual(1, a2.Starts, "objectives listen again after the load");

        a2.Hit();
        b2.Hit();
        Assert.AreEqual(1, restored.currentProgression, "the restored step can still be completed");
    }

    [Test]
    public void State_CompletedQuest_StaysCompletedAndActive_WithoutCompletionEvent()
    {
        var o = new FakeObjective();
        var quest = NewQuest(Step(o));
        quest.Active(true);
        o.Hit();
        var state = quest.GetState();
        Assert.AreEqual(1, state.step);
        Assert.IsEmpty(state.objectives);

        var o2 = new FakeObjective();
        var restored = NewQuest(Step(o2));
        int completedEvents = 0;
        restored.OnCompleted += () => completedEvents++;
        restored.LoadState(state);

        Assert.IsTrue(restored.isCompleted);
        Assert.IsTrue(restored.isActive);
        Assert.AreEqual(0, o2.Starts);
        Assert.AreEqual(0, completedEvents, "a loaded save must not grant rewards again");
    }

    [Test]
    public void State_CompletedQuest_StaysCompleted_WhenTheQuestGainsAStep()
    {
        var o = new FakeObjective();
        var quest = NewQuest(Step(o));
        quest.Active(true);
        o.Hit();
        string json = JsonUtility.ToJson(quest.GetState());

        var added = new FakeObjective();
        var updated = NewQuest(Step(new FakeObjective()), Step(added));
        updated.LoadState(JsonUtility.FromJson<QuestState>(json));

        Assert.IsTrue(updated.isCompleted);
        Assert.AreEqual(0, added.Starts);
    }

    [Test]
    public void State_SavedBeforeTheCompletedField_IsReadFromItsStep()
    {
        var completed = NewQuest(Step(new FakeObjective()));
        completed.LoadState(JsonUtility.FromJson<QuestState>("{\"id\":\"q\",\"active\":true,\"step\":1,\"objectives\":[]}"));
        Assert.IsTrue(completed.isCompleted);

        var running = NewQuest(Step(new FakeObjective()), Step(new FakeObjective()));
        running.LoadState(JsonUtility.FromJson<QuestState>("{\"id\":\"q\",\"active\":true,\"step\":1,\"objectives\":[0]}"));
        Assert.IsTrue(running.IsOnStep(1));
    }

    [Test]
    public void LoadState_StopsTheRunningStep_BeforeRestoring()
    {
        var o = new FakeObjective(2);
        var quest = NewQuest(Step(o));
        quest.Active(true);

        quest.LoadState(new QuestState { id = "q", active = true, step = 0, objectives = new[] { 1 } });

        Assert.AreEqual(1, o.Stops);
        Assert.AreEqual(2, o.Starts);
        Assert.AreEqual(1, o.CurrentProgression);
    }

    [Test]
    public void LoadState_StepCompletedWhileStarting_LeavesNoObjectiveStarted()
    {
        var done = new FakeObjective();
        var quest = NewQuest(Step(new OwnedFactObjective(), done));

        quest.LoadState(new QuestState { id = "q", active = true, step = 0, objectives = new[] { 0, 1 } });

        Assert.IsTrue(quest.isCompleted);
        Assert.AreEqual(0, done.Starts);
    }

    [Test]
    public void LoadState_ObjectiveNowSmallerThanTheSave_MovesToTheNextStep()
    {
        var reduced = new FakeObjective(5);
        var second = new FakeObjective();
        var quest = NewQuest(Step(reduced), Step(second));

        quest.LoadState(new QuestState { id = "q", active = true, step = 0, objectives = new[] { 7 } });

        Assert.AreEqual(1, quest.currentProgression);
        Assert.AreEqual(1, second.Starts);
    }

    [Test]
    public void LoadState_OlderSave_ClearsTheStepsDoneSince()
    {
        var first = new FakeObjective();
        var second = new FakeObjective();
        var quest = NewQuest(Step(first), Step(second), Step(new FakeObjective()));
        quest.Active(true);
        first.Hit();
        second.Hit();

        quest.LoadState(new QuestState { id = "q", active = true, step = 0, objectives = new[] { 0 } });
        first.Hit();
        Assert.AreEqual(1, quest.currentProgression);
        Assert.AreEqual(0, second.CurrentProgression);

        second.Hit();
        Assert.AreEqual(2, quest.currentProgression);
    }

    [Test]
    public void LoadState_RaisesRefreshEvents_AndIgnoresNull()
    {
        var quest = NewQuest(Step(new FakeObjective()));
        int progress = 0, started = 0;
        quest.OnProgressionChanged += () => progress++;
        quest.OnStarted += () => started++;

        Assert.DoesNotThrow(() => quest.LoadState(null));
        Assert.AreEqual(0, progress);

        quest.LoadState(new QuestState { id = "q", active = true, step = 0, objectives = new[] { 0 } });
        Assert.AreEqual(1, progress);
        Assert.AreEqual(1, started);
    }

    [Test]
    public void LoadState_ObjectiveCountMismatch_KeepsTheProgress()
    {
        var a = new FakeObjective(3);
        var b = new FakeObjective(3);
        var quest = NewQuest(Step(a, b));

        // The quest data changed since the save: 1 saved objective, 2 now.
        UnityEngine.TestTools.LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex(".*"));
        quest.LoadState(new QuestState { id = "q", active = false, step = 0, objectives = new[] { 2 } });

        Assert.AreEqual(0, a.CurrentProgression);
        Assert.AreEqual(0, b.CurrentProgression);
    }

    [Test]
    public void QuestsState_HasASchemaVersion()
    {
        Assert.AreEqual(2, new QuestsState().schemaVersion);
        Assert.AreEqual(1, new ProgressionState().schemaVersion);
    }

    // ---- Text and rewards

    private class FakeRewardSO : RewardSO
    {
        public override void Grant() { }
    }

    private static T NewReward<T>(int amount, string format = null) where T : RewardSO
    {
        var so = ScriptableObject.CreateInstance<T>();
        var ser = new SerializedObject(so);
        ser.FindProperty("amount").intValue = amount;
        if (format != null)
            ser.FindProperty("amountFormat").stringValue = format;
        ser.ApplyModifiedPropertiesWithoutUndo();
        return so;
    }

    [Test]
    public void ProgressionText_WithoutATranslation_ReturnsTheText()
    {
        Assert.AreEqual("__no_such_term__", ProgressionText.Localize("__no_such_term__"));
        Assert.AreEqual("Niveau 3", ProgressionText.Format("Niveau {0}", 3));
        Assert.IsNull(ProgressionText.Localize(null));
    }

    [Test]
    public void RewardLabel_UsesTheDefaultFormatOfTheType_OrTheOneOfTheAsset()
    {
        Assert.AreEqual("x5", NewReward<FakeRewardSO>(5).AmountLabel);
        Assert.AreEqual("5 pts", NewReward<FakeRewardSO>(5, "{0} pts").AmountLabel);
        Assert.AreEqual("50 XP", NewReward<XpRewardSO>(50).AmountLabel);
    }

    // ---- ScriptableObject validation

    private static QuestStepDataSO NewStepSO(params ObjectiveDataSO[] objectives)
    {
        var so = ScriptableObject.CreateInstance<QuestStepDataSO>();
        var ser = new SerializedObject(so);
        var list = ser.FindProperty("objectives");
        list.arraySize = objectives.Length;
        for (int i = 0; i < objectives.Length; i++)
            list.GetArrayElementAtIndex(i).objectReferenceValue = objectives[i];
        ser.ApplyModifiedPropertiesWithoutUndo();
        return so;
    }

    private static QuestDataSO NewQuestSO(string id, params QuestStepDataSO[] steps)
    {
        var so = ScriptableObject.CreateInstance<QuestDataSO>();
        var ser = new SerializedObject(so);
        ser.FindProperty("id").stringValue = id;
        var list = ser.FindProperty("steps");
        list.arraySize = steps.Length;
        for (int i = 0; i < steps.Length; i++)
            list.GetArrayElementAtIndex(i).objectReferenceValue = steps[i];
        ser.ApplyModifiedPropertiesWithoutUndo();
        return so;
    }

    [Test]
    public void QuestData_Valid_WhenIdAndStepsAreSet()
    {
        var objective = ScriptableObject.CreateInstance<FakeObjectiveSO>();
        var quest = NewQuestSO("q1", NewStepSO(objective));
        Assert.IsTrue(quest.IsValid(out string error), error);
    }

    [Test]
    public void QuestData_CompletionMessage_ReachesTheRuntimeQuest()
    {
        var quest = NewQuestSO("q1", NewStepSO(ScriptableObject.CreateInstance<FakeObjectiveSO>()));
        Assert.IsTrue(string.IsNullOrEmpty(quest.CreateRuntimeQuest().completionMessage));

        var ser = new SerializedObject(quest);
        ser.FindProperty("completionMessage").stringValue = "quest_done_next";
        ser.ApplyModifiedPropertiesWithoutUndo();
        Assert.AreEqual("quest_done_next", quest.CreateRuntimeQuest().completionMessage);
    }

    [Test]
    public void QuestData_Invalid_WithoutId()
    {
        var objective = ScriptableObject.CreateInstance<FakeObjectiveSO>();
        var quest = NewQuestSO("  ", NewStepSO(objective));
        Assert.IsFalse(quest.IsValid(out string error));
        StringAssert.Contains("id", error);
    }

    [Test]
    public void QuestData_Invalid_WithoutStep()
    {
        Assert.IsFalse(NewQuestSO("q1").IsValid(out _));
    }

    [Test]
    public void QuestData_Invalid_WithEmptyStepSlot()
    {
        Assert.IsFalse(NewQuestSO("q1", (QuestStepDataSO)null).IsValid(out _));
    }

    [Test]
    public void QuestData_Invalid_WhenAStepHasNoObjective()
    {
        var quest = NewQuestSO("q1", NewStepSO());
        Assert.IsFalse(quest.IsValid(out string error));
        StringAssert.Contains("no objective", error);
    }

    [Test]
    public void QuestData_Invalid_WhenAStepHasAnEmptyObjectiveSlot()
    {
        var quest = NewQuestSO("q1", NewStepSO((ObjectiveDataSO)null));
        Assert.IsFalse(quest.IsValid(out _));
    }
}
