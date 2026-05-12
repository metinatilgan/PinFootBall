using System;
using UnityEngine;

namespace PinFootball.Core
{
    public enum GameMode
    {
        SinglePlayer,
        SameDeviceMultiplayer,
        NetworkMultiplayer
    }

    public class MatchSettings : MonoBehaviour
    {
        public static MatchSettings Instance { get; private set; }

        [SerializeField] private GameMode currentMode = GameMode.SinglePlayer;
        [SerializeField] private string selectedFormation = "4-4-2";
        [SerializeField] private int aiTeamIndex = 1;

        public GameMode CurrentMode => currentMode;
        public string SelectedFormation => selectedFormation;
        public int AiTeamIndex => aiTeamIndex;
        public bool IsSinglePlayer => currentMode == GameMode.SinglePlayer;

        public event Action<GameMode> OnModeChanged;
        public event Action<string> OnFormationChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public void Configure(GameMode mode, string formation)
        {
            SetMode(mode);
            SetFormation(formation);
        }

        public void SetMode(GameMode mode)
        {
            if (currentMode == mode) return;
            currentMode = mode;
            OnModeChanged?.Invoke(currentMode);
        }

        public void SetFormation(string formation)
        {
            if (string.IsNullOrWhiteSpace(formation))
                formation = "4-4-2";

            if (selectedFormation == formation) return;
            selectedFormation = formation;
            OnFormationChanged?.Invoke(selectedFormation);
        }

        public bool ShouldAiControlTeam(int teamIndex)
        {
            return currentMode == GameMode.SinglePlayer && teamIndex == aiTeamIndex;
        }
    }
}
