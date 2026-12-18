using System.Collections;
using TMPro;
using UnityEngine;

namespace MyUnityPackage.ProgressionSystem
{
    /// <summary>
    /// Widget that counts successes in a row and praises the streaks listed in a <see cref="ComboPraiseSO"/>:
    /// the word pops, stays, then fades. It never blocks a click. The game only reports each result with
    /// <see cref="RegisterSuccess"/> / <see cref="RegisterFailure"/> and calls <see cref="ResetCombo"/> on a new round.
    /// Keep the GameObject active: the widget hides itself with its CanvasGroup.
    /// </summary>
    public class ComboPraiseUI : MonoBehaviour
    {
        [Tooltip("Praises and the streaks that earn them.")]
        [SerializeField] private ComboPraiseSO praise;
        [Tooltip("Text showing the praise.")]
        [SerializeField] private TextMeshProUGUI label;
        [Tooltip("Fades the widget.")]
        [SerializeField] private CanvasGroup canvasGroup;

        [Header("Animation (unscaled time)")]
        [Tooltip("Seconds for the word to pop in.")]
        [SerializeField, Min(0f)] private float popDuration = 0.25f;
        [Tooltip("Seconds the word stays.")]
        [SerializeField, Min(0f)] private float holdDuration = 0.5f;
        [Tooltip("Seconds for the word to fade out.")]
        [SerializeField, Min(0f)] private float fadeDuration = 0.25f;
        [Tooltip("Scale the word starts from.")]
        [SerializeField, Min(0f)] private float startScale = 0.4f;
        [Tooltip("Largest scale reached during the pop, before settling at 1.")]
        [SerializeField, Min(1f)] private float overshootScale = 1.15f;

        private readonly ComboCounter counter = new ComboCounter();
        private Coroutine animationRoutine;
        private Color labelColor;
        private bool hasLabelColor;

        /// <summary>Successes in a row right now.</summary>
        public int Count => counter.Count;

        /// <summary>Longest streak since the last <see cref="ResetCombo"/>.</summary>
        public int Best => counter.Best;

        private void Awake()
        {
            if (canvasGroup != null)
            {
                canvasGroup.interactable = false;
                canvasGroup.blocksRaycasts = false;
            }
            Hide();
        }

        private void OnDisable() => Hide();

        /// <summary>Counts a success. Returns true when a praise is shown for this streak.</summary>
        public bool RegisterSuccess()
        {
            int count = counter.RegisterSuccess();
            if (praise == null || label == null || canvasGroup == null || !isActiveAndEnabled)
                return false;
            if (!praise.TryGetTier(count, out ComboPraiseSO.Tier tier))
                return false;

            Show(tier);
            return true;
        }

        /// <summary>Breaks the streak and removes the praise on screen.</summary>
        public void RegisterFailure()
        {
            counter.RegisterFailure();
            Hide();
        }

        /// <summary>New round or game: streak and best back to zero, praise removed.</summary>
        public void ResetCombo()
        {
            counter.Reset();
            Hide();
        }

        private void Show(ComboPraiseSO.Tier tier)
        {
            Hide();
            if (!hasLabelColor)
            {
                labelColor = label.color;
                hasLabelColor = true;
            }

            label.text = ProgressionText.Localize(tier.Text);
            label.color = tier.Color.a > 0f ? tier.Color : labelColor;
            if (tier.Sound != null)
                tier.Sound.PlayUI();
            animationRoutine = StartCoroutine(Animate());
        }

        private void Hide()
        {
            if (animationRoutine != null)
            {
                StopCoroutine(animationRoutine);
                animationRoutine = null;
            }
            if (canvasGroup != null)
                canvasGroup.alpha = 0f;
        }

        private IEnumerator Animate()
        {
            Transform word = label.transform;
            canvasGroup.alpha = 1f;

            // Grows past its size during the first 70 % of the pop, then settles.
            for (float elapsed = 0f; elapsed < popDuration; elapsed += Time.unscaledDeltaTime)
            {
                float progress = elapsed / popDuration;
                float scale = progress < 0.7f
                    ? Mathf.Lerp(startScale, overshootScale, progress / 0.7f)
                    : Mathf.Lerp(overshootScale, 1f, (progress - 0.7f) / 0.3f);
                word.localScale = new Vector3(scale, scale, 1f);
                yield return null;
            }
            word.localScale = Vector3.one;

            yield return new WaitForSecondsRealtime(holdDuration);

            for (float elapsed = 0f; elapsed < fadeDuration; elapsed += Time.unscaledDeltaTime)
            {
                canvasGroup.alpha = 1f - elapsed / fadeDuration;
                yield return null;
            }
            canvasGroup.alpha = 0f;
            animationRoutine = null;
        }
    }
}
