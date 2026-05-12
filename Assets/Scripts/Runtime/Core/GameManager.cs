using System;
using UnityEngine;
using PinFootball.Gameplay;
using PinFootball.Runtime.Audio;
using PinFootball.Runtime.Monetization;
using PinFootball.Runtime.Progression;
using PinFootball.Runtime.Replay;
using PinFootball.Runtime.Systems;

namespace PinFootball.Core
{
    public enum GameState
    {
        Idle,
        MainMenu,
        PlacingFormation,
        PlayerTurn,
        WaitingHandoff,
        GoalCelebration,
        GameOver
    }

    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("References")]
        [SerializeField] private BoardSetup boardSetup;
        [SerializeField] private TurnManager turnManager;
        [SerializeField] private ScoreManager scoreManager;
        [SerializeField] private FormationManager formationManager;
        [SerializeField] private MatchSettings matchSettings;
        [SerializeField] private Coin sharedCoin;

        [Header("Settings")]
        [SerializeField] private int scoreLimit = 3;
        [SerializeField] private string startingFormation = "4-4-2";

        public GameState CurrentState { get; private set; } = GameState.Idle;
        public Coin SharedCoin => sharedCoin;

        public event Action<GameState> OnStateChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void Start()
        {
            ResolveReferences();
            boardSetup.BuildBoard();
            formationManager.PlaceFormations(boardSetup, matchSettings != null ? matchSettings.SelectedFormation : startingFormation);
            sharedCoin.ResetTo(Vector2.zero);
            CosmeticManager.Instance?.ApplySavedCosmetics(
                sharedCoin,
                ObjectLookup.All<Nail>(),
                boardSetup.transform.Find("Wooden_Field")?.GetComponent<SpriteRenderer>());
            scoreManager.Initialize(scoreLimit);
            scoreManager.OnGoalScored += HandleGoalScored;
            scoreManager.OnGameOver += HandleGameOver;
            turnManager.Initialize(sharedCoin);
            TransitionTo(GameState.MainMenu);
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;

            if (scoreManager != null)
            {
                scoreManager.OnGoalScored -= HandleGoalScored;
                scoreManager.OnGameOver -= HandleGameOver;
            }
        }

        public void TransitionTo(GameState next)
        {
            CurrentState = next;
            OnStateChanged?.Invoke(next);

            if (next == GameState.PlayerTurn)
                turnManager.BeginTurn();
        }

        public void StartMatch(GameMode mode, string formation)
        {
            ResolveReferences();
            matchSettings.Configure(mode, formation);

            boardSetup.BuildBoard();
            formationManager.PlaceFormations(boardSetup, matchSettings.SelectedFormation);
            CosmeticManager.Instance?.ApplySavedCosmetics(
                sharedCoin,
                ObjectLookup.All<Nail>(),
                boardSetup.transform.Find("Wooden_Field")?.GetComponent<SpriteRenderer>());

            scoreManager.Initialize(scoreLimit);
            sharedCoin.ResetTo(Vector2.zero);
            turnManager.Initialize(sharedCoin);
            TransitionTo(GameState.PlayerTurn);
        }

        public void HandleTurnAdvanced()
        {
            if (CurrentState == GameState.GameOver || CurrentState == GameState.GoalCelebration)
                return;

            AdvanceToNextPlayableTurn();
        }

        private void HandleGoalScored(int teamIndex)
        {
            CrowdAudioManager.Instance?.PlayGoalReaction();
            ReplayRecorder.Instance?.StopRecording();
            ProgressionManager.Instance?.RecordGoal(teamIndex);
            turnManager.SetCurrentTeam(1 - teamIndex);
            TransitionTo(GameState.GoalCelebration);
        }

        private void HandleGameOver(int winnerTeamIndex)
        {
            ProgressionManager.Instance?.RecordMatchResult(winnerTeamIndex == 0, scoreManager.GetScore(winnerTeamIndex));
            TransitionTo(GameState.GameOver);
            AdManager.Instance?.ShowMatchEndInterstitial();
        }

        public void OnFormationPlacementComplete()
        {
            if (CurrentState == GameState.PlacingFormation)
                TransitionTo(GameState.PlayerTurn);
        }

        public void OnHandoffConfirmed()
        {
            if (CurrentState == GameState.WaitingHandoff)
                TransitionTo(GameState.PlayerTurn);
        }

        public void OnCelebrationComplete()
        {
            if (CurrentState == GameState.GoalCelebration)
            {
                if (!scoreManager.IsGameOver)
                {
                    sharedCoin.ResetTo(Vector2.zero);
                    AdvanceToNextPlayableTurn();
                }
            }
        }

        private void AdvanceToNextPlayableTurn()
        {
            bool needsSameDeviceHandoff = matchSettings != null &&
                                          matchSettings.CurrentMode == GameMode.SameDeviceMultiplayer;
            TransitionTo(needsSameDeviceHandoff ? GameState.WaitingHandoff : GameState.PlayerTurn);
        }

        private void ResolveReferences()
        {
            if (boardSetup == null) boardSetup = ObjectLookup.First<BoardSetup>();
            if (turnManager == null) turnManager = ObjectLookup.First<TurnManager>();
            if (scoreManager == null) scoreManager = ObjectLookup.First<ScoreManager>();
            if (formationManager == null) formationManager = ObjectLookup.First<FormationManager>();
            if (matchSettings == null) matchSettings = ObjectLookup.First<MatchSettings>();
            if (sharedCoin == null) sharedCoin = ObjectLookup.First<Coin>();

            if (boardSetup == null) boardSetup = gameObject.AddComponent<BoardSetup>();
            if (turnManager == null) turnManager = gameObject.AddComponent<TurnManager>();
            if (scoreManager == null) scoreManager = gameObject.AddComponent<ScoreManager>();
            if (formationManager == null) formationManager = gameObject.AddComponent<FormationManager>();
            if (matchSettings == null) matchSettings = gameObject.AddComponent<MatchSettings>();
            if (sharedCoin == null) sharedCoin = GameBootstrap.CreateSharedCoin();
        }
    }
}
