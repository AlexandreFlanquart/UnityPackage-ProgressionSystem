using MyUnityPackage.Toolkit;
using UnityEngine;

namespace MyUnityPackage.ProgressionSystem
{
    /// <summary>Reward that gives XP to the <see cref="LevelManager"/> (amount = XP).</summary>
    [CreateAssetMenu(fileName = "XpRewardSO", menuName = "ScriptableObjects/Progression/XpRewardSO")]
    public class XpRewardSO : RewardSO
    {
        protected override string DefaultAmountFormat => "{0} XP";

        public override void Grant()
        {
            var levelManager = ServiceLocator.GetService<LevelManager>();
            if (levelManager == null)
            {
                MUPLogger.Error("XpRewardSO : no LevelManager in the scene, XP not granted");
                return;
            }

            levelManager.AddXp(Amount);
        }
    }
}
