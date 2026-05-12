using System;
using UnityEngine;

namespace PinFootball.Runtime.Multiplayer
{
    public enum GameTurn
    {
        None,
        Player1,
        Player2
    }

    public class TurnBasedManager : MonoBehaviour
    {
        public static TurnBasedManager Instance { get; private set; }

        public event Action<GameTurn> OnTurnChanged;
        public event Action<string> OnMatchEnded;

        private GameTurn _currentTurn;
        private bool _isHost;

        public GameTurn CurrentTurn => _currentTurn;
        public bool IsLocalPlayerTurn => (_isHost && _currentTurn == GameTurn.Player1) || (!_isHost && _currentTurn == GameTurn.Player2);

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public void StartMatch(bool asHost)
        {
            _isHost = asHost;
            SetTurn(GameTurn.Player1);
            Debug.Log($"Match started. Local player is host: {asHost}");
        }

        public void EndTurn()
        {
            if (!IsLocalPlayerTurn) return;

            // In a real networked scenario, we would send the turn end event to the server/host
            GameTurn nextTurn = (_currentTurn == GameTurn.Player1) ? GameTurn.Player2 : GameTurn.Player1;
            SetTurn(nextTurn);
        }

        private void SetTurn(GameTurn turn)
        {
            _currentTurn = turn;
            OnTurnChanged?.Invoke(_currentTurn);
            Debug.Log($"Current turn: {_currentTurn}");
        }

        public void RegisterGoal(GameTurn scoringPlayer)
        {
            // Host validates the goal
            if (!_isHost) return;

            Debug.Log($"Goal scored by {scoringPlayer}");
            // Handle score tracking and potentially end match
        }

        public void EndMatch(string reason)
        {
            OnMatchEnded?.Invoke(reason);
        }
    }
}
