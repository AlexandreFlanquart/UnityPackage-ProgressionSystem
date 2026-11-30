using UnityEngine;

namespace MyUnityPackage.ProgressionSystem
{
    /// <summary>
    /// Base class of every reward (level reward, quest reward). Derive it in your game to add
    /// your own reward types (currency, item, skin...) and implement <see cref="Grant"/>.
    /// </summary>
    public abstract class RewardSO : ScriptableObject
    {
        [Tooltip("Name displayed in the UI.")]
        [SerializeField] private string displayName;
        [Tooltip("Icon displayed in the UI.")]
        [SerializeField] private Sprite icon;
        [Tooltip("Quantity given to the player.")]
        [SerializeField, Min(1)] private int amount = 1;

        [Tooltip("Format of the amount label, {0} = amount. Empty = the default of the reward type.")]
        [SerializeField] private string amountFormat;

        public string DisplayName => ProgressionText.Localize(displayName);
        public Sprite Icon => icon;
        public int Amount => amount;

        /// <summary>Format used when the amount format field is empty. Override it in a reward type.</summary>
        protected virtual string DefaultAmountFormat => "x{0}";

        /// <summary>Text shown next to the icon (e.g. "x50").</summary>
        public string AmountLabel => ProgressionText.Format(string.IsNullOrEmpty(amountFormat) ? DefaultAmountFormat : amountFormat, amount);

        /// <summary>Gives the reward to the player.</summary>
        public abstract void Grant();
    }
}
