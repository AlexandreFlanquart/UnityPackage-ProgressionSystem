using System;
using System.Threading;
using MyUnityPackage.Toolkit;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

namespace MyUnityPackage.ProgressionSystem
{
    /// <summary>
    /// XP bar view: fill (Image type Filled), level text and XP text. <see cref="PlayFill"/> animates the bar from what it
    /// shows to the current progression, across the levels crossed.
    /// <para>Driven by an <see cref="XpGainPresenter"/> (Animate On Xp Change off), or standalone: it then animates by itself on each gain.</para>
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

        [Header("Fill")]
        [Tooltip("On: the bar animates by itself on each XP gain (standalone). Off: an XpGainPresenter calls PlayFill().")]
        [SerializeField] private bool animateOnXpChange = true;
        [Tooltip("Fill units per second (1 = a full bar per second).")]
        [SerializeField, Min(0.1f)] private float fillSpeed = 1.5f;
        [Tooltip("A fill never lasts less than this, so that a small gain stays visible.")]
        [SerializeField, Min(0f)] private float minFillDuration = 0.6f;

        [Header("Feedback (optional)")]
        [Tooltip("Scaled up and back when the bar finishes rising and at each level crossed.")]
        [SerializeField] private RectTransform pulseTarget;
        [Tooltip("Extra scale at the top of the pulse (0.12 = +12%).")]
        [SerializeField, Min(0f)] private float pulseScale = 0.12f;
        [Tooltip("Duration of one pulse, in seconds.")]
        [SerializeField, Min(0.05f)] private float pulseDuration = 0.3f;
        [Tooltip("Played when the bar starts rising.")]
        [SerializeField] private SoundSO gainSound;
        [Tooltip("Raised each time the bar fills up and crosses a level: hook an effect here (e.g. a light burst around the bar).")]
        [SerializeField] private UnityEvent onLevelCrossed;

        private LevelManager _manager;
        private int _displayedLevel;
        private int _displayedXp;
        private CancellationTokenSource _standaloneFill;

        /// <summary>True when the bar animates by itself on each gain (standalone).</summary>
        public bool AnimatesOnXpChange => animateOnXpChange;

        /// <summary>True when the bar shows less than the progression holds: XP, or a level unlocked without new XP.</summary>
        public bool IsBehind => _manager != null && (_displayedXp != _manager.TotalXp || _displayedLevel < _manager.Level);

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

        // A standalone fill cut by OnDisable does not go on: show the current progression.
        private void OnEnable()
        {
            if (animateOnXpChange)
                Refresh();
        }

        private void OnDisable() => StopStandaloneFill();

        private void OnDestroy()
        {
            StopStandaloneFill();
            if (_manager == null)
                return;
            _manager.OnXpChanged -= OnXpChanged;
            _manager.OnStateLoaded -= Refresh;
            _manager.OnPendingClaimsChanged -= RefreshClaimBadge;
        }

        /// <summary>Shows the current progression without animation (also after a language change).</summary>
        public void Refresh()
        {
            if (_manager == null)
                return;
            StopStandaloneFill();
            _displayedLevel = _manager.Level;
            _displayedXp = _manager.TotalXp;
            SetFill(_manager.Progress01);
            SetTexts();
            ResetPulse();
            RefreshClaimBadge(_manager.PendingClaimCount);
        }

        /// <summary>
        /// Fills the bar from what it shows to the current progression: up to the end of each level crossed, then to the
        /// current XP, with a pulse at each level and at the end. XP gained meanwhile is included. Cancelled, the bar stays
        /// where it is and the next call goes on from there.
        /// </summary>
        public async Awaitable PlayFill(CancellationToken cancellationToken = default)
        {
            if (!IsBehind)
                return;

            try
            {
                if (gainSound != null && _manager.TotalXp > _displayedXp)
                    gainSound.PlayUI();

                do
                {
                    int targetXp = _manager.TotalXp;

                    while (_displayedLevel < _manager.Level)
                    {
                        // Read before the wait: Refresh (language change) may move the displayed level meanwhile.
                        int nextLevel = _displayedLevel + 1;
                        await FillTo(1f, cancellationToken);
                        _displayedLevel = nextLevel;
                        SetFill(0f);
                        SetLevelText();
                        onLevelCrossed?.Invoke();
                        await Pulse(cancellationToken);
                    }

                    await FillTo(_manager.Progress01, cancellationToken);
                    _displayedXp = targetXp;
                }
                while (IsBehind);

                SetXpText();
                await Pulse(cancellationToken);
            }
            finally
            {
                ResetPulse();
            }
        }

        private void OnXpChanged(int xpInLevel, int xpToNext)
        {
            if (!animateOnXpChange)
                return;
            if (!isActiveAndEnabled)
            {
                Refresh();
                return;
            }

            StopStandaloneFill();
            _standaloneFill = CancellationTokenSource.CreateLinkedTokenSource(destroyCancellationToken);
            _ = PlayStandaloneFill(_standaloneFill.Token);
        }

        private async Awaitable PlayStandaloneFill(CancellationToken token)
        {
            try
            {
                await PlayFill(token);
            }
            catch (OperationCanceledException)
            {
                // A newer gain or a disable took over.
            }
        }

        private void StopStandaloneFill()
        {
            _standaloneFill?.Cancel();
            _standaloneFill?.Dispose();
            _standaloneFill = null;
        }

        private void RefreshClaimBadge(int pending)
        {
            if (claimBadge != null)
                claimBadge.SetActive(pending > 0);
            if (claimBadgeText != null)
                claimBadgeText.text = pending.ToString();
        }

        private async Awaitable FillTo(float target, CancellationToken token)
        {
            float from = fill.fillAmount;
            if (Mathf.Approximately(from, target))
                return;

            float duration = Mathf.Max(minFillDuration, Mathf.Abs(target - from) / fillSpeed);
            for (float t = Time.unscaledDeltaTime; t < duration; t += Time.unscaledDeltaTime)
            {
                SetFill(Mathf.SmoothStep(from, target, t / duration));
                await Awaitable.NextFrameAsync(token);
            }
            SetFill(target);
        }

        private async Awaitable Pulse(CancellationToken token)
        {
            if (pulseTarget == null)
                return;

            for (float t = 0f; t < pulseDuration; t += Time.unscaledDeltaTime)
            {
                pulseTarget.localScale = Vector3.one * (1f + pulseScale * Mathf.Sin(Mathf.PI * t / pulseDuration));
                await Awaitable.NextFrameAsync(token);
            }
            pulseTarget.localScale = Vector3.one;
        }

        private void ResetPulse()
        {
            if (pulseTarget != null)
                pulseTarget.localScale = Vector3.one;
        }

        // The XP text counts along, for the level on screen (SetText does not allocate).
        private void SetFill(float value)
        {
            fill.fillAmount = value;
            if (xpText == null)
                return;

            int xpToNext = _manager.GetXpToNextLevel(_displayedLevel);
            if (xpToNext > 0)
                xpText.SetText("{0} / {1}", Mathf.Round(value * xpToNext), xpToNext);
            else
                xpText.text = ProgressionText.Localize(maxText);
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
