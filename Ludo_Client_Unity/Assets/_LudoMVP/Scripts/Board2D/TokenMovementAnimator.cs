using System;
using System.Collections;
using UnityEngine;
using Ludo.Contracts.Broadcasts;

namespace Ludo.Board2D
{
    public class TokenMovementAnimator : MonoBehaviour
    {
        [Header("Animation Settings")]
        [SerializeField] private float _hopDuration = 0.12f;
        [SerializeField] private float _hopHeight = 0.25f;
        [SerializeField] private float _captureSlideDuration = 0.35f;

        [Header("References")]
        [SerializeField] private WaypointResolver _waypointResolver;

        public bool IsAnimating { get; private set; }

        private void Awake()
        {
            if (_waypointResolver == null)
            {
                _waypointResolver = GetComponent<WaypointResolver>() ?? FindAnyObjectByType<WaypointResolver>();
            }
        }

        public void SetWaypointResolver(WaypointResolver resolver)
        {
            _waypointResolver = resolver;
        }

        public void AnimateMove(
            BoardUpdatedDto update,
            TokenController2D movingToken,
            TokenController2D capturedPlayerToken,
            TokenController2D[] allTokens,
            Action onComplete)
        {
            if (_waypointResolver == null)
            {
                _waypointResolver = GetComponent<WaypointResolver>() ?? FindAnyObjectByType<WaypointResolver>();
            }

            StartCoroutine(AnimateMoveRoutine(update, movingToken, capturedPlayerToken, allTokens, onComplete));
        }

        private IEnumerator AnimateMoveRoutine(
            BoardUpdatedDto update,
            TokenController2D movingToken,
            TokenController2D capturedPlayerToken,
            TokenController2D[] allTokens,
            Action onComplete)
        {
            IsAnimating = true;

            if (movingToken != null && _waypointResolver != null)
            {
                // Set moving token sorting layer high (30) so it renders above stationary pawns
                if (movingToken.PawnRenderer != null)
                    movingToken.PawnRenderer.sortingOrder = 30;

                int fromStep = update.FromStep;
                int toStep = update.ToStep;

                if (fromStep == -1 && toStep == 0)
                {
                    // Leaving yard onto spawn tile
                    var targetWp = _waypointResolver.GetWaypointTransform(update.SeatIndex, update.TokenId, 0);
                    if (targetWp != null)
                    {
                        yield return StartCoroutine(HopTo(movingToken.transform, targetWp.position, _hopDuration * 1.5f));
                    }
                }
                else if (toStep > fromStep)
                {
                    // Step-by-step tile hop
                    for (int s = fromStep + 1; s <= toStep; s++)
                    {
                        var targetWp = _waypointResolver.GetWaypointTransform(update.SeatIndex, update.TokenId, s);
                        if (targetWp != null)
                        {
                            yield return StartCoroutine(HopTo(movingToken.transform, targetWp.position, _hopDuration));
                        }
                    }
                }

                // Update token's logical step
                movingToken.CurrentRelativeStep = toStep;

                // Capture slide animation
                if (update.CapturedToken != null && capturedPlayerToken != null)
                {
                    var yardWp = _waypointResolver.GetWaypointTransform(
                        update.CapturedToken.SeatIndex,
                        update.CapturedToken.TokenId,
                        -1);

                    if (yardWp != null)
                    {
                        yield return StartCoroutine(SlideTo(capturedPlayerToken.transform, yardWp.position, _captureSlideDuration));
                        capturedPlayerToken.CurrentRelativeStep = -1;
                    }
                }

                // Reset sorting order to stationary
                if (movingToken.PawnRenderer != null)
                    movingToken.PawnRenderer.sortingOrder = 20;
            }

            // Reorganize visual micro-offsets for coexisting tokens
            TileStackingOrganizer.ReorganizeAll(_waypointResolver, allTokens);

            IsAnimating = false;
            onComplete?.Invoke();
        }

        private IEnumerator HopTo(Transform target, Vector3 dest, float duration)
        {
            Vector3 startPos = target.position;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);

                // Linear interpolation + parabolic arc
                Vector3 current = Vector3.Lerp(startPos, dest, t);
                current.y += Mathf.Sin(t * Mathf.PI) * _hopHeight;

                target.position = current;
                yield return null;
            }

            target.position = dest;
        }

        private IEnumerator SlideTo(Transform target, Vector3 dest, float duration)
        {
            Vector3 startPos = target.position;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float ease = Mathf.SmoothStep(0f, 1f, t);

                target.position = Vector3.Lerp(startPos, dest, ease);
                yield return null;
            }

            target.position = dest;
        }
    }
}

