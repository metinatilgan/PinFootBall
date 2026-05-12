using System;
using System.Collections.Generic;
using UnityEngine;

namespace PinFootball.Runtime.Progression
{
    [Serializable]
    public class UserSaveData
    {
        public int coins;
        public List<string> unlockedThemeIds = new List<string>();
        public string activeThemeId;
        public int matchesPlayed;
        public int matchesWon;
        public int goalsScored;
        public int goalsConceded;
        public int winStreak;
        public int level = 1;
        public int xp;
        public float longestShot;
        public int trickShots;
        public int totalBounces;
        public string selectedCoinSkinId = "classic_coin";
        public string selectedNailSkinId = "classic_metal";
        public string selectedBoardThemeId = "classic_wood";
        public float selectedCoinRadius = 0.22f;

        public UserSaveData()
        {
            coins = 0;
            unlockedThemeIds.Add("default");
            activeThemeId = "default";
        }
    }

    public static class SaveSystem
    {
        private const string SaveKey = "PinFootball_SaveData";

        public static void Save(UserSaveData data)
        {
            string json = JsonUtility.ToJson(data);
            PlayerPrefs.SetString(SaveKey, json);
            PlayerPrefs.Save();
        }

        public static UserSaveData Load()
        {
            if (PlayerPrefs.HasKey(SaveKey))
            {
                string json = PlayerPrefs.GetString(SaveKey);
                try
                {
                    return JsonUtility.FromJson<UserSaveData>(json);
                }
                catch (Exception e)
                {
                    Debug.LogError($"Failed to load save data: {e.Message}");
                    return new UserSaveData();
                }
            }
            return new UserSaveData();
        }
    }
}
