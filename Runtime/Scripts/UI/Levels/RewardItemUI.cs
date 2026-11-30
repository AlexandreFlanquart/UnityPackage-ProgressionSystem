using TMPro;
using UnityEngine;

namespace MyUnityPackage.ProgressionSystem
{
    /// <summary>Displays one <see cref="RewardSO"/> (icon, amount, optional name).</summary>
    public class RewardItemUI : MonoBehaviour
    {
        [SerializeField] private UnityEngine.UI.Image icon;
        [SerializeField] private TextMeshProUGUI amountText;
        [Tooltip("Optional.")]
        [SerializeField] private TextMeshProUGUI nameText;

        public void Setup(RewardSO reward)
        {
            if (icon != null)
            {
                icon.sprite = reward.Icon;
                icon.enabled = reward.Icon != null;
            }
            if (amountText != null)
                amountText.text = reward.AmountLabel;
            if (nameText != null)
                nameText.text = reward.DisplayName;
        }

        /// <summary>Instantiates one item per reward in <paramref name="container"/> (template is left untouched, inactive).</summary>
        public static void Populate(GameObject template, Transform container, System.Collections.Generic.IReadOnlyList<RewardSO> rewards)
        {
            for (int i = container.childCount - 1; i >= 0; i--)
            {
                var child = container.GetChild(i).gameObject;
                if (child != template)
                    Destroy(child);
            }

            template.SetActive(false);
            foreach (var reward in rewards)
            {
                if (reward == null)
                    continue;
                var item = Instantiate(template, container);
                item.SetActive(true);
                item.GetComponent<RewardItemUI>().Setup(reward);
            }
        }
    }
}
