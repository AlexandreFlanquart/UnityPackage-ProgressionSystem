using MyUnityPackage.ProgressionSystem;
using NUnit.Framework;

public class LevelProgressionTests
{
    // Level 1 -> 2 needs 100 XP, 2 -> 3 needs 200 XP, 3 -> 4 needs 300 XP (max level 4).
    private static LevelProgression Create() => new LevelProgression(new[] { 100, 200, 300 });

    [Test]
    public void StartsAtLevelOne()
    {
        var p = Create();
        Assert.AreEqual(1, p.Level);
        Assert.AreEqual(0, p.XpInLevel);
        Assert.AreEqual(4, p.MaxLevel);
        Assert.AreEqual(100, p.XpToNextLevel);
    }

    [Test]
    public void GetXpToNextLevel_IsZeroFromTheMaxLevel()
    {
        var p = Create();
        Assert.AreEqual(100, p.GetXpToNextLevel(1));
        Assert.AreEqual(300, p.GetXpToNextLevel(3));
        Assert.AreEqual(0, p.GetXpToNextLevel(4));
    }

    [Test]
    public void AddXp_BelowThreshold_KeepsLevel()
    {
        var p = Create();
        var reached = p.AddXp(40);
        Assert.IsEmpty(reached);
        Assert.AreEqual(1, p.Level);
        Assert.AreEqual(40, p.XpInLevel);
        Assert.AreEqual(0.4f, p.Progress01, 0.0001f);
    }

    [Test]
    public void AddXp_ExactThreshold_LevelsUpAndResetsXp()
    {
        var p = Create();
        var reached = p.AddXp(100);
        CollectionAssert.AreEqual(new[] { 2 }, reached);
        Assert.AreEqual(2, p.Level);
        Assert.AreEqual(0, p.XpInLevel);
    }

    [Test]
    public void AddXp_CrossesSeveralLevelsAtOnce()
    {
        var p = Create();
        var reached = p.AddXp(350); // 100 + 200 + 50
        CollectionAssert.AreEqual(new[] { 2, 3 }, reached);
        Assert.AreEqual(3, p.Level);
        Assert.AreEqual(50, p.XpInLevel);
        Assert.AreEqual(350, p.TotalXp);
    }

    [Test]
    public void AddXp_AtMaxLevel_KeepsTheXp()
    {
        var p = Create();
        p.AddXp(10000);
        Assert.IsTrue(p.IsMaxLevel);
        Assert.AreEqual(4, p.Level);
        Assert.AreEqual(10000, p.TotalXp);
        Assert.AreEqual(1f, p.Progress01);
        Assert.IsEmpty(p.AddXp(50));
        Assert.AreEqual(10050, p.TotalXp);
    }

    [Test]
    public void LockedLevel_KeepsXpAndIsReachedOnRefresh()
    {
        bool unlocked = false;
        var p = Create();
        p.CanReach = level => level < 3 || unlocked;

        CollectionAssert.AreEqual(new[] { 2 }, p.AddXp(700));
        Assert.AreEqual(2, p.Level);
        Assert.AreEqual(700, p.TotalXp);
        Assert.AreEqual(1f, p.Progress01, "a locked level leaves the gauge full");

        unlocked = true;
        CollectionAssert.AreEqual(new[] { 3, 4 }, p.Refresh());
        Assert.IsTrue(p.IsMaxLevel);
    }

    [Test]
    public void LockedLevel_StaysLockedAfterReload()
    {
        var p = Create();
        p.CanReach = level => level < 3;
        p.LoadState(new ProgressionState { totalXp = 700 });
        Assert.AreEqual(2, p.Level);
        Assert.AreEqual(700, p.GetState().totalXp);
    }

    [TestCase(0)]
    [TestCase(-5)]
    public void AddXp_NonPositive_IsIgnored(int amount)
    {
        var p = Create();
        Assert.IsEmpty(p.AddXp(amount));
        Assert.AreEqual(0, p.TotalXp);
    }

    [Test]
    public void XpTableValuesBelowOne_AreRaisedToOne()
    {
        var p = new LevelProgression(new[] { 0, -3 });
        var reached = p.AddXp(2);
        CollectionAssert.AreEqual(new[] { 2, 3 }, reached);
    }

    [Test]
    public void MarkClaimed_OnlyReachedAndOnlyOnce()
    {
        var p = Create();
        Assert.IsFalse(p.MarkClaimed(2), "level 2 is not reached");
        p.AddXp(100);
        Assert.IsTrue(p.MarkClaimed(2));
        Assert.IsFalse(p.MarkClaimed(2), "already claimed");
        Assert.IsTrue(p.IsClaimed(2));
    }

    [Test]
    public void State_RoundTrip()
    {
        var p = Create();
        p.AddXp(350);
        p.MarkClaimed(2);
        var state = p.GetState();

        var restored = Create();
        restored.LoadState(state);
        Assert.AreEqual(p.Level, restored.Level);
        Assert.AreEqual(p.XpInLevel, restored.XpInLevel);
        Assert.AreEqual(p.TotalXp, restored.TotalXp);
        Assert.IsTrue(restored.IsClaimed(2));
        Assert.IsFalse(restored.IsClaimed(3));
    }

    [Test]
    public void LoadState_Null_ResetsToLevelOne()
    {
        var p = Create();
        p.AddXp(350);
        p.MarkClaimed(2);
        p.LoadState(null);
        Assert.AreEqual(1, p.Level);
        Assert.AreEqual(0, p.TotalXp);
        Assert.IsFalse(p.IsClaimed(2));
    }

    [Test]
    public void LoadState_KeepsClaimedLevelsNotReached()
    {
        var p = Create();
        p.LoadState(new ProgressionState { totalXp = 100, claimedLevels = new[] { 2, 4 } });
        Assert.IsTrue(p.IsClaimed(2));
        Assert.IsTrue(p.IsClaimed(4), "its rewards must not be granted again once it is reached");
        CollectionAssert.AreEqual(new[] { 2, 4 }, p.GetState().claimedLevels);
    }
}
