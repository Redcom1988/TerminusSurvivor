using RoR2;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace TerminusSurvivor.Modules
{
    // Graybox HUD: the charge count, the Siphon meter and the Apoptosis bar are
    // shown as stacking vanilla buff icons until a custom HUD element exists.
    internal static class TerminusBuffs
    {
        public static BuffDef Calamity;
        public static BuffDef ChargeProgress;
        public static BuffDef Siphon;
        public static BuffDef Overcharge;
        public static BuffDef RitualOvercharge;
        public static BuffDef Apoptosis;
        public static BuffDef ChargeArmor;
        public static BuffDef Undying;
        public static BuffDef Oath;
        public static BuffDef AbyssalEmpowering;

        static Sprite whiteSprite;

        internal static void Init()
        {
            if (Calamity)
                return;

            Calamity = Create("TerminusCalamity", new Color(0.45f, 0.70f, 1f), true, false,
                TerminusIcons.LoadEmbeddedSprite("WeaponAttack_Terminus_Icon.png"));
            ChargeProgress = Create("TerminusChargeProgress", new Color(0.65f, 0.80f, 1f), true, false,
                TerminusIcons.LoadEmbeddedSprite("WeaponAttack_Terminus_Icon.png"));
            Siphon = Create("TerminusSiphon", new Color(0.35f, 0.90f, 0.80f), true, false,
                TerminusIcons.LoadEmbeddedSprite("Ability_Power_Siphon.png"));
            Overcharge = Create("TerminusOvercharge", new Color(0.72f, 0.38f, 1f), true, false,
                TerminusIcons.LoadEmbeddedSprite("Ability_Power_Siphon.png"));
            // Internal sync only: percent of Abyssal Overcharge spent by the ritual (25-100 = bonus).
            RitualOvercharge = Create("TerminusRitualOvercharge", new Color(0.85f, 0.4f, 1f), true, false,
                TerminusIcons.LoadEmbeddedSprite("Ability_Power_Siphon.png"));
            RitualOvercharge.isHidden = true;
            Apoptosis = Create("TerminusApoptosis", Color.white, true, false,
                TerminusIcons.LoadEmbeddedSprite("Ability_Reanimate.png"));
            // Visible armor-stack indicator. Reuse the vanilla white shield icon
            // when it is loaded; fall back to an embedded icon if not.
            Sprite armorIcon = null;
            try
            {
                if (RoR2Content.Buffs.ArmorBoost)
                    armorIcon = RoR2Content.Buffs.ArmorBoost.iconSprite;
            }
            catch
            {
            }
            if (!armorIcon)
                armorIcon = TerminusIcons.LoadEmbeddedSprite("Ability_Reanimate.png");
            ChargeArmor = Create("TerminusChargeArmor", Color.white, true, false, armorIcon);
            // Fallback icon until RoR2Content is loaded; ApplyVanillaBuffIcons
            // swaps in the vanilla Medkit heal icon for Undying stacks.
            Undying = Create("TerminusUndying", Color.white, true, false,
                TerminusIcons.LoadEmbeddedSprite("Talent_Terminus_Undying.png"));
            Oath = Create("TerminusOath", new Color(1f, 0.8f, 0.2f), true, false,
                TerminusIcons.LoadEmbeddedSprite("Ability_Shatterfall.png"));
            AbyssalEmpowering = Create("TerminusAbyssalEmpowering", new Color(0.55f, 0.2f, 0.9f), false, false,
                TerminusIcons.LoadEmbeddedSprite("Ability_Power_Siphon.png"));
            RoR2Application.onLoad += ApplyVanillaBuffIcons;
            ApplyVanillaBuffIcons();
            // One stack per percent, drawn as a percentage like Hex of Leaping.
            ChargeProgress.stackingDisplayMethod = BuffDef.StackingDisplayMethod.Percentage;
            Apoptosis.stackingDisplayMethod = BuffDef.StackingDisplayMethod.Percentage;
            Siphon.stackingDisplayMethod = BuffDef.StackingDisplayMethod.Percentage;
            Overcharge.stackingDisplayMethod = BuffDef.StackingDisplayMethod.Percentage;

            // With the custom HUD on, hide the duplicate buff indicators.
            bool customHud = TerminusConfig.UseHudElement != null && TerminusConfig.UseHudElement.Value;
            Calamity.isHidden = customHud;
            ChargeProgress.isHidden = customHud;
            Siphon.isHidden = customHud;
            Overcharge.isHidden = customHud;
        }

        static void ApplyVanillaBuffIcons()
        {
            Sprite shield = LoadVanillaSprite("RoR2/Base/Common/texBuffGenericShield.tif",
                RoR2Content.Buffs.ArmorBoost);
            if (ChargeArmor && shield)
                ChargeArmor.iconSprite = shield;
            Sprite medkit = LoadVanillaSprite("RoR2/Base/Medkit/texBuffMedkitHealIcon.tif",
                RoR2Content.Buffs.MedkitHeal);
            if (Undying && medkit)
                Undying.iconSprite = medkit;
        }

        // Vanilla buff icons are separate Sprite assets. Load them by their
        // Addressables path; the BuffDef.iconSprite field is only a fallback.
        static Sprite LoadVanillaSprite(string addressablePath, BuffDef fallbackBuff)
        {
            try
            {
                Sprite sprite = Addressables.LoadAssetAsync<Sprite>(addressablePath).WaitForCompletion();
                if (sprite)
                    return sprite;
            }
            catch
            {
            }
            try
            {
                return fallbackBuff ? fallbackBuff.iconSprite : null;
            }
            catch
            {
                return null;
            }
        }

        static BuffDef Create(string name, Color color, bool canStack, bool isDebuff, Sprite icon = null)
        {
            BuffDef buff = ScriptableObject.CreateInstance<BuffDef>();
            buff.name = name;
            buff.buffColor = color;
            buff.canStack = canStack;
            buff.isDebuff = isDebuff;
            buff.eliteDef = null;
            buff.iconSprite = icon ? icon : GetWhiteSprite();
            Modules.Content.AddBuffDef(buff);
            return buff;
        }

        static Sprite GetWhiteSprite()
        {
            if (whiteSprite)
                return whiteSprite;
            Texture2D texture = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[16];
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = Color.white;
            texture.SetPixels(pixels);
            texture.Apply();
            whiteSprite = Sprite.Create(texture, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f), 4f);
            return whiteSprite;
        }
    }
}
