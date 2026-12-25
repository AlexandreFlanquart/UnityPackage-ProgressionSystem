using System;
using System.Collections.Generic;
using System.Reflection;
using MyUnityPackage.ProgressionSystem;
using MyUnityPackage.Toolkit;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>
/// <see cref="QuestManager"/> and <see cref="LevelManager"/> without any screen. EditMode never sends the Unity
/// messages (Awake, Start, OnDestroy): the tests send them.
/// </summary>
public class ManagerTests
{
    // Stands for a static game event, which outlives the scene.
    private static event Action GameEvent;

    private class EventObjective : ObjectiveBase
    {
        private readonly bool _alreadyDone;

        public EventObjective(int max, bool alreadyDone) : base("title", "description", max) => _alreadyDone = alreadyDone;

        public override void Start()
        {
            GameEvent += OnProgressChanged;
            if (_alreadyDone)
                SetProgress(MaxProgression);
        }

        public override void Stop() => GameEvent -= OnProgressChanged;
    }

    private class EventObjectiveSO : ObjectiveDataSO
    {
        public int max = 1;
        public bool alreadyDone;

        public override IQuestObjective CreateRuntimeObjective() => new EventObjective(max, alreadyDone);
    }

    private class CountedRewardSO : RewardSO
    {
        public int Grants { get; private set; }
        public override void Grant() => Grants++;
    }

    private readonly List<Object> _created = new List<Object>();
    private CountedRewardSO _reward;

    [SetUp]
    public void SetUp()
    {
        GameEvent = null;
        ServiceLocator.Clear();
        _reward = NewSO<CountedRewardSO>();
    }

    [TearDown]
    public void TearDown()
    {
        GameEvent = null;
        foreach (var created in _created)
        {
            if (created != null)
                Object.DestroyImmediate(created);
        }
        _created.Clear();
        ServiceLocator.Clear();
    }

    private T NewSO<T>() where T : ScriptableObject
    {
        var so = ScriptableObject.CreateInstance<T>();
        _created.Add(so);
        return so;
    }

    private static void Edit(Object target, Action<SerializedObject> edit)
    {
        var serialized = new SerializedObject(target);
        edit(serialized);
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetList(SerializedProperty list, params Object[] values)
    {
        list.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++)
            list.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
    }

