using System;
using System.Collections.Generic;
using PinFootball.Runtime.Monetization;
using PinFootball.Runtime.Progression;
using PinFootball.Runtime.Systems;
using UnityEngine;
using UnityEngine.UI;

namespace PinFootball.UI
{
    // Procedurally-built shop overlay. Top of the panel shows the player's coin balance, Restore,
    // and Close. Middle stack is the IAP catalog (Remove Ads + coin packs). Bottom block is the
    // cosmetic tab strip + the items list for the currently selected tab.
    public class StoreScreen : MonoBehaviour
    {
        private GameObject _panel;
        private Text _titleLabel;
        private Text _coinBalanceLabel;
        private Text _statusLabel;
        private Button _closeButton;
        private Button _restoreButton;

        private readonly List<ProductRow> _productRows = new List<ProductRow>();
        private readonly Dictionary<CosmeticKind, Button> _tabButtons = new Dictionary<CosmeticKind, Button>();
        private RectTransform _itemsContainer;

        private CosmeticKind _activeTab = CosmeticKind.CoinSkin;
        private readonly List<GameObject> _activeItemRows = new List<GameObject>();

        private struct ProductRow
        {
            public string ProductId;
            public Button Button;
            public Text NameLabel;
            public Text PriceLabel;
        }

        public void Configure(
            GameObject rootPanel,
            Text title,
            Text coinBalance,
            Text status,
            Button close,
            Button restore,
            RectTransform itemsContainer,
            Dictionary<CosmeticKind, Button> tabButtons,
            List<(string productId, Button button, Text nameLabel, Text priceLabel)> productRows)
        {
            _panel = rootPanel;
            _titleLabel = title;
            _coinBalanceLabel = coinBalance;
            _statusLabel = status;
            _closeButton = close;
            _restoreButton = restore;
            _itemsContainer = itemsContainer;

            _tabButtons.Clear();
            foreach (var pair in tabButtons)
                _tabButtons[pair.Key] = pair.Value;

            _productRows.Clear();
            foreach (var row in productRows)
                _productRows.Add(new ProductRow { ProductId = row.productId, Button = row.button, NameLabel = row.nameLabel, PriceLabel = row.priceLabel });

            WireButtons();
            SetVisible(false);
        }

        private void Start()
        {
            SubscribeChangeEvents();
            Refresh();
        }

        private void OnDestroy()
        {
            UnsubscribeChangeEvents();
            UnwireButtons();
        }

        public void Open()
        {
            SetVisible(true);
            Refresh();
        }

        public void Close()
        {
            SetVisible(false);
        }

        private void WireButtons()
        {
            if (_closeButton != null) _closeButton.onClick.AddListener(Close);
            if (_restoreButton != null) _restoreButton.onClick.AddListener(OnRestoreClicked);

            foreach (ProductRow row in _productRows)
                if (row.Button != null)
                    row.Button.onClick.AddListener(() => OnBuyClicked(row.ProductId));

            foreach (KeyValuePair<CosmeticKind, Button> entry in _tabButtons)
                if (entry.Value != null)
                    entry.Value.onClick.AddListener(() => SelectTab(entry.Key));
        }

        private void UnwireButtons()
        {
            if (_closeButton != null) _closeButton.onClick.RemoveAllListeners();
            if (_restoreButton != null) _restoreButton.onClick.RemoveAllListeners();
            foreach (ProductRow row in _productRows)
                if (row.Button != null)
                    row.Button.onClick.RemoveAllListeners();
            foreach (KeyValuePair<CosmeticKind, Button> entry in _tabButtons)
                if (entry.Value != null)
                    entry.Value.onClick.RemoveAllListeners();
        }

        private void SubscribeChangeEvents()
        {
            if (ProgressionManager.Instance != null)
                ProgressionManager.Instance.OnDataChanged += HandleDataChanged;
            if (PurchaseManager.Instance != null)
                PurchaseManager.Instance.OnPurchaseProcessed += HandlePurchaseProcessed;
        }

        private void UnsubscribeChangeEvents()
        {
            if (ProgressionManager.Instance != null)
                ProgressionManager.Instance.OnDataChanged -= HandleDataChanged;
            if (PurchaseManager.Instance != null)
                PurchaseManager.Instance.OnPurchaseProcessed -= HandlePurchaseProcessed;
        }

