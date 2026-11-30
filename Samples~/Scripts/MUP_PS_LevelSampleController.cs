using MyUnityPackage.ProgressionSystem;
using MyUnityPackage.Toolkit;
using TMPro;
using UnityEngine;

/// <summary>HUD and buttons of the level sample: add XP, switch Auto/Claim, reset, coin and kill counters.</summary>
public class MUP_PS_LevelSampleController : MonoBehaviour
{
    [SerializeField] private MUP_PS_Wallet wallet;
    [SerializeField] private TextMeshProUGUI coinsText;
    [SerializeField] private TextMeshProUGUI modeText;
    [Tooltip("Shows the monsters killed (same event as the kill quest objective).")]
    [SerializeField] private TextMeshProUGUI killsText;

    private LevelManager _levels;
    private int _kills;

    private void Start()
    {
        _levels = ServiceLocator.GetService<LevelManager>();
        wallet.OnChanged += RefreshCoins;
        _levels.OnStateLoaded += RefreshMode;
        Monster.OnAnyKill += OnKill;
        RefreshCoins(wallet.Coins);
        RefreshMode();
        RefreshKills();
    }

    private void OnDestroy()
    {
        if (wallet != null)
            wallet.OnChanged -= RefreshCoins;
        if (_levels != null)
            _levels.OnStateLoaded -= RefreshMode;
        Monster.OnAnyKill -= OnKill;
    }

    public void AddXp(int amount) => _levels.AddXp(amount);

    public void ToggleMode()
    {
        _levels.SetClaimMode(_levels.ClaimMode == RewardClaimMode.Auto ? RewardClaimMode.Claim : RewardClaimMode.Auto);
    }

    public void ResetAll()
    {
        wallet.Clear();
        _kills = 0;
        RefreshKills();
        _levels.ResetProgress();
    }

    private void OnKill()
    {
        _kills++;
        RefreshKills();
    }

    private void RefreshCoins(int coins) => coinsText.text = "Pièces : " + coins;
    private void RefreshMode() => modeText.text = "Mode : " + (_levels.ClaimMode == RewardClaimMode.Auto ? "Auto" : "Manuel");
    private void RefreshKills() => killsText.text = "Monstres tués : " + _kills;
}
