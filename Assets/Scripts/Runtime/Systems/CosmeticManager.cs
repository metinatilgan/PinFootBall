using System.Linq;
using PinFootball.Gameplay;
using PinFootball.Runtime.Progression;
using UnityEngine;

namespace PinFootball.Runtime.Systems
{
    public class CosmeticManager : MonoBehaviour
    {
        public static CosmeticManager Instance { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public void ApplySavedCosmetics(Coin coin, Nail[] nails, SpriteRenderer boardRenderer = null)
        {
            var save = ProgressionManager.Instance != null ? ProgressionManager.Instance.Data : new UserSaveData();
            ApplyCoinSkin(coin, save.selectedCoinSkinId);
            ApplyCoinSize(coin, save.selectedCoinRadius);
            ApplyNailSkin(nails, save.selectedNailSkinId);
            ApplyBoardTheme(boardRenderer, save.selectedBoardThemeId);
        }

        public void ApplyCoinSkin(Coin coin, string skinId)
        {
            if (coin == null) return;
            var definition = CosmeticCatalog.CoinSkins.FirstOrDefault(c => c.id == skinId);
            var renderer = coin.GetComponent<SpriteRenderer>();
            if (renderer != null && !string.IsNullOrEmpty(definition.id))
                renderer.color = definition.fallbackColor;
        }

        public void ApplyCoinSize(Coin coin, float radius)
        {
            if (coin == null) return;
            coin.SetSize(radius);
        }

        public void ApplyNailSkin(Nail[] nails, string skinId)
        {
            if (nails == null) return;
            var definition = CosmeticCatalog.NailSkins.FirstOrDefault(c => c.id == skinId);
            if (string.IsNullOrEmpty(definition.id)) return;

            foreach (var nail in nails)
            {
                if (nail == null) continue;
                var renderer = nail.GetComponent<SpriteRenderer>();
                if (renderer != null)
                    renderer.color = Color.Lerp(renderer.color, definition.fallbackColor, 0.68f);
            }
        }

        public void ApplyBoardTheme(SpriteRenderer boardRenderer, string themeId)
        {
            if (boardRenderer == null) return;
            var definition = CosmeticCatalog.BoardThemes.FirstOrDefault(c => c.id == themeId);
            if (!string.IsNullOrEmpty(definition.id))
                boardRenderer.color = definition.fallbackColor;
        }
    }
}
