using MyUnityPackage.ProgressionSystem;
using MyUnityPackage.Toolkit;
using UnityEngine;

/// <summary>Example of a game-specific reward: gives coins to the sample wallet.</summary>
[CreateAssetMenu(fileName = "CoinRewardSO", menuName = "ScriptableObjects/Progression/CoinRewardSO")]
public class MUP_PS_CoinRewardSO : RewardSO
{
    public override void Grant()
    {
        var wallet = ServiceLocator.GetService<MUP_PS_Wallet>();
        if (wallet == null)
        {
            MUPLogger.Error("CoinRewardSO : no wallet in the scene, coins not granted");
            return;
        }

        wallet.Add(Amount);
    }
}