    private static void Send(MonoBehaviour target, string message)
    {
        target.GetType().GetMethod(message, BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(target, null);
    }

    private static void Destroy(MonoBehaviour manager)
    {
        Send(manager, "OnDestroy");
        Object.DestroyImmediate(manager.gameObject);
    }

    // ---- Quests

    private QuestDataSO NewQuest(string id, int max = 1, bool alreadyDone = false)
    {
        var objective = NewSO<EventObjectiveSO>();
        objective.max = max;
        objective.alreadyDone = alreadyDone;
        var step = NewSO<QuestStepDataSO>();
        Edit(step, so => SetList(so.FindProperty("objectives"), objective));
        var quest = NewSO<QuestDataSO>();
        Edit(quest, so =>
        {
            so.FindProperty("id").stringValue = id;
            SetList(so.FindProperty("steps"), step);
            SetList(so.FindProperty("rewards"), _reward);
        });
        return quest;
    }

    private QuestManager NewQuestManager(params QuestDataSO[] quests)
    {
        var manager = new GameObject("QuestManager").AddComponent<QuestManager>();
        _created.Add(manager.gameObject);
        Edit(manager, so => SetList(so.FindProperty("quests"), quests));
        Send(manager, "Awake");
        manager.Init();
        return manager;
    }

    private static QuestState State(string id, bool active) =>
        new QuestState { id = id, active = active, step = 0, objectives = new[] { 0 } };

    [Test]
    public void Init_WithoutJournal_LoadsTheQuests()
    {
        var manager = NewQuestManager(NewQuest("q1"), NewQuest("q2"));

        Assert.AreEqual(2, manager.GetState().quests.Length);
    }

    [Test]
    public void CompletedQuest_WithoutCard_IsNoLongerTracked()
    {
        var manager = NewQuestManager(NewQuest("q1"));
        manager.ActivateQuest("q1");
        manager.TrackQuest(manager.GetQuestDataByID("q1"));

        GameEvent?.Invoke();

        Assert.IsTrue(manager.GetQuestDataByID("q1").isCompleted);
        Assert.IsFalse(manager.GetQuestDataByID("q1").isTracked);
        Assert.IsTrue(string.IsNullOrEmpty(manager.GetState().trackedQuestId));
    }

    [Test]
    public void DestroyedManager_StopsItsQuests()
    {
        var data = NewQuest("q1");
        var manager = NewQuestManager(data);
        manager.ActivateQuest("q1");
        Destroy(manager);

        NewQuestManager(data).ActivateQuest("q1");
        GameEvent?.Invoke();

        Assert.AreEqual(1, _reward.Grants, "the quest of the previous scene must not grant its rewards too");
    }

    [Test]
    public void LoadState_QuestActivatedByAnotherOne_StaysActive()
    {
        var manager = NewQuestManager(NewQuest("q1", alreadyDone: true), NewQuest("q2"));
        manager.GetQuestDataByID("q1").OnCompleted += () =>
        {
            manager.ActivateQuest("q2");
            manager.TrackQuest(manager.GetQuestDataByID("q2"));
        };

        manager.LoadState(new QuestsState { quests = new[] { State("q1", true), State("q2", false) }, trackedQuestId = "q1" });

        Assert.IsTrue(manager.GetQuestDataByID("q1").isCompleted);
        Assert.IsTrue(manager.GetQuestDataByID("q2").isActive);
        Assert.AreEqual("q2", manager.GetState().trackedQuestId);
    }

    [Test]
    public void LoadStateAndReset_RaiseStateChangedOnce()
    {
        var manager = NewQuestManager(NewQuest("q1"), NewQuest("q2"), NewQuest("q3"));
        int raised = 0;
        manager.OnQuestStateChanged += () => raised++;

        manager.LoadState(new QuestsState { quests = new[] { State("q1", true), State("q2", true), State("q3", false) }, trackedQuestId = "q1" });
        Assert.AreEqual(1, raised);
        Assert.AreEqual("q1", manager.GetState().trackedQuestId);

        manager.ResetProgress();
        Assert.AreEqual(2, raised);
    }

    // ---- Levels: 100 XP per level, 3 levels, each with the counted reward.

    private LevelManager NewLevelManager(RewardClaimMode mode)
    {
        var data = NewSO<LevelProgressionSO>();
        Edit(data, so =>
        {
            var levels = so.FindProperty("levels");
            levels.arraySize = 3;
            for (int i = 0; i < levels.arraySize; i++)
            {
                levels.GetArrayElementAtIndex(i).FindPropertyRelative("xpRequired").intValue = 100;
                SetList(levels.GetArrayElementAtIndex(i).FindPropertyRelative("rewards"), _reward);
            }
        });

        var manager = new GameObject("LevelManager").AddComponent<LevelManager>();
        _created.Add(manager.gameObject);
        Edit(manager, so =>
        {
            so.FindProperty("progression").objectReferenceValue = data;
            so.FindProperty("claimMode").enumValueIndex = (int)mode;
        });
        return manager;
    }

    [Test]
    public void Level_IsReadableBeforeAwake_AndAStateLoadedThenIsKept()
    {
        var manager = NewLevelManager(RewardClaimMode.Claim);
        Assert.AreEqual(1, manager.Level);

        manager.LoadState(new ProgressionState { totalXp = 100 });
        Send(manager, "Awake");

        Assert.AreEqual(2, manager.Level);
    }

    [Test]
    public void ManagerOfTheNextScene_ReplacesTheOneBeingUnloaded()
    {
        var old = NewLevelManager(RewardClaimMode.Claim);
        Send(old, "Awake");
        var next = NewLevelManager(RewardClaimMode.Claim);
        Send(next, "Awake");

        Assert.AreSame(next, ServiceLocator.GetService<LevelManager>());
        Destroy(old);
        Assert.AreSame(next, ServiceLocator.GetService<LevelManager>());
        next.AddXp(100);
        Assert.AreEqual(2, next.Level);
    }

    [Test]
    public void AutoMode_GrantsLevelOneOnLoadStateOnly()
    {
        var manager = NewLevelManager(RewardClaimMode.Auto);
        Send(manager, "Awake");
        Send(manager, "Start");
        Assert.AreEqual(0, _reward.Grants, "a save may still be on its way");
        Assert.AreEqual(0, manager.PendingClaimCount);

        manager.LoadState(null);
        Assert.AreEqual(1, _reward.Grants, "new player");

        manager.ResetProgress();
        manager.LoadState(new ProgressionState { claimedLevels = new[] { 1 } });
        Assert.AreEqual(1, _reward.Grants, "account switch");
    }

    [Test]
    public void ClaimedLevel_LockedWhenLoaded_IsNotGrantedAgain()
    {
        bool unlocked = false;
        var manager = NewLevelManager(RewardClaimMode.Auto);
        Send(manager, "Awake");
        manager.SetLevelCondition(level => level < 3 || unlocked);
        manager.LoadState(new ProgressionState { totalXp = 200, claimedLevels = new[] { 1, 2, 3 } });
        Assert.AreEqual(2, manager.Level);

        unlocked = true;
        manager.RefreshLevel();

        Assert.AreEqual(3, manager.Level);
        Assert.AreEqual(0, _reward.Grants);
    }

    [Test]
    public void RefreshLevel_RaisesXpChangedOnlyWhenALevelIsReached()
    {
        bool unlocked = false;
        var manager = NewLevelManager(RewardClaimMode.Claim);
        Send(manager, "Awake");
        manager.SetLevelCondition(level => unlocked);
        manager.AddXp(100);
        int raised = 0;
        manager.OnXpChanged += (xp, max) => raised++;

        manager.RefreshLevel();
        Assert.AreEqual(0, raised);

        unlocked = true;
        manager.RefreshLevel();
        Assert.AreEqual(1, raised);
        Assert.AreEqual(2, manager.Level);
    }
}
