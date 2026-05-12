using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using PinFootball.Core;

namespace PinFootball.UI
{
    public class GoalCelebrationScreen : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private Text goalText;
        [SerializeField] private float displayDuration = 2.5f;

        private GameManager _gm;
        private ScoreManager _sm;

        private void Start()
        {
            _gm = GameManager.Instance;
            _sm = ObjectLookup.First<ScoreManager>();

            if (_gm != null) _gm.OnStateChanged += HandleStateChange;
            if (_sm != null) _sm.OnGoalScored += HandleGoalScored;

            SetVisible(false);
        }

        private void OnDestroy()
        {
            if (_gm != null) _gm.OnStateChanged -= HandleStateChange;
            if (_sm != null) _sm.OnGoalScored -= HandleGoalScored;
        }

        private void HandleGoalScored(int teamIndex)
        {
            if (goalText != null)
                goalText.text = $"GOAL!\nTeam {teamIndex + 1} scores!";
        }

        private void HandleStateChange(GameState state)
        {
            if (state == GameState.GoalCelebration)
                StartCoroutine(ShowAndDismiss());
            else
                SetVisible(false);
        }

        private IEnumerator ShowAndDismiss()
        {
            SetVisible(true);
            yield return new WaitForSeconds(displayDuration);
            SetVisible(false);
            _gm?.OnCelebrationComplete();
        }

        private void SetVisible(bool on)
        {
            if (panel != null) panel.SetActive(on);
        }

        public void Configure(GameObject rootPanel, Text text)
        {
            panel = rootPanel;
            goalText = text;
            SetVisible(false);
        }
    }
}
