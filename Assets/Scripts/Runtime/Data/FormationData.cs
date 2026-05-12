using UnityEngine;

namespace PinFootball.Data
{
    [CreateAssetMenu(fileName = "FormationData", menuName = "PinFootball/FormationData")]
    public class FormationData : ScriptableObject
    {
        [Tooltip("Nail/player positions in the attacking direction. Team 0 and Team 1 are mirrored at runtime.")]
        public Vector2[] nailPositions;
        public string formationName = "4-4-2";
    }
}
