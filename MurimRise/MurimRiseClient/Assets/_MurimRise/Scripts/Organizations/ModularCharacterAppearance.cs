using UnityEngine;

namespace MurimRise.M4.Organizations
{
    /// <summary>
    /// Shared-Rig Modular Character Appearance Swapper (M4 Pass 3 Guardrail #1):
    /// Keeps all 11 organizations on ONE base 2D skeletal rig, swapping modular robe/weapon sprites
    /// and tinting SG_InkSlash_Modular via MaterialPropertyBlock with ZERO material duplication!
    /// </summary>
    public class ModularCharacterAppearance : MonoBehaviour
    {
        [Header("Shared 4-5 Head Rig Attachment Slots")]
        public SpriteRenderer robeRenderer;
        public SpriteRenderer weaponRenderer;
        public SpriteRenderer[] inkSlashVfxRenderers;

        public OrganizationConfigSO ActiveOrganization { get; private set; }
        public Color CurrentPrimaryVfxColor { get; private set; } = Color.white;
        public Color CurrentAccentVfxColor { get; private set; } = Color.white;

        private MaterialPropertyBlock _mpb;
        private static readonly int PrimaryColorId = Shader.PropertyToID("_PrimaryColor");
        private static readonly int AccentColorId = Shader.PropertyToID("_AccentColor");
        private static readonly int RimColorId = Shader.PropertyToID("_RimColor");

        private void Awake()
        {
            _mpb = new MaterialPropertyBlock();
        }

        public void ApplyOrganization(OrganizationConfigSO org)
        {
            if (org == null) return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();

            ActiveOrganization = org;
            CurrentPrimaryVfxColor = org.GetPrimaryVfxColor();
            CurrentAccentVfxColor = org.GetAccentVfxColor();

            if (robeRenderer != null)
            {
                if (org.modularRobeSprite != null)
                    robeRenderer.sprite = org.modularRobeSprite;

                // Tint rim/robe accent via MaterialPropertyBlock without instantiating a new Material
                robeRenderer.GetPropertyBlock(_mpb);
                _mpb.SetColor(RimColorId, CurrentPrimaryVfxColor);
                robeRenderer.SetPropertyBlock(_mpb);
            }

            if (weaponRenderer != null && org.modularWeaponSprite != null)
            {
                weaponRenderer.sprite = org.modularWeaponSprite;
            }

            if (inkSlashVfxRenderers != null)
            {
                foreach (var vfxSr in inkSlashVfxRenderers)
                {
                    if (vfxSr == null) continue;
                    vfxSr.GetPropertyBlock(_mpb);
                    _mpb.SetColor(PrimaryColorId, CurrentPrimaryVfxColor);
                    _mpb.SetColor(AccentColorId, CurrentAccentVfxColor);
                    vfxSr.SetPropertyBlock(_mpb);
                }
            }
        }
    }
}
