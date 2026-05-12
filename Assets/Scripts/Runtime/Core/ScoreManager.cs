using System;
using UnityEngine;

namespace PinFootball.Core
{
    public class ScoreManager : MonoBehaviour
    {
        private int[] _scores;
        private int _scoreLimit;

        public bool IsGameOver { get; private set; }

        public event Action<int> OnGoalScored;        // scoring team index
        public event Action<int[]> OnScoreChanged;    // current scores
        public event Action<int> OnGameOver;          // winner team index

        public void Initialize(int scoreLimit)
        {
            _scoreLimit = scoreLimit;
            _scores = new int[2];
            IsGameOver = false;
            OnScoreChanged?.Invoke(_scores);
        }

        public void RegisterGoal(int scoringTeamIndex)
        {
            if (IsGameOver) return;
            scoringTeamIndex = Mathf.Clamp(scoringTeamIndex, 0, 1);

            _scores[scoringTeamIndex]++;
            OnGoalScored?.Invoke(scoringTeamIndex);
            OnScoreChanged?.Invoke(_scores);

            if (_scores[scoringTeamIndex] >= _scoreLimit)
            {
                IsGameOver = true;
                OnGameOver?.Invoke(scoringTeamIndex);
            }
        }

        public int GetScore(int teamIndex) =>
            (_scores != null && teamIndex >= 0 && teamIndex < _scores.Length) ? _scores[teamIndex] : 0;

        public int[] GetScores() => _scores;
    }
}
