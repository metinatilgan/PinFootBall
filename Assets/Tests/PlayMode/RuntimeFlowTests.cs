using System.Collections;
using NUnit.Framework;
using PinFootball.Core;
using PinFootball.Gameplay;
using PinFootball.Runtime.Auth;
using PinFootball.Runtime.Monetization;
using PinFootball.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace PinFootball.Tests
{
    public class RuntimeFlowTests
    {
        [UnitySetUp]
        public IEnumerator LoadMainScene()
        {
            yield return SceneManager.LoadSceneAsync("Main", LoadSceneMode.Single);
            yield return null;
            yield return null;
            AdManager.Instance?.RestoreAds();
        }

        [UnityTearDown]
        public IEnumerator RestoreAdState()
        {
            AdManager.Instance?.RestoreAds();
            yield return null;
        }

        [UnityTest]
        public IEnumerator BootstrapCreatesMainMenuAndRuntimeObjects()
        {
            yield return null;

            Assert.IsNotNull(GameManager.Instance);
            Assert.AreEqual(GameState.MainMenu, GameManager.Instance.CurrentState);
            Assert.IsNotNull(ObjectLookup.First<BoardSetup>());
            Assert.IsNotNull(ObjectLookup.First<TurnManager>());
            Assert.IsNotNull(ObjectLookup.First<ScoreManager>());
            Assert.IsNotNull(ObjectLookup.First<MatchSettings>());
            Assert.IsNotNull(ObjectLookup.First<AuthManager>());
            Assert.IsNotNull(ObjectLookup.First<MainMenuScreen>());
            Assert.IsNotNull(ObjectLookup.First<Coin>());
        }

        [UnityTest]
        public IEnumerator AuthManagerSignsInWithAvailableProvider()
        {
            var auth = ObjectLookup.First<AuthManager>();
            Assert.IsNotNull(auth);

            var task = auth.SignInAnonymouslyAsync();
            while (!task.IsCompleted)
                yield return null;

            Assert.IsTrue(auth.IsSignedIn);
            Assert.IsFalse(string.IsNullOrEmpty(auth.CurrentUser.UserId));
            Assert.IsFalse(string.IsNullOrEmpty(auth.ProviderName));
        }

        [UnityTest]
        public IEnumerator StartMatchGeneratesMirroredElevenPlayerFormations()
        {
            GameManager.Instance.StartMatch(GameMode.SinglePlayer, "3-5-2");
            yield return null;

            var formation = ObjectLookup.First<FormationManager>();
            Assert.IsNotNull(formation);
            Assert.AreEqual(11, formation.GetTeamNails(0).Count);
            Assert.AreEqual(11, formation.GetTeamNails(1).Count);

            for (int i = 0; i < formation.GetTeamNails(0).Count; i++)
            {
                Vector3 left = formation.GetTeamNails(0)[i].transform.position;
                Vector3 right = formation.GetTeamNails(1)[i].transform.position;
                Assert.That(left.x, Is.LessThanOrEqualTo(0f));
                Assert.That(right.x, Is.GreaterThanOrEqualTo(0f));
                Assert.That(Mathf.Abs(left.y - right.y), Is.LessThan(0.001f));
            }
        }

        [UnityTest]
        public IEnumerator SinglePlayerAdvancesTurnsWithoutHandoff()
        {
            GameManager.Instance.StartMatch(GameMode.SinglePlayer, "4-4-2");
            yield return null;

            var turnManager = ObjectLookup.First<TurnManager>();
            turnManager.RegisterCoinShot(GameManager.Instance.SharedCoin);
            turnManager.OnCoinStopped();
            yield return null;

            Assert.AreEqual(1, turnManager.CurrentTeam);
            Assert.AreEqual(GameState.PlayerTurn, GameManager.Instance.CurrentState);
            Assert.IsTrue(MatchSettings.Instance.ShouldAiControlTeam(1));
        }

        [UnityTest]
        public IEnumerator SameDeviceModeAdvancesTurnsThroughHandoff()
        {
            GameManager.Instance.StartMatch(GameMode.SameDeviceMultiplayer, "4-3-3");
            yield return null;

            var turnManager = ObjectLookup.First<TurnManager>();
            turnManager.RegisterCoinShot(GameManager.Instance.SharedCoin);
            turnManager.OnCoinStopped();
            yield return null;

            Assert.AreEqual(1, turnManager.CurrentTeam);
            Assert.AreEqual(GameState.WaitingHandoff, GameManager.Instance.CurrentState);
            Assert.IsFalse(MatchSettings.Instance.ShouldAiControlTeam(1));
        }

        [UnityTest]
        public IEnumerator InterstitialDoesNotRequestBeforeMatchEnd()
        {
            var ads = AdManager.Instance;
            Assert.IsNotNull(ads);
            int before = ads.InterstitialRequestCount;

            GameManager.Instance.StartMatch(GameMode.SinglePlayer, "4-4-2");
            yield return null;

            ObjectLookup.First<ScoreManager>().RegisterGoal(0);
            yield return null;

            Assert.AreEqual(GameState.GoalCelebration, GameManager.Instance.CurrentState);
            Assert.AreEqual(before, ads.InterstitialRequestCount);
        }

        [UnityTest]
        public IEnumerator MatchEndRequestsInterstitialWithMatchEndPlacement()
        {
            var ads = AdManager.Instance;
            Assert.IsNotNull(ads);
            int before = ads.InterstitialRequestCount;

            GameManager.Instance.StartMatch(GameMode.SinglePlayer, "4-4-2");
            yield return null;

            LogAssert.Expect(LogType.Log, "Showing Mock Interstitial Ad: MatchEndInterstitial");
            var scoreManager = ObjectLookup.First<ScoreManager>();
            scoreManager.RegisterGoal(0);
            scoreManager.RegisterGoal(0);
            scoreManager.RegisterGoal(0);
            yield return null;

            Assert.AreEqual(GameState.GameOver, GameManager.Instance.CurrentState);
            Assert.AreEqual(before + 1, ads.InterstitialRequestCount);
            Assert.AreEqual(AdPlacement.MatchEndInterstitial, ads.LastInterstitialPlacement);
        }

        [UnityTest]
        public IEnumerator MatchEndInterstitialRespectsRemoveAds()
        {
            var ads = AdManager.Instance;
            Assert.IsNotNull(ads);
            ads.DisableAds();
            int before = ads.InterstitialRequestCount;

            GameManager.Instance.StartMatch(GameMode.SinglePlayer, "4-4-2");
            yield return null;

            var scoreManager = ObjectLookup.First<ScoreManager>();
            scoreManager.RegisterGoal(1);
            scoreManager.RegisterGoal(1);
            scoreManager.RegisterGoal(1);
            yield return null;

            Assert.AreEqual(GameState.GameOver, GameManager.Instance.CurrentState);
            Assert.AreEqual(before, ads.InterstitialRequestCount);
        }
    }
}