        private void HandleDataChanged() => Refresh();

        private void HandlePurchaseProcessed(PurchaseResult result)
        {
            if (_statusLabel == null) return;
            if (result.Success)
                _statusLabel.text = "Purchase successful.";
            else if (result.Outcome == PurchaseOutcome.UserCancelled)
                _statusLabel.text = string.Empty;
            else
                _statusLabel.text = $"Purchase failed: {result.Error}";
        }

        private async void OnBuyClicked(string productId)
        {
            if (PurchaseManager.Instance == null) return;
            SetStatus("Processing purchase...");
            try
            {
                PurchaseResult result = await PurchaseManager.Instance.PurchaseAsync(productId);
                if (!result.Success && result.Outcome != PurchaseOutcome.UserCancelled)
                    SetStatus($"Purchase failed: {result.Error}");
            }
            catch (Exception ex)
            {
                SetStatus($"Purchase error: {ex.GetBaseException().Message}");
            }
        }

        private async void OnRestoreClicked()
        {
            if (PurchaseManager.Instance == null) return;
            SetStatus("Restoring purchases...");
            try
            {
                await PurchaseManager.Instance.RestorePurchasesAsync();
                SetStatus("Restore completed.");
            }
            catch (Exception ex)
            {
                SetStatus($"Restore error: {ex.GetBaseException().Message}");
            }
        }

        private void SelectTab(CosmeticKind kind)
        {
            _activeTab = kind;
            RefreshTabsHighlight();
            BuildCosmeticList();
        }

        private void Refresh()
        {
            RefreshCoinBalance();
            RefreshProductRows();
            RefreshTabsHighlight();
            BuildCosmeticList();
        }

        private void RefreshCoinBalance()
        {
            if (_coinBalanceLabel == null) return;
            int coins = ProgressionManager.Instance != null ? ProgressionManager.Instance.Data.coins : 0;
            _coinBalanceLabel.text = $"Coins: {coins}";
        }

        private void RefreshProductRows()
        {
            if (PurchaseManager.Instance == null) return;
            foreach (ProductRow row in _productRows)
            {
                if (row.Button == null) continue;
                ProductDisplay display = PurchaseManager.Instance.GetDisplay(row.ProductId);
                if (row.NameLabel != null) row.NameLabel.text = display.DisplayName;
                if (row.PriceLabel != null) row.PriceLabel.text = display.IsOwned ? "Owned" : display.LocalizedPrice;
                row.Button.interactable = !display.IsOwned;
            }
        }

        private void RefreshTabsHighlight()
        {
            foreach (KeyValuePair<CosmeticKind, Button> entry in _tabButtons)
            {
                if (entry.Value == null) continue;
                var colors = entry.Value.colors;
                bool active = entry.Key == _activeTab;
                colors.normalColor = active ? new Color(0.96f, 0.78f, 0.28f, 1f) : new Color(0.30f, 0.30f, 0.32f, 1f);
                colors.highlightedColor = colors.normalColor;
                colors.selectedColor = colors.normalColor;
                colors.pressedColor = active ? new Color(0.82f, 0.62f, 0.18f, 1f) : new Color(0.42f, 0.42f, 0.46f, 1f);
                entry.Value.colors = colors;
                Text label = entry.Value.GetComponentInChildren<Text>();
                if (label != null) label.color = active ? new Color(0.05f, 0.04f, 0.02f) : new Color(0.92f, 0.92f, 0.92f);
            }
        }

        private void BuildCosmeticList()
        {
            if (_itemsContainer == null) return;

            for (int i = _activeItemRows.Count - 1; i >= 0; i--)
            {
                if (_activeItemRows[i] != null)
                    Destroy(_activeItemRows[i]);
            }
            _activeItemRows.Clear();

            CosmeticDefinition[] definitions = GetDefinitionsForTab(_activeTab);
            float rowHeight = 36f;
            float spacing = 6f;
            for (int i = 0; i < definitions.Length; i++)
            {
                CosmeticDefinition def = definitions[i];
                GameObject row = CreateCosmeticRow(def, i, rowHeight, spacing);
                _activeItemRows.Add(row);
            }
        }

