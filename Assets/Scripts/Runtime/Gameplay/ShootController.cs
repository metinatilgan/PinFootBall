using UnityEngine;
using PinFootball.Core;
using PinFootball.Input;
using PinFootball.Runtime.Replay;

namespace PinFootball.Gameplay
{
    public class ShootController : MonoBehaviour
    {
        [SerializeField] private float maxDragDistance = 2.5f;
        [SerializeField] private float shootForceMultiplier = 8f;
        [SerializeField] private TrajectoryPredictor trajectoryPredictor;

        private InputHandler _input;
        private TurnManager _turnManager;
        private Coin _selectedCoin;
        private bool _isDragging;

        private void Awake()
        {
            if (_input == null) _input = GetComponent<InputHandler>();
            if (_turnManager == null) _turnManager = ObjectLookup.First<TurnManager>();
            if (trajectoryPredictor == null) trajectoryPredictor = GetComponent<TrajectoryPredictor>();
        }

        private void OnEnable()
        {
            if (_input == null) _input = GetComponent<InputHandler>();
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

        public void Configure(InputHandler input, TurnManager turnManager, TrajectoryPredictor predictor)
        {
            _input = input;
            _turnManager = turnManager;
            trajectoryPredictor = predictor;
        }

        private void HandleDragStart(Vector2 worldPos)
        {
            if (GameManager.Instance.CurrentState != GameState.PlayerTurn) return;

            var coin = TryPickCoin(worldPos);
            if (coin == null) return;
            if (_turnManager != null && !_turnManager.CanShoot(coin)) return;

            _selectedCoin = coin;
            _selectedCoin.SetTeam(_turnManager != null ? _turnManager.CurrentTeam : 0,
                _turnManager != null && _turnManager.CurrentTeam == 0
                    ? new Color(0.1f, 0.42f, 0.95f)
                    : new Color(0.95f, 0.18f, 0.16f));
            _selectedCoin.Select();
            _isDragging = true;
            Haptics.Selection();
        }

        private void HandleDragUpdate(Vector2 worldPos)
        {
            if (!_isDragging || _selectedCoin == null) return;

            Vector2 origin = _selectedCoin.transform.position;
            Vector2 raw = worldPos - origin;
            float dist = Mathf.Min(raw.magnitude, maxDragDistance);
            Vector2 clamped = raw.normalized * dist;

            // Shoot direction is opposite to drag (pull-back mechanic)
            Vector2 shootDir = -clamped;
            float power = dist / maxDragDistance;

            trajectoryPredictor?.ShowTrajectory(origin, shootDir.normalized * power * shootForceMultiplier);
        }

        private void HandleDragRelease(Vector2 worldPos)
        {
            if (!_isDragging || _selectedCoin == null) return;

            trajectoryPredictor?.HideTrajectory();

            Vector2 origin = _selectedCoin.transform.position;
            Vector2 raw = worldPos - origin;
            float dist = Mathf.Min(raw.magnitude, maxDragDistance);
            Vector2 shootDir = -(raw.normalized * dist);
            Vector2 force = shootDir * shootForceMultiplier;

            var coin = _selectedCoin;
            _selectedCoin = null;
            _isDragging = false;

            coin.Shoot(force);
            _turnManager?.RegisterCoinShot(coin);
            ReplayRecorder.Instance?.StartRecording(coin.transform);
            Haptics.Impact();
            coin.OnCoinStopped += OnCoinLanded;
        }

        private void OnCoinLanded(Coin coin)
        {
            coin.OnCoinStopped -= OnCoinLanded;
            _turnManager?.OnCoinStopped();
        }

        private Coin TryPickCoin(Vector2 worldPos)
        {
            float pickRadius = 0.4f;
            var hits = Physics2D.OverlapCircleAll(worldPos, pickRadius);

            foreach (var h in hits)
            {
                var coin = h.GetComponent<Coin>();
                if (coin != null && coin.IsAvailable)
                    return coin;
            }
            return null;
        }
    }

    public static class Haptics
    {
        public static void Selection()
        {
#if UNITY_IOS || UNITY_ANDROID
            Handheld.Vibrate();
#endif
        }

        public static void Impact()
        {
#if UNITY_IOS || UNITY_ANDROID
            Handheld.Vibrate();
#endif
        }
    }
}
