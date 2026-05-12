using UnityEngine;
using UnityEngine.UI;
using PinFootball.Core;

namespace PinFootball.UI
{
    public class GameHUD : MonoBehaviour
    {
        [Header("Score")]
        [SerializeField] private Text scoreTeam0;
        [SerializeField] private Text scoreTeam1;
        [SerializeField] private Text turnLabel;

        [Header("Colors")]
        [SerializeField] private Color team0Color = new Color(0.2f, 0.5f, 1f);
        [SerializeField] private Color team1Color = new Color(1f, 0.3f, 0.3f);

        private ScoreManager _scoreManager;
        private TurnManager _turnManager;
        private GameManager _gameManager;

        private void Start()
        {
            _scoreManager = ObjectLookup.First<ScoreManager>();
            _turnManager = ObjectLookup.First<TurnManager>();
            _gameManager = GameManager.Instance;

            if (_scoreManager != null) _scoreManager.OnScoreChanged += UpdateScore;
            if (_turnManager != null)
            {
                _turnManager.OnTurnStart += UpdateTurnLabel;
                _turnManager.OnTeamSwitch += UpdateTurnLabel;
            }
            if (_gameManager != null) _gameManager.OnStateChanged += HandleStateChange;

            UpdateScore(new int[] { 0, 0 });
        }

        private void OnDestroy()
        {
            if (_scoreManager != null) _scoreManager.OnScoreChanged -= UpdateScore;
            if (_turnManager != null)
            {
                _turnManager.OnTurnStart -= UpdateTurnLabel;
                _turnManager.OnTeamSwitch -= UpdateTurnLabel;
            }
            if (_gameManager != null) _gameManager.OnStateChanged -= HandleStateChange;
        }

        private void UpdateScore(int[] scores)
        {
            if (scoreTeam0 != null) scoreTeam0.text = scores[0].ToString();
            if (scoreTeam1 != null) scoreTeam1.text = scores[1].ToString();
        }

        private void UpdateTurnLabel(int team)
        {
            if (turnLabel == null) return;
            turnLabel.text = $"Team {team + 1}'s Turn";
            turnLabel.color = team == 0 ? team0Color : team1Color;
        }

        private void HandleStateChange(GameState state)
        {
            if (turnLabel == null) return;
            if (state == GameState.GameOver)
                turnLabel.text = "Game Over!";
        }

        public void Configure(Text team0Score, Text team1Score, Text currentTurn)
        {
            scoreTeam0 = team0Score;
            scoreTeam1 = team1Score;
            turnLabel = currentTurn;
            UpdateScore(new int[] { 0, 0 });
        }
    }
}