        private GameObject CreateCosmeticRow(CosmeticDefinition def, int index, float rowHeight, float spacing)
        {
            var rowGo = new GameObject($"CosmeticRow_{def.id}", typeof(RectTransform));
            rowGo.transform.SetParent(_itemsContainer, false);
            var rect = rowGo.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -(index * (rowHeight + spacing)));
            rect.sizeDelta = new Vector2(0f, rowHeight);

            var bg = rowGo.AddComponent<Image>();
            bool isUnlocked = ProgressionManager.Instance != null && ProgressionManager.Instance.IsUnlocked(def.id);
            bool isSelected = ProgressionManager.Instance != null && ProgressionManager.Instance.GetSelected(def.kind) == def.id;
            bg.color = isSelected ? new Color(0.18f, 0.32f, 0.18f, 0.88f) : (isUnlocked ? new Color(0.16f, 0.16f, 0.20f, 0.85f) : new Color(0.12f, 0.12f, 0.14f, 0.85f));

            CreateLabel(rowGo.transform, "Name", def.displayName, new Vector2(0.02f, 0f), new Vector2(0.55f, 1f), TextAnchor.MiddleLeft, 18);

            string statusText;
            if (isSelected) statusText = "Active";
            else if (isUnlocked) statusText = "Tap to Equip";
            else statusText = def.softCurrencyCost > 0 ? $"Unlock — {def.softCurrencyCost}c" : "Free";

            Text statusLabel = CreateLabel(rowGo.transform, "Status", statusText, new Vector2(0.55f, 0f), new Vector2(0.98f, 1f), TextAnchor.MiddleRight, 16);
            statusLabel.color = isSelected ? new Color(0.7f, 1f, 0.7f) : (isUnlocked ? new Color(0.96f, 0.96f, 0.96f) : new Color(0.78f, 0.78f, 0.82f));

            var button = rowGo.AddComponent<Button>();
            button.targetGraphic = bg;
            CosmeticDefinition captured = def;
            button.onClick.AddListener(() => OnCosmeticClicked(captured));

            return rowGo;
        }

        private void OnCosmeticClicked(CosmeticDefinition def)
        {
            if (ProgressionManager.Instance == null) return;

            if (!ProgressionManager.Instance.IsUnlocked(def.id))
            {
                if (def.softCurrencyCost == 0)
                {
                    // Free cosmetic — treat as already unlocked, but UnlockTheme would refuse with cost 0
                    // because it checks the list; if not present, add it manually via UnlockTheme(0).
                }

                bool unlocked = ProgressionManager.Instance.UnlockTheme(def.id, def.softCurrencyCost);
                if (!unlocked)
                {
                    SetStatus($"Not enough coins to unlock {def.displayName}.");
                    return;
                }

                ProgressionManager.Instance.SelectCosmetic(def.kind, def.id);
                SetStatus($"Unlocked & equipped {def.displayName}.");
                return;
            }

            bool changed = ProgressionManager.Instance.SelectCosmetic(def.kind, def.id);
            if (changed)
                SetStatus($"Equipped {def.displayName}.");
        }

        private static CosmeticDefinition[] GetDefinitionsForTab(CosmeticKind kind)
        {
            switch (kind)
            {
                case CosmeticKind.CoinSkin: return CosmeticCatalog.CoinSkins;
                case CosmeticKind.NailSkin: return CosmeticCatalog.NailSkins;
                case CosmeticKind.BoardTheme: return CosmeticCatalog.BoardThemes;
                default: return Array.Empty<CosmeticDefinition>();
            }
        }

        private void SetStatus(string text)
        {
            if (_statusLabel != null) _statusLabel.text = text ?? string.Empty;
        }

        private void SetVisible(bool visible)
        {
            if (_panel != null) _panel.SetActive(visible);
        }

        private static Text CreateLabel(Transform parent, string name, string value, Vector2 anchorMin, Vector2 anchorMax, TextAnchor alignment, int fontSize)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var text = go.AddComponent<Text>();
            text.text = value;
            text.alignment = alignment;
            text.fontSize = fontSize;
            text.color = Color.white;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return text;
        }
    }
}
