using System;
using UnityEngine;
using PinFootball.Gameplay;

namespace PinFootball.Core
{
    public class TurnManager : MonoBehaviour
    {
        [SerializeField] private Color team0Color = new Color(0.1f, 0.42f, 0.95f);
        [SerializeField] private Color team1Color = new Color(0.95f, 0.18f, 0.16f);

        public int CurrentTeam { get; private set; } = 0;
        public Coin SharedCoin { get; private set; }
        public bool CoinInFlight => _coinInFlight;

        public event Action<int> OnTurnStart;   // team index
        public event Action<int> OnTurnEnd;     // team index
        public event Action<int> OnTeamSwitch;  // new team index

        private bool _coinInFlight;

        public void Initialize(Coin sharedCoin)
        {
            SharedCoin = sharedCoin;
            CurrentTeam = 0;
            ApplyTurnColor();
        }

        public void BeginTurn()
        {
            _coinInFlight = false;
            ApplyTurnColor();
            OnTurnStart?.Invoke(CurrentTeam);
        }

        public void SetCurrentTeam(int teamIndex)
        {
            CurrentTeam = Mathf.Clamp(teamIndex, 0, 1);
            _coinInFlight = false;
            ApplyTurnColor();
            OnTeamSwitch?.Invoke(CurrentTeam);
        }

        public bool CanShoot(Coin coin)
        {
            return !_coinInFlight && coin != null && coin == SharedCoin && coin.IsAvailable;
        }

        public void RegisterCoinShot(Coin coin)
        {
            if (_coinInFlight || coin == null || coin != SharedCoin) return;
            _coinInFlight = true;
        }

        public void OnCoinStopped()
        {
            if (!_coinInFlight) return;
            _coinInFlight = false;
            EndTurn();
        }

        private void EndTurn()
        {
            OnTurnEnd?.Invoke(CurrentTeam);

            int next = (CurrentTeam + 1) % 2;
            SetCurrentTeam(next);

            GameManager.Instance?.HandleTurnAdvanced();
        }

        private void ApplyTurnColor()
        {
            if (SharedCoin == null) return;
            SharedCoin.SetTeam(CurrentTeam, CurrentTeam == 0 ? team0Color : team1Color);
        }
    }
}
