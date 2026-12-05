using System;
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
        [Tooltip("A fill never lasts less than this, so that a small gain stays visible.")]
        [SerializeField, Min(0f)] private float minFillDuration = 0.6f;
        [Tooltip("Pause before the bar starts rising.")]
        [SerializeField, Min(0f)] private float startDelay = 0.3f;

        [Header("Feedback (optional)")]
        [Tooltip("Scaled up and back when the bar finishes rising and at each level crossed.")]
        [SerializeField] private RectTransform pulseTarget;
        [SerializeField, Min(0f)] private float pulseScale = 0.12f;
        [SerializeField, Min(0.05f)] private float pulseDuration = 0.3f;
        [Tooltip("Played when the bar starts rising.")]
        [SerializeField] private SoundSO gainSound;

        private LevelManager _manager;
        private int _displayedLevel;
        private Coroutine _animation;
        private int _displayedXp;

        /// <summary>
        /// Set by the game: while it returns true something hides the bar (popup, full screen menu...) and
        /// the animation waits, so the player sees it rise.
        /// </summary>
        public Func<bool> IsCovered { get; set; }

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

        private void OnEnable()
        {
            // A gain whose animation was cut by a disable is played now.
            if (_manager != null && animateFill && _manager.TotalXp != _displayedXp)
                _animation = StartCoroutine(Animate());
        }

        private void OnDisable()
        {
            StopAnimation();
        }

        private void OnDestroy()
        {
            if (_manager == null)
                return;
            _manager.OnXpChanged -= OnXpChanged;
            _manager.OnStateLoaded -= Refresh;
            _manager.OnPendingClaimsChanged -= RefreshClaimBadge;
        }

        /// <summary>Shows the current level without animation (also after a language change).</summary>
        public void Refresh()
        {
            if (_manager == null)
                return;
            StopAnimation();
            _displayedLevel = _manager.Level;
            _displayedXp = _manager.TotalXp;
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
            // Checked again after the delay: a screen may open right after the XP is given.
            do
            {
                yield return null;
                while (IsCovered != null && IsCovered())
                    yield return null;
                yield return new WaitForSecondsRealtime(startDelay);
            }
            while (IsCovered != null && IsCovered());

            if (gainSound != null && _manager.TotalXp > _displayedXp)
                gainSound.PlayUI();

            // Fill up to the end of each level crossed, then restart from 0.
            while (_displayedLevel < _manager.Level)
            {
                yield return FillTo(1f);
                _displayedLevel++;
                SetFill(0f);
                SetLevelText();
                yield return Pulse();
            }

            yield return FillTo(_manager.Progress01);
            _displayedXp = _manager.TotalXp;
            SetXpText();
            yield return Pulse();
            _animation = null;
        }

        private IEnumerator FillTo(float target)
        {
            float from = fill.fillAmount;
            if (Mathf.Approximately(from, target))
                yield break;

            float duration = Mathf.Max(minFillDuration, Mathf.Abs(target - from) / fillSpeed);
            for (float t = Time.unscaledDeltaTime; t < duration; t += Time.unscaledDeltaTime)
            {
                SetFill(Mathf.SmoothStep(from, target, t / duration));
                yield return null;
            }
            SetFill(target);
        }

        private IEnumerator Pulse()
        {
            if (pulseTarget == null)
                yield break;

            for (float t = 0f; t < pulseDuration; t += Time.unscaledDeltaTime)
            {
                pulseTarget.localScale = Vector3.one * (1f + pulseScale * Mathf.Sin(Mathf.PI * t / pulseDuration));
                yield return null;
            }
            pulseTarget.localScale = Vector3.one;
        }

        private void StopAnimation()
        {
            if (_animation != null)
                StopCoroutine(_animation);
            _animation = null;
            if (pulseTarget != null)
                pulseTarget.localScale = Vector3.one;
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
