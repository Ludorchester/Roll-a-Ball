using UnityEngine;

namespace Roll_a_Ball.OutGame
{
    public sealed class AtelierTheme : ScriptableObject
    {
        public Sprite forest, room, paper, green, wood, leaf, ivy, hanging, diamond, keycap, padlock;
        public AudioClip click;

        [Header("Atelier materials")]
        [SerializeField] private Material orbMaterial;
        [SerializeField] private Material stagePreviewMaterial;
        [SerializeField] private Material confettiMaterial;

        public Material OrbMaterial => orbMaterial;
        public Material StagePreviewMaterial => stagePreviewMaterial;
        public Material ConfettiMaterial => confettiMaterial;

        public static AtelierTheme Load() => Resources.Load<AtelierTheme>("Atelier/Theme");
    }
}
