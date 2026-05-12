using System;
using UnityEngine;

namespace PinFootball.Gameplay
{
    public enum CoinState { Idle, Selected, InFlight, Stopped, Used }

    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
    public class Coin : MonoBehaviour
    {
        [SerializeField] private int teamIndex;
        [SerializeField] private float stopSpeedThreshold = 0.05f;
        [SerializeField] private float linearDrag = 1.2f;
        [SerializeField] private float defaultRadius = 0.22f;

        public int TeamIndex => teamIndex;
        public CoinState State { get; private set; } = CoinState.Idle;
        public bool IsAvailable => State == CoinState.Idle || State == CoinState.Stopped;
        public bool IsInFlight => State == CoinState.InFlight;
        public Rigidbody2D Rigidbody => _rb;
        public float Radius { get; private set; }

        public event Action<Coin> OnCoinStopped;

        private Rigidbody2D _rb;
        private SpriteRenderer _sr;
        private CircleCollider2D _collider;
        private bool _monitoringStop;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _rb.gravityScale = 0f;
            _rb.drag = linearDrag;
            _rb.angularDrag = 2f;
            _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            _sr = GetComponent<SpriteRenderer>();
            _collider = GetComponent<CircleCollider2D>();
            SetSize(defaultRadius);
        }

        public void SetTeam(int team, Color color)
        {
            teamIndex = team;
            if (_sr != null) _sr.color = color;
        }

        public void SetSize(float radius)
        {
            Radius = Mathf.Clamp(radius, 0.14f, 0.42f);
            if (_collider == null) _collider = GetComponent<CircleCollider2D>();
            if (_rb == null) _rb = GetComponent<Rigidbody2D>();

            if (_collider != null)
                _collider.radius = 0.5f;

            transform.localScale = Vector3.one * (Radius * 2f);

            if (_rb != null)
            {
                float sizeRatio = Radius / Mathf.Max(0.01f, defaultRadius);
                _rb.mass = Mathf.Lerp(0.72f, 1.45f, Mathf.InverseLerp(0.14f, 0.42f, Radius));
                _rb.drag = linearDrag / Mathf.Lerp(0.86f, 1.18f, sizeRatio);
            }
        }

        public void Select()
        {
            if (!IsAvailable) return;
            State = CoinState.Selected;
            HighlightSelected(true);
        }

        public void Deselect()
        {
            if (State != CoinState.Selected) return;
            State = CoinState.Idle;
            HighlightSelected(false);
        }

        public void Shoot(Vector2 force)
        {
            if (State != CoinState.Selected) return;
            State = CoinState.InFlight;
            HighlightSelected(false);
            _rb.velocity = Vector2.zero;
            _rb.angularVelocity = 0f;
            _rb.AddTorque(UnityEngine.Random.Range(-18f, 18f), ForceMode2D.Impulse);
            _rb.AddForce(force, ForceMode2D.Impulse);
            _monitoringStop = true;
        }

        public void MarkUsed()
        {
            State = CoinState.Used;
            _monitoringStop = false;
            OnCoinStopped = null;
        }

        public void ResetTo(Vector2 position)
        {
            transform.position = position;
            transform.rotation = Quaternion.identity;
            _rb.velocity = Vector2.zero;
            _rb.angularVelocity = 0f;
            State = CoinState.Idle;
            _monitoringStop = false;
            OnCoinStopped = null;
        }

        private void FixedUpdate()
        {
            if (!_monitoringStop) return;
            if (State != CoinState.InFlight) return;

            if (_rb.velocity.magnitude < stopSpeedThreshold)
            {
                _rb.velocity = Vector2.zero;
                _rb.angularVelocity = 0f;
                _monitoringStop = false;
                State = CoinState.Stopped;
                OnCoinStopped?.Invoke(this);
            }
        }

        private void HighlightSelected(bool on)
        {
            if (_sr != null)
                _sr.color = on
                    ? Color.Lerp(_sr.color, Color.white, 0.5f)
                    : GetTeamColor(teamIndex);
        }

        private static Color GetTeamColor(int team) =>
            team == 0 ? new Color(0.2f, 0.5f, 1f) : new Color(1f, 0.3f, 0.3f);
    }
}
