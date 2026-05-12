using System;
using PinFootball.Runtime.Systems;
using UnityEngine;

namespace PinFootball.Runtime.Progression
{
    public class ProgressionManager : MonoBehaviour
    {
        public static ProgressionManager Instance { get; private set; }

        private UserSaveData _currentData;

        public UserSaveData Data => _currentData;

        public event Action OnDataChanged;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
                _currentData = SaveSystem.Load();
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public void AddCoins(int amount)
        {
            if (amount <= 0) return;
            _currentData.coins += amount;
            Persist();
        }

        public bool IsUnlocked(string cosmeticId)
        {
            if (string.IsNullOrEmpty(cosmeticId)) return false;
            return _currentData.unlockedThemeIds.Contains(cosmeticId);
        }

        // Generic cosmetic unlock (board theme, coin skin, nail skin). Returns true if the player
        // had enough coins and the cosmetic was newly unlocked. Already-owned cosmetics return false.
        public bool UnlockTheme(string themeId, int cost)
        {
            if (string.IsNullOrEmpty(themeId)) return false;
            if (_currentData.unlockedThemeIds.Contains(themeId)) return false;
            if (_currentData.coins < cost) return false;

            _currentData.coins -= cost;
            _currentData.unlockedThemeIds.Add(themeId);
            Persist();
            return true;
        }

        // Equips a cosmetic. Returns false if the cosmetic isn't unlocked yet.
        public bool SelectCosmetic(CosmeticKind kind, string cosmeticId)
        {
            if (string.IsNullOrEmpty(cosmeticId)) return false;
            if (!_currentData.unlockedThemeIds.Contains(cosmeticId)) return false;

            switch (kind)
            {
                case CosmeticKind.CoinSkin:
                    if (_currentData.selectedCoinSkinId == cosmeticId) return false;
                    _currentData.selectedCoinSkinId = cosmeticId;
                    break;
                case CosmeticKind.NailSkin:
                    if (_currentData.selectedNailSkinId == cosmeticId) return false;
                    _currentData.selectedNailSkinId = cosmeticId;
                    break;
                case CosmeticKind.BoardTheme:
                    if (_currentData.selectedBoardThemeId == cosmeticId) return false;
                    _currentData.selectedBoardThemeId = cosmeticId;
                    break;
                default:
                    return false;
            }

            Persist();
            return true;
        }

        public string GetSelected(CosmeticKind kind)
        {
            switch (kind)
            {
                case CosmeticKind.CoinSkin: return _currentData.selectedCoinSkinId;
                case CosmeticKind.NailSkin: return _currentData.selectedNailSkinId;
                case CosmeticKind.BoardTheme: return _currentData.selectedBoardThemeId;
                default: return string.Empty;
            }
        }

        public void RecordGoal(int scoringTeam)
        {
            if (scoringTeam == 0)
                _currentData.goalsScored++;
            else
                _currentData.goalsConceded++;

            AddXp(10);
            Persist();
        }

        public void RecordMatchResult(bool won, int goals)
        {
            _currentData.matchesPlayed++;
            if (won) _currentData.matchesWon++;
            _currentData.winStreak = won ? _currentData.winStreak + 1 : 0;
            AddXp(won ? 75 : 35);
            Persist();
        }

        public void RecordShotStats(float distance, int bounceCount)
        {
            _currentData.longestShot = Mathf.Max(_currentData.longestShot, distance);
            _currentData.totalBounces += Mathf.Max(0, bounceCount);
            if (bounceCount >= 3) _currentData.trickShots++;
            AddXp(Mathf.Clamp(bounceCount * 2, 0, 20));
            Persist();
        }

        private void AddXp(int amount)
        {
            _currentData.xp += Mathf.Max(0, amount);
            int required = Mathf.Max(100, _currentData.level * 100);
            while (_currentData.xp >= required)
            {
                _currentData.xp -= required;
                _currentData.level++;
                required = Mathf.Max(100, _currentData.level * 100);
            }
        }

        private void Persist()
        {
            SaveSystem.Save(_currentData);
            OnDataChanged?.Invoke();
        }
    }
}
