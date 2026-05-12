using UnityEngine;

namespace PinFootball.Runtime.Systems
{
    [CreateAssetMenu(fileName = "NewTheme", menuName = "PinFootball/Theme")]
    public class GameTheme : ScriptableObject
    {
        public string themeId = "classic_wood";
        public string themeName;
        public int unlockCost;
        public Sprite boardSprite;
        public Color boardColor = Color.white;
        public Color uiAccentColor = Color.white;
        public AudioClip crowdAmbience;
        public AudioClip goalSting;
        
        public NailSkin nailSkin;
        public CoinSkin coinSkin;
    }

    [System.Serializable]
    public class NailSkin
    {
        public string skinId = "classic_metal";
        public string skinName;
        public int unlockCost;
        public Sprite nailSprite;
        public Color nailColor = Color.white;
        public ParticleSystem hitParticles;
        public AudioClip[] hitSounds;
    }

    [System.Serializable]
    public class CoinSkin
    {
        public string skinId = "classic_coin";
        public string skinName;
        public int unlockCost;
        public Sprite coinSprite;
        public Color coinColor = Color.white;
        public ParticleSystem trailEffect;
        public ParticleSystem hitEffect;
    }
}
