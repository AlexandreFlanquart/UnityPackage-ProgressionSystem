using System;
using System.Collections;
using MyUnityPackage.Toolkit;
using TMPro;
using UnityEngine;

namespace MyUnityPackage.ProgressionSystem
{
    /// <summary>
    /// XP bar: fill (Image type Filled), level text and XP text. Animates across level ups.
    /// A gain is played only while the player can see it: the screen holding the bar (the <see cref="CanvasHelper"/>
    /// of a parent <see cref="UI_Base"/>) is shown and the level-up popup is closed. Otherwise it waits for the
    /// screen's <see cref="CanvasHelper.Shown"/> or the popup's <see cref="UI_LevelUpPopup.Closed"/>: no polling.
    /// </summary>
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

        [Header("Visibility (optional)")]
        [Tooltip("Level-up popup of the scene: the bar waits until it is closed before rising, so the level is announced first. " +
                 "Empty: the bar does not wait for it.")]
        [SerializeField] private UI_LevelUpPopup levelUpPopup;

        [Header("Feedback (optional)")]
        [Tooltip("Scaled up and back when the bar finishes rising and at each level crossed.")]
        [SerializeField] private RectTransform pulseTarget;
        [SerializeField, Min(0f)] private float pulseScale = 0.12f;
        [SerializeField, Min(0.05f)] private float pulseDuration = 0.3f;
        [Tooltip("Played when the bar starts rising.")]
        [SerializeField] private SoundSO gainSound;

        private LevelManager _manager;
        private CanvasHelper _screen;
        private int _displayedLevel;
        private Coroutine _animation;
        private int _displayedXp;
        private bool _pending;

        /// <summary>Raised when the bar has finished showing a gain (filled, levels crossed, pulse done).</summary>
        public event Action AnimationFinished;

        /// <summary>True while a gain is being shown or waits to be shown (screen hidden, popup open).</summary>
        public bool IsAnimating => _animation != null || _pending;

        /// <summary>
        /// Legacy: set by the game to hold the animation while it returns true (polled). Prefer putting the bar under a
        /// <see cref="UI_Base"/> screen and setting <see cref="levelUpPopup"/>: the bar then waits on their events.
        /// </summary>
        [Obsolete("Put the bar under a UI_Base screen and set Level Up Popup: the bar waits on their events instead.")]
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

            _screen = GetComponentInParent<CanvasHelper>(true);
            if (_screen != null)
            {
                _screen.Shown += PlayPending;
                _screen.Hidden += OnScreenHidden;
            }
            if (levelUpPopup != null)
                levelUpPopup.Closed += PlayPending;

            Refresh();
        }

        private void OnEnable()
        {
            // A gain whose animation was cut by a disable is played now.
            if (_manager != null && animateFill && _manager.TotalXp != _displayedXp)
            {
                _pending = true;
                PlayPending();
            }
        }

        private void OnDisable()
        {
            StopAnimation();
        }

        private void OnDestroy()
        {
            if (_screen != null)
            {
                _screen.Shown -= PlayPending;
                _screen.Hidden -= OnScreenHidden;
            }
            if (levelUpPopup != null)
                levelUpPopup.Closed -= PlayPending;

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
            _pending = false;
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
            _pending = true;
            PlayPending();
        }

        // Starts the waiting gain if the player can see the bar; otherwise the next Shown / Closed retries.
        private void PlayPending()
        {
            if (!_pending || _animation != null || !isActiveAndEnabled || !CanBeSeen())
                return;

            _animation = StartCoroutine(Animate());
        }

        // Hidden while rising: stop where it is and finish once the screen is shown again.
        private void OnScreenHidden()
        {
            if (_animation == null)
                return;
            StopAnimation();
            _pending = true;
        }

#pragma warning disable CS0618 // IsCovered is kept for the games that still set it.
        private bool CanBeSeen() =>
            (_screen == null || _screen.IsVisible)
            && (levelUpPopup == null || !levelUpPopup.IsVisible)
            && (IsCovered == null || !IsCovered());

        private IEnumerator Animate()
        {
            // Legacy path: the game's predicate is polled until nothing hides the bar.
            if (IsCovered != null)
            {
                do
                {
                    yield return null;
                    while (IsCovered()) yield return null;
                    yield return new WaitForSecondsRealtime(startDelay);
                }
                while (IsCovered());
            }
            else
            {
                yield return new WaitForSecondsRealtime(startDelay);
                // A screen may have opened right after the XP was given: wait for its events again.
                if (!CanBeSeen())
                {
                    _animation = null;
                    yield break;
                }
            }
#pragma warning restore CS0618

            _pending = false;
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
            AnimationFinished?.Invoke();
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
