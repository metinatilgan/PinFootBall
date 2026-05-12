using UnityEngine;

namespace PinFootball.Gameplay
{
    [RequireComponent(typeof(LineRenderer))]
    public class TrajectoryPredictor : MonoBehaviour
    {
        [SerializeField] private int stepCount = 30;
        [SerializeField] private float timeStep = 0.05f;
        [SerializeField] private LayerMask collisionMask;
        [SerializeField] private float coinRadius = 0.18f;

        private LineRenderer _line;

        private void Awake()
        {
            _line = GetComponent<LineRenderer>();
            _line.useWorldSpace = true;
            _line.startWidth = 0.06f;
            _line.endWidth = 0.02f;
            _line.enabled = false;
        }

        public void Configure(float radius, LayerMask mask)
        {
            coinRadius = Mathf.Max(0.01f, radius);
            collisionMask = mask;
        }

        public void ShowTrajectory(Vector2 startPos, Vector2 initialVelocity)
        {
            _line.enabled = true;
            var points = SimulateTrajectory(startPos, initialVelocity);
            _line.positionCount = points.Length;
            for (int i = 0; i < points.Length; i++)
                _line.SetPosition(i, points[i]);
        }

        public void HideTrajectory()
        {
            _line.enabled = false;
            _line.positionCount = 0;
        }

        private Vector3[] SimulateTrajectory(Vector2 startPos, Vector2 velocity)
        {
            // Simulate using drag (matches Coin.cs: drag=1.2)
            float drag = 1.2f;
            var points = new Vector3[stepCount];
            Vector2 pos = startPos;
            Vector2 vel = velocity;

            for (int i = 0; i < stepCount; i++)
            {
                points[i] = pos;

                int mask = collisionMask.value != 0 ? collisionMask.value : Physics2D.AllLayers;
                RaycastHit2D hit = Physics2D.CircleCast(pos, coinRadius, vel.normalized, vel.magnitude * timeStep, mask);
                if (hit.collider != null)
                {
                    // Reflect and continue
                    vel = Vector2.Reflect(vel, hit.normal);
                    pos = hit.centroid + hit.normal * coinRadius * 0.1f;
                }
                else
                {
                    pos += vel * timeStep;
                }

                // Apply drag over timestep
                vel *= Mathf.Clamp01(1f - drag * timeStep);

                if (vel.magnitude < 0.05f)
                {
                    // Truncate line at stop point
                    var trimmed = new Vector3[i + 1];
                    System.Array.Copy(points, trimmed, i + 1);
                    return trimmed;
                }
            }

            return points;
        }
    }
}
