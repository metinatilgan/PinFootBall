using System.Collections.Generic;
using PinFootball.Gameplay;
using PinFootball.Input;
using PinFootball.Runtime.Auth;
using PinFootball.Runtime.Audio;
using PinFootball.Runtime.Backend;
using PinFootball.Runtime.Monetization;
using PinFootball.Runtime.Progression;
using PinFootball.Runtime.Replay;
using PinFootball.Runtime.Systems;
using PinFootball.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PinFootball.Core
{
    public static class GameBootstrap
    {
        private const float CoinRadius = 0.22f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void RegisterSceneBootstrap()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void BootstrapRuntime()
        {
            EnsureRuntime();
        }

        private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            EnsureRuntime();
        }

        private static void EnsureRuntime()
        {
            if (ObjectLookup.First<GameManager>() != null)
                return;

            EnsureCamera();
            EnsureEventSystem();

            var root = new GameObject("PinFootball_Runtime");

            var board = new GameObject("Board").AddComponent<BoardSetup>();
            board.transform.SetParent(root.transform);

            var formation = new GameObject("FormationManager").AddComponent<FormationManager>();
            formation.transform.SetParent(root.transform);

            var coin = CreateSharedCoin();
            coin.transform.SetParent(root.transform);

            var turn = root.AddComponent<TurnManager>();
            root.AddComponent<ScoreManager>();
            root.AddComponent<MatchSettings>();
            root.AddComponent<GameManager>();

            CreateInputAndGameplay(root.transform, turn);
            CreateServices(root.transform);
            CreateHud();
        }

        public static Coin CreateSharedCoin()
        {
            var go = new GameObject("Shared_Coin");
            go.layer = LayerMask.NameToLayer("Coin");
            go.tag = "Coin";
            go.transform.position = Vector3.zero;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = BoardSetup.CreateCircleSprite(96);
            sr.color = new Color(0.86f, 0.79f, 0.58f);
            sr.sortingLayerName = "Gameplay";
            sr.sortingOrder = 8;

            var collider = go.AddComponent<CircleCollider2D>();
            collider.radius = 0.5f;
            collider.sharedMaterial = new PhysicsMaterial2D("CoinBounce")
            {
                bounciness = 0.86f,
                friction = 0.08f
            };

            var rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.drag = 1.2f;
            rb.angularDrag = 2.2f;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;

            var coin = go.AddComponent<Coin>();
            coin.SetSize(CoinRadius);
            return coin;
        }

        private static void CreateInputAndGameplay(Transform parent, TurnManager turnManager)
        {
            var go = new GameObject("Input_Shooting_AI");
            go.transform.SetParent(parent);

            var input = go.AddComponent<InputHandler>();
            var line = go.AddComponent<LineRenderer>();
            line.material = new Material(Shader.Find("Sprites/Default"));
            line.startColor = new Color(1f, 0.93f, 0.52f, 0.92f);
            line.endColor = new Color(1f, 0.35f, 0.22f, 0.45f);
            line.sortingLayerName = "Effects";
            line.sortingOrder = 20;

            var predictor = go.AddComponent<TrajectoryPredictor>();
            predictor.Configure(CoinRadius, LayerMask.GetMask("Wall", "Nail"));
            var shooter = go.AddComponent<ShootController>();
            shooter.Configure(input, turnManager, predictor);

            go.AddComponent<AIController>();
        }

        private static void CreateServices(Transform parent)
        {
            var services = ObjectLookup.First<AdManager>() != null
                ? ObjectLookup.First<AdManager>().gameObject
                : new GameObject("Runtime_Services");

            if (services.transform.parent != null)
                services.transform.SetParent(null);

            if (services.GetComponent<AdManager>() == null)
                services.AddComponent<AdManager>();
            if (services.GetComponent<PurchaseManager>() == null)
                services.AddComponent<PurchaseManager>();
            if (services.GetComponent<EntitlementSyncManager>() == null)
                services.AddComponent<EntitlementSyncManager>();
            if (services.GetComponent<AuthManager>() == null)
                services.AddComponent<AuthManager>();
            if (services.GetComponent<ProgressionManager>() == null)
                services.AddComponent<ProgressionManager>();
            if (services.GetComponent<ReplayRecorder>() == null)
                services.AddComponent<ReplayRecorder>();
            if (services.GetComponent<CosmeticManager>() == null)
                services.AddComponent<CosmeticManager>();

            var crowd = services.GetComponent<CrowdAudioManager>() ?? services.AddComponent<CrowdAudioManager>();
            if (crowd.ambientSource == null)
                crowd.ambientSource = services.AddComponent<AudioSource>();
            if (crowd.reactionSource == null)
                crowd.reactionSource = services.AddComponent<AudioSource>();
            crowd.ambientSource.playOnAwake = false;
            crowd.reactionSource.playOnAwake = false;
        }

        private static void CreateHud()
        {
            var canvasGo = new GameObject("HUD_Canvas", typeof(RectTransform));
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1f;
            canvasGo.AddComponent<GraphicRaycaster>();

            var score0 = CreateText(canvasGo.transform, "Team0Score", "0", new Vector2(88f, -44f), TextAnchor.MiddleLeft, 34);
            var score1 = CreateText(canvasGo.transform, "Team1Score", "0", new Vector2(-88f, -44f), TextAnchor.MiddleRight, 34);
            Anchor(score0.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f));
            Anchor(score1.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f));

            var turn = CreateText(canvasGo.transform, "TurnLabel", "Team 1's Turn", new Vector2(0f, -42f), TextAnchor.MiddleCenter, 24);
            Anchor(turn.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));

            var hud = canvasGo.AddComponent<GameHUD>();
            hud.Configure(score0, score1, turn);

            CreatePowerIndicator(canvasGo.transform);
            CreateTurnSwitch(canvasGo.transform);
            CreateGoalPanel(canvasGo.transform);
            CreateMainMenu(canvasGo.transform);
            CreateStore(canvasGo.transform);
        }

        private static StoreScreen _storeScreen;

        private static void CreateStore(Transform parent)
        {
            var panel = CreateOverlayPanel(parent, "StorePanel", new Color(0.04f, 0.05f, 0.07f, 0.96f));
            panel.SetActive(false);

            var title = CreateText(panel.transform, "StoreTitle", "Store", new Vector2(0f, 320f), TextAnchor.MiddleCenter, 32);
            title.rectTransform.sizeDelta = new Vector2(360f, 48f);

            var coinBalance = CreateText(panel.transform, "CoinBalance", "Coins: 0", new Vector2(-200f, 320f), TextAnchor.MiddleLeft, 20);
            coinBalance.rectTransform.sizeDelta = new Vector2(240f, 36f);

            var close = CreateButton(panel.transform, "CloseButton", "Close", new Vector2(260f, 320f), new Vector2(120f, 36f), new Color(0.72f, 0.72f, 0.74f, 1f), 18);

            var status = CreateText(panel.transform, "StoreStatus", string.Empty, new Vector2(0f, 280f), TextAnchor.MiddleCenter, 16);
            status.rectTransform.sizeDelta = new Vector2(720f, 28f);
            status.color = new Color(0.82f, 0.92f, 0.78f);

            // IAP rows
            var productRows = new List<(string, Button, Text, Text)>();
            string[] productOrder =
            {
                PurchaseCatalog.RemoveAdsProductId,
                PurchaseCatalog.CoinsSmallProductId,
                PurchaseCatalog.CoinsMediumProductId,
                PurchaseCatalog.CoinsLargeProductId,
            };

            float topY = 230f;
            float rowSpacing = 50f;
            for (int i = 0; i < productOrder.Length; i++)
            {
                float y = topY - i * rowSpacing;
                Text nameLabel = CreateText(panel.transform, $"ProductName_{i}", "—", new Vector2(-180f, y), TextAnchor.MiddleLeft, 18);
                nameLabel.rectTransform.sizeDelta = new Vector2(360f, 38f);

                Text priceLabel = CreateText(panel.transform, $"ProductPrice_{i}", "—", new Vector2(60f, y), TextAnchor.MiddleCenter, 18);
                priceLabel.rectTransform.sizeDelta = new Vector2(120f, 38f);

                Button buyButton = CreateButton(panel.transform, $"BuyButton_{i}", "Buy", new Vector2(220f, y), new Vector2(140f, 40f), new Color(0.18f, 0.74f, 0.45f, 1f), 18);
                productRows.Add((productOrder[i], buyButton, nameLabel, priceLabel));
            }

            var restore = CreateButton(panel.transform, "RestoreButton", "Restore Purchases", new Vector2(0f, 10f), new Vector2(260f, 36f), new Color(0.62f, 0.62f, 0.66f, 1f), 16);

            // Tabs
            float tabY = -40f;
            var tabButtons = new Dictionary<CosmeticKind, Button>
            {
                [CosmeticKind.CoinSkin] = CreateButton(panel.transform, "TabCoinSkins", "Coin Skins", new Vector2(-200f, tabY), new Vector2(180f, 38f), new Color(0.30f, 0.30f, 0.32f, 1f), 16),
                [CosmeticKind.NailSkin] = CreateButton(panel.transform, "TabNailSkins", "Nail Skins", new Vector2(0f, tabY), new Vector2(180f, 38f), new Color(0.30f, 0.30f, 0.32f, 1f), 16),
                [CosmeticKind.BoardTheme] = CreateButton(panel.transform, "TabBoards", "Boards", new Vector2(200f, tabY), new Vector2(180f, 38f), new Color(0.30f, 0.30f, 0.32f, 1f), 16),
            };

            // Items container (cosmetics list)
            var itemsGo = new GameObject("ItemsContainer", typeof(RectTransform));
            itemsGo.transform.SetParent(panel.transform, false);
            var itemsRect = itemsGo.GetComponent<RectTransform>();
            itemsRect.anchorMin = new Vector2(0.5f, 0.5f);
            itemsRect.anchorMax = new Vector2(0.5f, 0.5f);
            itemsRect.pivot = new Vector2(0.5f, 1f);
            itemsRect.anchoredPosition = new Vector2(0f, -75f);
            itemsRect.sizeDelta = new Vector2(720f, 360f);

            _storeScreen = parent.gameObject.AddComponent<StoreScreen>();
            _storeScreen.Configure(panel, title, coinBalance, status, close, restore, itemsRect, tabButtons, productRows);
        }

        public static StoreScreen StoreScreenInstance => _storeScreen;

        private static void CreateMainMenu(Transform parent)
        {
            var panel = CreateOverlayPanel(parent, "MainMenuPanel", new Color(0.025f, 0.028f, 0.032f, 0.94f));

            var title = CreateText(panel.transform, "Title", "Pin Football", new Vector2(0f, 178f), TextAnchor.MiddleCenter, 44);
            title.rectTransform.sizeDelta = new Vector2(420f, 72f);

            var authStatus = CreateText(panel.transform, "AuthStatusLabel", "Signing in...", new Vector2(0f, 116f), TextAnchor.MiddleCenter, 18);
            authStatus.rectTransform.sizeDelta = new Vector2(420f, 34f);

            var signIn = CreateButton(panel.transform, "SignInButton", "Sign In", new Vector2(0f, 76f));

            var formation = CreateText(panel.transform, "FormationLabel", "Formation: 4-4-2", new Vector2(0f, 28f), TextAnchor.MiddleCenter, 24);
            formation.rectTransform.sizeDelta = new Vector2(360f, 42f);

            var nextFormation = CreateButton(panel.transform, "NextFormationButton", "Change", new Vector2(0f, -18f));
            var singlePlayer = CreateButton(panel.transform, "SinglePlayerButton", "Single Player", new Vector2(0f, -76f));
            var sameDevice = CreateButton(panel.transform, "SameDeviceButton", "Same Device", new Vector2(0f, -134f));
            var network = CreateButton(panel.transform, "NetworkButton", "2 iPhone", new Vector2(0f, -192f));

            var compactSize = new Vector2(150f, 38f);
            var signOut = CreateButton(panel.transform, "SignOutButton", "Sign Out", new Vector2(-82f, -244f), compactSize, new Color(0.72f, 0.72f, 0.74f, 1f), 18);
            var deleteAccount = CreateButton(panel.transform, "DeleteAccountButton", "Delete Account", new Vector2(82f, -244f), compactSize, new Color(0.82f, 0.32f, 0.28f, 1f), 18);

            var linkApple = CreateButton(panel.transform, "LinkAppleButton", "Link Apple", new Vector2(-110f, -296f), new Vector2(190f, 40f), new Color(0.08f, 0.09f, 0.11f, 1f), 16);
            Text linkAppleLabel = linkApple.GetComponentInChildren<Text>();
            if (linkAppleLabel != null) linkAppleLabel.color = new Color(0.96f, 0.96f, 0.96f);

            var storeLauncher = CreateButton(panel.transform, "StoreButton", "Store", new Vector2(110f, -296f), new Vector2(190f, 40f), new Color(0.18f, 0.55f, 0.78f, 1f), 18);

            var screen = parent.gameObject.AddComponent<MainMenuScreen>();
            screen.Configure(panel, title, authStatus, signIn, formation, nextFormation, singlePlayer, sameDevice, network, signOut, deleteAccount, linkApple, storeLauncher);
        }

        private static void CreatePowerIndicator(Transform parent)
        {
            var sliderGo = new GameObject("ShotPower", typeof(RectTransform));
            sliderGo.transform.SetParent(parent, false);
            var rt = sliderGo.GetComponent<RectTransform>();
            Anchor(rt, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f));
            rt.anchoredPosition = new Vector2(0f, 54f);
            rt.sizeDelta = new Vector2(260f, 18f);

            var slider = sliderGo.AddComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.interactable = false;

            var bg = CreateImage(sliderGo.transform, "Background", new Color(0f, 0f, 0f, 0.32f));
            Stretch(bg.rectTransform);
            slider.targetGraphic = bg;

            var fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.transform.SetParent(sliderGo.transform, false);
            var fillAreaRt = fillArea.GetComponent<RectTransform>();
            Stretch(fillAreaRt);

            var fill = CreateImage(fillArea.transform, "Fill", new Color(0.28f, 0.9f, 0.42f, 0.95f));
            Stretch(fill.rectTransform);
            slider.fillRect = fill.rectTransform;

            var indicator = parent.gameObject.AddComponent<PowerIndicator>();
            indicator.Configure(ObjectLookup.First<InputHandler>(), slider, fill);
        }

        private static void CreateTurnSwitch(Transform parent)
        {
            var panel = CreateOverlayPanel(parent, "TurnSwitchPanel", new Color(0.02f, 0.025f, 0.03f, 0.82f));
            var label = CreateText(panel.transform, "TurnSwitchLabel", "Pass device", Vector2.zero, TextAnchor.MiddleCenter, 34);
            Stretch(label.rectTransform);

            var button = CreateButton(panel.transform, "ContinueButton", "Continue", new Vector2(0f, -96f));
            var screen = parent.gameObject.AddComponent<TurnSwitchScreen>();
            screen.Configure(panel, label, button);
        }

        private static void CreateGoalPanel(Transform parent)
        {
            var panel = CreateOverlayPanel(parent, "GoalPanel", new Color(0.02f, 0.025f, 0.03f, 0.7f));
            var label = CreateText(panel.transform, "GoalText", "GOAL!", Vector2.zero, TextAnchor.MiddleCenter, 42);
            Stretch(label.rectTransform);
            var screen = parent.gameObject.AddComponent<GoalCelebrationScreen>();
            screen.Configure(panel, label);
        }

        private static GameObject CreateOverlayPanel(Transform parent, string name, Color color)
        {
            var panel = new GameObject(name, typeof(RectTransform));
            panel.transform.SetParent(parent, false);
            var image = panel.AddComponent<Image>();
            image.color = color;
            Stretch(panel.GetComponent<RectTransform>());
            return panel;
        }

        private static Button CreateButton(Transform parent, string name, string label, Vector2 position)
        {
            return CreateButton(parent, name, label, position, new Vector2(180f, 46f), new Color(0.94f, 0.78f, 0.28f, 1f), 22);
        }

        private static Button CreateButton(Transform parent, string name, string label, Vector2 position, Vector2 size, Color color, int fontSize)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = size;
            rt.anchoredPosition = position;

            var image = go.AddComponent<Image>();
            image.color = color;

            var button = go.AddComponent<Button>();
            button.targetGraphic = image;

            var text = CreateText(go.transform, "Label", label, Vector2.zero, TextAnchor.MiddleCenter, fontSize);
            Stretch(text.rectTransform);
            text.color = new Color(0.07f, 0.05f, 0.03f);
            return button;
        }

        private static Text CreateText(Transform parent, string name, string value, Vector2 position, TextAnchor alignment, int size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(320f, 64f);
            rect.anchoredPosition = position;

            var text = go.AddComponent<Text>();
            text.text = value;
            text.alignment = alignment;
            text.fontSize = size;
            text.color = Color.white;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return text;
        }

        private static Image CreateImage(Transform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.color = color;
            return image;
        }

        private static void EnsureCamera()
        {
            if (Camera.main != null)
            {
                if (ObjectLookup.First<AudioListener>() == null)
                    Camera.main.gameObject.AddComponent<AudioListener>();
                return;
            }

            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            var camera = go.AddComponent<Camera>();
            go.AddComponent<AudioListener>();
            camera.orthographic = true;
            camera.orthographicSize = 5.35f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.06f, 0.07f, 0.08f);
            go.transform.position = new Vector3(0f, 0f, -10f);
        }

        private static void EnsureEventSystem()
        {
            if (ObjectLookup.First<EventSystem>() != null) return;
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            go.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            go.AddComponent<StandaloneInputModule>();
#endif
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void Anchor(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
        }
    }
}
