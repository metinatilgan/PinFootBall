using UnityEngine;
using UnityEngine.UI;
using PinFootball.Core;

namespace PinFootball.UI
{
    public class TurnSwitchScreen : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private Text teamLabel;
        [SerializeField] private Button confirmButton;

        [SerializeField] private Color team0Color = new Color(0.2f, 0.5f, 1f);
        [SerializeField] private Color team1Color = new Color(1f, 0.3f, 0.3f);

        private GameManager _gm;
        private TurnManager _tm;

        private void Start()
        {
            _gm = GameManager.Instance;
            _tm = ObjectLookup.First<TurnManager>();

            if (_gm != null) _gm.OnStateChanged += HandleStateChange;
            if (confirmButton != null)
            {
                confirmButton.onClick.RemoveListener(OnConfirm);
                confirmButton.onClick.AddListener(OnConfirm);
            }

            SetVisible(false);
        }

        private void OnDestroy()
        {
            if (_gm != null) _gm.OnStateChanged -= HandleStateChange;
            if (confirmButton != null) confirmButton.onClick.RemoveListener(OnConfirm);
        }

        private void HandleStateChange(GameState state)
        {
            if (state == GameState.WaitingHandoff)
            {
                int team = _tm != null ? _tm.CurrentTeam : 0;
                ShowHandoff(team);
            }
            else
            {
                SetVisible(false);
            }
        }

        private void ShowHandoff(int team)
        {
            SetVisible(true);
            if (teamLabel != null)
            {
                teamLabel.text = $"Pass device to\nTeam {team + 1}";
                teamLabel.color = team == 0 ? team0Color : team1Color;
            }
        }

        private void OnConfirm()
        {
            _gm?.OnHandoffConfirmed();
        }

        private void SetVisible(bool on)
        {
            if (panel != null) panel.SetActive(on);
        }

        public void Configure(GameObject rootPanel, Text label, Button button)
        {
            panel = rootPanel;
            teamLabel = label;
            confirmButton = button;
            if (confirmButton != null)
            {
                confirmButton.onClick.RemoveListener(OnConfirm);
                confirmButton.onClick.AddListener(OnConfirm);
            }
            SetVisible(false);
        }
    }
}
