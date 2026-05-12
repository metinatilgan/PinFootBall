using UnityEngine;
using UnityEngine.UI;
using PinFootball.Core;
using PinFootball.Input;

namespace PinFootball.UI
{
    public class PowerIndicator : MonoBehaviour
    {
        [SerializeField] private Slider powerSlider;
        [SerializeField] private Image fillImage;
        [SerializeField] private float maxDragDistance = 2.5f;

        [SerializeField] private Color lowPowerColor = Color.green;
        [SerializeField] private Color highPowerColor = Color.red;

        private InputHandler _input;
        private bool _dragging;
        private Vector2 _dragStart;

        private void Awake()
        {
            _input = ObjectLookup.First<InputHandler>();
            SetVisible(false);
        }

        private void OnEnable()
        {
            if (_input == null) return;
            _input.OnDragStart += HandleDragStart;
            _input.OnDragUpdate += HandleDragUpdate;
            _input.OnDragRelease += HandleDragRelease;
        }

        private void OnDisable()
        {
            if (_input == null) return;
            _input.OnDragStart -= HandleDragStart;
            _input.OnDragUpdate -= HandleDragUpdate;
            _input.OnDragRelease -= HandleDragRelease;
        }

        private void HandleDragStart(Vector2 pos)
        {
            _dragStart = pos;
            _dragging = true;
            SetVisible(true);
        }

        private void HandleDragUpdate(Vector2 pos)
        {
            if (!_dragging) return;
            float dist = Vector2.Distance(pos, _dragStart);
            float power = Mathf.Clamp01(dist / maxDragDistance);
            if (powerSlider != null) powerSlider.value = power;
            if (fillImage != null) fillImage.color = Color.Lerp(lowPowerColor, highPowerColor, power);
        }

        private void HandleDragRelease(Vector2 pos)
        {
            _dragging = false;
            SetVisible(false);
        }

        private void SetVisible(bool on)
        {
            if (powerSlider != null)
                powerSlider.gameObject.SetActive(on);
        }

        public void Configure(InputHandler input, Slider slider, Image fill)
        {
            if (_input != null)
            {
                _input.OnDragStart -= HandleDragStart;
                _input.OnDragUpdate -= HandleDragUpdate;
                _input.OnDragRelease -= HandleDragRelease;
            }

            _input = input;
            powerSlider = slider;
            fillImage = fill;
            if (_input != null && isActiveAndEnabled)
            {
                _input.OnDragStart += HandleDragStart;
                _input.OnDragUpdate += HandleDragUpdate;
                _input.OnDragRelease += HandleDragRelease;
            }
            SetVisible(false);
        }
    }
}
