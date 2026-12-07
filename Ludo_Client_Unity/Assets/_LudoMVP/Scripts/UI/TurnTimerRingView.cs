using UnityEngine;
using UnityEngine.UI;

namespace Ludo.UI
{
    public class TurnTimerRingView : MonoBehaviour
    {
        [SerializeField] private Image _ringImage;
        private float _totalDuration;
        private float _timeRemaining;
        private bool _isActive;

        public void BindComponents(Image ringImage)
        {
            _ringImage = ringImage;
        }

        public void StartTimer(float durationSeconds)
        {
            _totalDuration = durationSeconds > 0 ? durationSeconds : 1f;
            _timeRemaining = _totalDuration;
            _isActive = true;
            if (_ringImage != null)
            {
                _ringImage.enabled = true;
            }
            UpdateDisplay();
        }

        public void StopTimer()
        {
            _isActive = false;
            if (_ringImage != null)
            {
                _ringImage.fillAmount = 0f;
            }
        }

        private void Update()
        {
            if (!_isActive) return;

            _timeRemaining -= Time.deltaTime;
            if (_timeRemaining <= 0)
            {
                _timeRemaining = 0;
                _isActive = false;
            }
            UpdateDisplay();
        }

        private void UpdateDisplay()
        {
            if (_ringImage != null)
            {
                float pct = Mathf.Clamp01(_timeRemaining / _totalDuration);
                _ringImage.fillAmount = pct;

                // High fidelity color transition: Emerald -> Amber -> Crimson with urgent pulse
                if (pct > 0.40f)
                {
                    Color emerald = new Color(0.18f, 0.88f, 0.40f, 1f);
                    Color amber = new Color(0.98f, 0.78f, 0.15f, 1f);
                    _ringImage.color = Color.Lerp(amber, emerald, (pct - 0.40f) / 0.60f);
                }
                else
                {
                    Color amber = new Color(0.98f, 0.78f, 0.15f, 1f);
                    Color crimson = new Color(0.95f, 0.22f, 0.22f, 1f);
                    Color baseCol = Color.Lerp(crimson, amber, pct / 0.40f);

                    if (pct < 0.20f)
                    {
                        // Urgent rapid strobe pulse when critically low on time
                        float pulse = 0.80f + 0.20f * Mathf.Sin(Time.time * 14f);
                        _ringImage.color = baseCol * pulse;
                    }
                    else
                    {
                        _ringImage.color = baseCol;
                    }
                }
            }
        }
    }
}
