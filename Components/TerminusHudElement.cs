using RoR2;
using TerminusSurvivor.Modules;
using RoR2.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TerminusSurvivor.Components
{
    /// <summary>
    /// Custom HUD: curved vertical Siphon bar with Calamity charge pips and
    /// percentages for the next charge and for Unfinished Death.
    /// Arc geometry mirrors TerminusAssetBuilder.
    /// <para>HudElement is sealed in this RoR2 version, so this is a plain
    /// MonoBehaviour parented under the HUD.</para>
    /// </summary>
    public class TerminusHudElement : MonoBehaviour
    {
        public RoR2.UI.HUD hud;
        const float ArcTexWidth = 512f;
        const float ArcTexHeight = 1024f;
        const float ArcRadius = 900f;
        const float ArcCenterX = -516f;
        const float ArcCenterY = 512f;
        const int MaxBlips = 16;
        const int PipsPerColumn = 8;

        Image siphonFill;
        Image[] blips;
        Image[] blipFills;
        TMP_Text percentText;
        RectTransform barRect;
        bool fontCopied;

        void Awake()
        {
            barRect = transform as RectTransform;
            siphonFill = FindChildComponent<Image>("SiphonFill");
            percentText = FindChildComponent<TMP_Text>("PercentText");
            blips = new Image[MaxBlips];
            blipFills = new Image[MaxBlips];
            for (int i = 0; i < blips.Length; i++)
            {
                blips[i] = FindChildComponent<Image>("Blip" + i);
                Transform fill = blips[i] ? blips[i].transform.Find("Fill") : null;
                blipFills[i] = fill ? fill.GetComponent<Image>() : null;
            }
        }

        T FindChildComponent<T>(string childName) where T : Component
        {
            Transform[] children = GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < children.Length; i++)
            {
                if (children[i].name == childName)
                    return children[i].GetComponent<T>();
            }
            return null;
        }

        /// <summary>Fraction along the arc, 0 at the bottom and 1 at the top.</summary>
        static Vector2 ArcPoint(float fraction)
        {
            float angle = Mathf.Deg2Rad * Mathf.Lerp(-30f, 30f, Mathf.Clamp01(fraction));
            float x = ArcCenterX + ArcRadius * Mathf.Cos(angle);
            float y = ArcCenterY + ArcRadius * Mathf.Sin(angle);
            return new Vector2(x / ArcTexWidth - 0.5f, y / ArcTexHeight - 0.5f);
        }

        static float PipOffsetX => TerminusConfig.HudPipOffsetX != null ? TerminusConfig.HudPipOffsetX.Value : 0f;
        static float PipOffsetY => TerminusConfig.HudPipOffsetY != null ? TerminusConfig.HudPipOffsetY.Value : 0f;

        void ApplyOffsets()
        {
            if (barRect)
            {
                float x = TerminusConfig.HudOffsetX != null ? TerminusConfig.HudOffsetX.Value : 0f;
                float y = TerminusConfig.HudOffsetY != null ? TerminusConfig.HudOffsetY.Value : 0f;
                barRect.anchoredPosition = new Vector2(-220f + x, y);
            }
            if (percentText)
            {
                float x = TerminusConfig.HudTextOffsetX != null ? TerminusConfig.HudTextOffsetX.Value : 0f;
                float y = TerminusConfig.HudTextOffsetY != null ? TerminusConfig.HudTextOffsetY.Value : 0f;
                percentText.rectTransform.anchoredPosition = new Vector2(x, -8f + y);
            }
        }

        void CopyFont()
        {
            if (fontCopied || !hud)
                return;
            TMP_Text source = hud.GetComponentInChildren<TMP_Text>(true);
            if (!source)
                return;
            fontCopied = true;
            if (percentText)
            {
                percentText.font = source.font;
                percentText.fontSharedMaterial = source.fontSharedMaterial;
            }
        }

        void Update()
        {
            CopyFont();
            ApplyOffsets();

            LocalUser localUser = LocalUserManager.GetFirstLocalUser();
            CharacterBody body = localUser != null ? localUser.cachedBody : null;
            TerminusSiphonMeter meter = body ? body.GetComponent<TerminusSiphonMeter>() : null;
            TerminusCalamityCharge charges = body ? body.GetComponent<TerminusCalamityCharge>() : null;

            bool visible = meter || charges;
            for (int i = 0; i < transform.childCount; i++)
                transform.GetChild(i).gameObject.SetActive(visible);
            if (!visible)
                return;

            if (siphonFill && meter)
                siphonFill.fillAmount = Mathf.Clamp01(meter.meter / meter.MaxMeter);

            int max = charges ? charges.MaxCharges : 4;
            int count = charges ? charges.Charges : 0;
            float partial = charges ? Mathf.Clamp01(charges.Progress - count) : 0f;

            // One column up to 8 pips, then a second column. The scale is shared
            // by both columns and only shrinks past 16 pips.
            int columns = max <= PipsPerColumn ? 1 : 2;
            int perColumn = Mathf.CeilToInt(max / (float)columns);
            float pipScale = Mathf.Clamp(PipsPerColumn / (float)perColumn, 0.6f, 1f);
            float barWidth = barRect ? barRect.rect.width : 80f;
            float barHeight = barRect ? barRect.rect.height : 320f;
            float columnStep = 20f * pipScale + 6f;

            for (int i = 0; i < blips.Length; i++)
            {
                Image blip = blips[i];
                if (!blip)
                    continue;
                bool charged = i < count;
                bool charging = i == count && partial > 0.01f;
                bool active = i < max && (charged || charging);
                blip.gameObject.SetActive(active);
                if (!active)
                    continue;

                // Lower pips first: the arc runs from the bottom up.
                int column = i / perColumn;
                int indexInColumn = i % perColumn;
                Vector2 point = ArcPoint((indexInColumn + 1f) / perColumn);
                blip.rectTransform.anchoredPosition = new Vector2(
                    point.x * barWidth + column * columnStep + PipOffsetX,
                    point.y * barHeight + PipOffsetY);
                blip.rectTransform.sizeDelta = new Vector2(20f, 20f) * pipScale;

                // Full pips are fully lit; the next one fills with the partial charge.
                Image fill = blipFills[i];
                if (fill)
                    fill.fillAmount = charged ? 1f : partial;
            }

            if (percentText)
                percentText.text = Mathf.RoundToInt(partial * 100f) + "%";
        }
    }
}
