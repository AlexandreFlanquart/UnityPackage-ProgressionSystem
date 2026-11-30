using System;
using MyUnityPackage.Toolkit;
using UnityEngine;

/// <summary>
/// Sample game currency: filled by <see cref="MUP_PS_CoinRewardSO"/> rewards and by picked-up coins
/// (<see cref="Coin"/>, the same event the coin quest objective listens to).
/// </summary>
public class MUP_PS_Wallet : MonoBehaviour
{
    [Tooltip("Coins added to the wallet for each coin picked up.")]
    [SerializeField, Min(1)] private int coinsPerPickup = 1;

    public int Coins { get; private set; }
    public event Action<int> OnChanged;

    private void Awake()
    {
        ServiceLocator.AddService<MUP_PS_Wallet>(gameObject);
    }

    private void OnEnable()
    {
        Coin.OnAnyCoinsclaim += OnCoinPickedUp;
    }

    private void OnDisable()
    {
        Coin.OnAnyCoinsclaim -= OnCoinPickedUp;
    }

    private void OnDestroy()
    {
        ServiceLocator.RemoveService<MUP_PS_Wallet>(this);
    }

    private void OnCoinPickedUp() => Add(coinsPerPickup);

    public void Add(int amount)
    {
        Coins += amount;
        OnChanged?.Invoke(Coins);
    }

    public void Clear()
    {
        Coins = 0;
        OnChanged?.Invoke(Coins);
    }
}
