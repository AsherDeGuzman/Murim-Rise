using UnityEngine;

namespace MurimRise.Combat
{
    /// <summary>
    /// Interactive Quiet Village NPC (Village Elder, Orthodox Envoy, Cult Emissary) standing
    /// inside the courtyard with looping frame-by-frame animation and portrait dialogue info.
    /// </summary>
    public class QuietVillageNpc : MonoBehaviour
    {
        public string npcId;
        public string npcName;
        public string npcRoleTitle;
        [TextArea(2, 5)]
        public string dialogueLine;
        public Sprite portraitSprite;
        public CharacterVisualRig visualRig;
    }
}
