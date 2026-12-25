using TMPro;
using UnityEngine;

namespace MyUnityPackage.ProgressionSystem
{
    /// <summary>One level cell of the <see cref="LevelTrackUI"/>: level number, rewards and state (locked / claimable / claimed).</summary>
    public class LevelNodeUI : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI levelText;
        [SerializeField] private GameObject rewardTemplate;
        [SerializeField] private Transform rewardsContainer;
        [SerializeField] private GameObject lockedState;
        [Tooltip("Object containing the Claim button, shown when the rewards can be claimed.")]
        [SerializeField] private GameObject claimableState;
        [SerializeField] private GameObject claimedState;
        [SerializeField] private UnityEngine.UI.Button claimButton;

        private LevelManager _manager;
        private int _level;

        public void Setup(LevelManager manager, int level)
        {
            _manager = manager;
            _level = level;
            levelText.text = level.ToString();
            RefreshTexts();
            if (claimButton != null)
            {
                claimButton.onClick.RemoveAllListeners();
                claimButton.onClick.AddListener(() => _manager.Claim(_level));
            }
            Refresh();
        }

        /// <summary>Fills the rewards again (language change).</summary>
        public void RefreshTexts()
        {
            RewardItemUI.Populate(rewardTemplate, rewardsContainer, _manager.GetRewards(_level));
        }

        public void Refresh()
        {
            bool reached = _level <= _manager.Level;
            bool claimable = _manager.ClaimMode == RewardClaimMode.Claim && _manager.IsClaimable(_level);
            bool claimed = reached && !claimable && _manager.IsClaimed(_level);

            if (lockedState != null) lockedState.SetActive(!reached);
            if (claimableState != null) claimableState.SetActive(claimable);
            if (claimedState != null) claimedState.SetActive(claimed);
        }
    }
}
