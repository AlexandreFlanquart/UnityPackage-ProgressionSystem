using System.Collections;
using MyUnityPackage.Toolkit;
using TMPro;
using UnityEngine;

namespace MyUnityPackage.ProgressionSystem
{
    /// <summary>XP bar: fill (Image type Filled), level text and XP text. Animates across level ups.</summary>
    public class LevelBarUI : MonoBehaviour
    {
        [SerializeField] private UnityEngine.UI.Image fill;
        [SerializeField] private TextMeshProUGUI levelText;
        [SerializeField] private TextMeshProUGUI xpText;
        [Tooltip("Format of the level text. {0} = level.")]
        [SerializeField] private string levelFormat = "Niv. {0}";
        [Tooltip("Text shown instead of the XP at max level.")]
        [SerializeField] private string maxText = "MAX";
        [Header("Rewards to claim (optional)")]
        [Tooltip("Badge shown while at least one level has rewards waiting to be claimed.")]
        [SerializeField] private GameObject claimBadge;
        [SerializeField] private TextMeshProUGUI claimBadgeText;

        [SerializeField] private bool animateFill = true;
        [Tooltip("Fill units per second (1 = a full bar per second).")]
        [SerializeField, Min(0.1f)] private float fillSpeed = 1.5f;

        private LevelManager _manager;
        private int _displayedLevel;
        private Coroutine _animation;

        private void Start()
        {
            _manager = ServiceLocator.GetService<LevelManager>();
            if (_manager == null)
            {
                MUPLogger.Error("LevelBarUI : no LevelManager in the scene", this);
                return;
            }

            _manager.OnXpChanged += OnXpChanged;
            _manager.OnStateLoaded += Refresh;
            _manager.OnPendingClaimsChanged += RefreshClaimBadge;
            Refresh();
        }

        private void OnDestroy()
        {
            if (_manager == null)
                return;
            _manager.OnXpChanged -= OnXpChanged;
            _manager.OnStateLoaded -= Refresh;
            _manager.OnPendingClaimsChanged -= RefreshClaimBadge;
        }

        private void Refresh()
        {
            StopAnimation();
            _displayedLevel = _manager.Level;
            SetFill(_manager.Progress01);
            SetTexts();
            RefreshClaimBadge(_manager.PendingClaimCount);
        }

        private void RefreshClaimBadge(int pending)
        {
            if (claimBadge != null)
                claimBadge.SetActive(pending > 0);
            if (claimBadgeText != null)
                claimBadgeText.text = pending.ToString();
        }

        private void OnXpChanged(int xpInLevel, int xpToNext)
        {
            if (!animateFill || !isActiveAndEnabled)
            {
                Refresh();
                return;
            }

            StopAnimation();
            _animation = StartCoroutine(Animate());
        }

        private IEnumerator Animate()
        {
            // Fill up to the end of each level crossed, then restart from 0.
            while (_displayedLevel < _manager.Level)
            {
                yield return FillTo(1f);
                _displayedLevel++;
                SetFill(0f);
                SetLevelText();
            }

            yield return FillTo(_manager.Progress01);
            SetXpText();
            _animation = null;
        }

        private IEnumerator FillTo(float target)
        {
            while (!Mathf.Approximately(fill.fillAmount, target))
            {
                SetFill(Mathf.MoveTowards(fill.fillAmount, target, fillSpeed * Time.unscaledDeltaTime));
                yield return null;
            }
        }

        private void StopAnimation()
        {
            if (_animation != null)
                StopCoroutine(_animation);
            _animation = null;
        }

        private void SetFill(float value)
        {
            fill.fillAmount = value;
        }

        private void SetTexts()
        {
            SetLevelText();
            SetXpText();
        }

        private void SetLevelText()
        {
            if (levelText != null)
                levelText.text = ProgressionText.Format(levelFormat, _displayedLevel);
        }

        private void SetXpText()
        {
            if (xpText != null)
                xpText.text = _manager.IsMaxLevel ? ProgressionText.Localize(maxText) : _manager.XpInLevel + " / " + _manager.XpToNextLevel;
        }
    }
}
