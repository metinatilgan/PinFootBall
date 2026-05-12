using System.Collections;
using UnityEngine;
using PinFootball.Core;

namespace PinFootball.Gameplay
{
    public enum AIDifficulty { Easy, Medium, Hard }

    public class AIController : MonoBehaviour
    {
        [SerializeField] private AIDifficulty difficulty = AIDifficulty.Medium;
        [SerializeField] private int aiTeamIndex = 1;
        [SerializeField] private bool enabledForSinglePlayer = true;

        private TurnManager _turnManager;
        private MatchSettings _matchSettings;

        private void Awake()
        {
            _turnManager = ObjectLookup.First<TurnManager>();
            _matchSettings = ObjectLookup.First<MatchSettings>();
        }

        private void Start()
        {
            if (_turnManager != null)
                _turnManager.OnTurnStart += HandleTurnStart;
        }

        private void OnDestroy()
        {
            if (_turnManager != null)
                _turnManager.OnTurnStart -= HandleTurnStart;
        }

        private void HandleTurnStart(int team)
        {
            if (!enabledForSinglePlayer) return;
            if (_matchSettings != null && !_matchSettings.ShouldAiControlTeam(team)) return;
            if (_matchSettings == null && team != aiTeamIndex) return;
            StartCoroutine(ExecuteTurn());
        }

        private IEnumerator ExecuteTurn()
        {
            yield return new WaitForSeconds(GetThinkDelay());

            var coin = _turnManager.SharedCoin;
            if (coin == null || !_turnManager.CanShoot(coin)) yield break;

            Vector2 targetGoal = GetOpponentGoalPosition();
            Vector2 force = CalculateForce(coin, targetGoal);
            coin.Select();
            coin.Shoot(force);
            _turnManager.RegisterCoinShot(coin);
            coin.OnCoinStopped += HandleCoinStopped;
        }

        private void HandleCoinStopped(Coin coin)
        {
            coin.OnCoinStopped -= HandleCoinStopped;
            _turnManager.OnCoinStopped();
        }

        private Vector2 GetOpponentGoalPosition()
        {
            return aiTeamIndex == 1 ? new Vector2(-7.4f, 0f) : new Vector2(7.4f, 0f);
        }

        private float GetThinkDelay()
        {
            return difficulty switch
            {
                AIDifficulty.Easy => 0.9f,
                AIDifficulty.Hard => 0.35f,
                _ => 0.6f
            };
        }

        private Vector2 CalculateForce(Coin coin, Vector2 goalPos)
        {
            Vector2 origin = coin.transform.position;
            Vector2 target = goalPos;

            if (difficulty == AIDifficulty.Hard)
            {
                Vector2 bankTarget = ChooseBankTarget(origin, goalPos);
                if (bankTarget != Vector2.zero) target = bankTarget;
            }

            Vector2 dir = (target - origin).normalized;
            float spread = difficulty switch
            {
                AIDifficulty.Easy => Random.Range(-35f, 35f),
                AIDifficulty.Medium => Random.Range(-13f, 13f),
                _ => Random.Range(-4f, 4f)
            };

            dir = Quaternion.Euler(0f, 0f, spread) * dir;
            float distance = Vector2.Distance(origin, goalPos);
            float power = difficulty switch
            {
                AIDifficulty.Easy => Random.Range(4f, 7f),
                AIDifficulty.Medium => Mathf.Clamp(distance * 0.85f, 5f, 9.5f),
                _ => Mathf.Clamp(distance * 0.95f, 6f, 11f)
            };

            return dir * power;
        }

        private Vector2 ChooseBankTarget(Vector2 origin, Vector2 goal)
        {
            float verticalRail = origin.y <= 0f ? 4f : -4f;
            Vector2 bankPoint = new Vector2(Mathf.Lerp(origin.x, goal.x, 0.55f), verticalRail);
            return Physics2D.Linecast(origin, goal).collider == null ? goal : bankPoint;
        }
    }
}
