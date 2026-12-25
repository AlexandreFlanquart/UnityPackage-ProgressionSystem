using System;
using System.Collections.Generic;
using System.Threading;
using MyUnityPackage.Toolkit;
using UnityEngine;
using UnityEngine.Events;

namespace MyUnityPackage.ProgressionSystem
{
    /// <summary>
    /// Shows each XP gain as one sequence: optional intro (<see cref="onGainIntro"/>), the <see cref="LevelBarUI"/> fill,
    /// then the <see cref="UI_LevelUpPopup"/> for the levels gained. Gains and levels wait until they are shown.
    /// <para>Auto Play on: a gain plays as soon as the bar's screen (the <see cref="CanvasHelper"/> of a parent
    /// <see cref="UI_Base"/>) is shown. Auto Play off: the game calls <see cref="PlayPending"/> at the moments it chooses.
    /// Hiding that screen or disabling this component cuts the sequence; the gain then stays pending.</para>
    /// </summary>
    public class XpGainPresenter : MonoBehaviour
    {
        [Tooltip("XP bar filled by the sequence. Turn its Animate On Xp Change off.")]
        [SerializeField] private LevelBarUI bar;
        [Tooltip("Popup shown after the fill for the levels gained. Turn its Show On Level Up off. Empty: no popup.")]
        [SerializeField] private UI_LevelUpPopup levelUpPopup;

        [Header("Playback")]
        [Tooltip("On: each gain plays as soon as the bar's screen is shown. Off: gains wait for PlayPending(), called by the game.")]
        [SerializeField] private bool autoPlay = true;
        [Tooltip("Pause before the sequence starts, in seconds.")]
        [SerializeField, Min(0f)] private float startDelay = 0.3f;

        [Header("Gain intro (optional)")]
        [Tooltip("Raised when a sequence starts, before the fill: hook an effect here (e.g. an XP icon flying to the bar).")]
        [SerializeField] private UnityEvent onGainIntro;
        [Tooltip("Seconds the fill waits after On Gain Intro, so that effect reaches the bar first. 0 = no wait.")]
        [SerializeField, Min(0f)] private float gainIntroDuration;

        private readonly List<int> _levels = new List<int>();
        private LevelManager _manager;
        private CanvasHelper _screen;
        private CancellationTokenSource _playback;
        private bool _pending;

        /// <summary>Raised when a sequence has finished: bar filled, then the level-up popup closed if a level was gained.</summary>
        public event Action Finished;

        /// <summary>True while a gain waits to be shown or is being shown.</summary>
        public bool IsPending => _pending || _playback != null;

        private void Awake()
        {
            ServiceLocator.AddService<XpGainPresenter>(gameObject, replaceExisting: true);
        }

        private void Start()
        {
            _manager = ServiceLocator.GetService<LevelManager>();
            if (_manager == null)
            {
                MUPLogger.Error("XpGainPresenter : no LevelManager in the scene", this);
                return;
            }

            _manager.OnXpChanged += OnXpChanged;
            _manager.OnLevelUp += OnLevelUp;
            _manager.OnStateLoaded += OnStateLoaded;

            _screen = bar != null ? bar.GetComponentInParent<CanvasHelper>(true) : null;
            if (_screen != null)
            {
                _screen.Shown += TryAutoPlay;
                _screen.Hidden += Cut;
            }
        }

        // A gain received, or cut, while this component was disabled.
        private void OnEnable() => TryAutoPlay();

        private void OnDisable() => Cut();

        private void OnDestroy()
        {
            ServiceLocator.RemoveService<XpGainPresenter>(this);
            if (_screen != null)
            {
                _screen.Shown -= TryAutoPlay;
                _screen.Hidden -= Cut;
            }
            if (_manager == null)
                return;
            _manager.OnXpChanged -= OnXpChanged;
            _manager.OnLevelUp -= OnLevelUp;
            _manager.OnStateLoaded -= OnStateLoaded;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (bar != null && bar.AnimatesOnXpChange)
                MUPLogger.Warning($"XpGainPresenter '{name}': turn Animate On Xp Change off on '{bar.name}'.", this);
            if (levelUpPopup != null && levelUpPopup.ShowOnLevelUp)
                MUPLogger.Warning($"XpGainPresenter '{name}': turn Show On Level Up off on '{levelUpPopup.name}'.", this);
        }
#endif

        /// <summary>
        /// Plays the gains waiting to be shown: intro, bar fill, then the level-up popup. Completes when everything is
        /// shown; returns at once when nothing is pending. A call made while a sequence runs waits for it.
        /// </summary>
        public async Awaitable PlayPending()
        {
            try
            {
                while (_playback != null)
                    await Awaitable.NextFrameAsync(destroyCancellationToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            if (!_pending || !isActiveAndEnabled)
                return;
            // Cut once everything was shown (last pulse of the bar, popup closing): no intro for nothing.
            if (bar != null && !bar.IsBehind && _levels.Count == 0)
            {
                _pending = false;
                return;
            }

            _playback = CancellationTokenSource.CreateLinkedTokenSource(destroyCancellationToken);
            CancellationTokenSource playback = _playback;
            try
            {
                await PlaySequence(playback.Token);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            finally
            {
                if (_playback == playback) _playback = null;
                playback.Dispose();
            }

            Finished?.Invoke();
            TryAutoPlay(); // XP gained after the fill
        }

        private async Awaitable PlaySequence(CancellationToken token)
        {
            await WaitRealtime(startDelay, token);
            onGainIntro?.Invoke();
            await WaitRealtime(gainIntroDuration, token);

            // XP gained from here on is either caught by the fill or marks a new pending gain.
            _pending = false;
            if (bar != null)
                await bar.PlayFill(token);

            if (levelUpPopup != null && _levels.Count > 0)
            {
                var levels = new List<int>(_levels);
                await levelUpPopup.Play(levels, token);
                // A handler of the popup's Closed may have loaded or reset the progression, which clears the list.
                _levels.RemoveRange(0, Mathf.Min(levels.Count, _levels.Count));
            }
            else
            {
                _levels.Clear();
            }
        }

        private void OnXpChanged(int xpInLevel, int xpToNext)
        {
            _pending = true;
            TryAutoPlay();
        }

        private void OnLevelUp(int level) => _levels.Add(level);

        // A loaded or reset progression replaces what was waiting: the bar refreshes itself.
        private void OnStateLoaded()
        {
            Cut();
            _pending = false;
            _levels.Clear();
        }

        private void TryAutoPlay()
        {
            if (autoPlay && _pending && _playback == null && isActiveAndEnabled && (_screen == null || _screen.IsVisible))
                _ = PlayPending();
        }

        // A cut sequence stays pending: it plays again, the bar going on from where it stopped.
        private void Cut()
        {
            if (_playback == null)
                return;
            _playback.Cancel();
            _playback = null;
            _pending = true;
        }

        private static async Awaitable WaitRealtime(float seconds, CancellationToken token)
        {
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
                await Awaitable.NextFrameAsync(token);
        }
    }
}
