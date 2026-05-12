using UnityEngine;
using PinFootball.Core;

namespace PinFootball.Gameplay
{
    public class GoalDetector : MonoBehaviour
    {
        // 0 = left goal defended by Team 0, 1 = right goal defended by Team 1.
        public int TeamIndex { get; set; }

        private ScoreManager _scoreManager;

        private void Start()
        {
            _scoreManager = ObjectLookup.First<ScoreManager>();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            var coin = other.GetComponent<Coin>();
            if (coin == null || !coin.IsInFlight) return;

            int scoringTeam = 1 - TeamIndex;
            _scoreManager?.RegisterGoal(scoringTeam);

            coin.MarkUsed();
            Haptics.Impact();
        }
    }
}
