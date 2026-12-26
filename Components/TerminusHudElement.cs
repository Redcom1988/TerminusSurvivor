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
    /// percentages for the next charge and for Reanimate.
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
        const float PipBaseOffsetX = 24f;
        const float PipBaseOffsetY = 0f;

        Image siphonFill;
        Image overchargeFill;
        Image energyThresholdMarker;
        Image overchargeThresholdMarker;
        Image[] blips;
        Image[] blipFills;
        RectTransform barRect;

        void Awake()
        {
            barRect = transform as RectTransform;
            siphonFill = FindChildComponent<Image>("SiphonFill");
            CreateOverchargeBar();
            blips = new Image[MaxBlips];
            blipFills = new Image[MaxBlips];
            for (int i = 0; i < blips.Length; i++)
            {
                blips[i] = FindChildComponent<Image>("Blip" + i);
                Transform fill = blips[i] ? blips[i].transform.Find("Fill") : null;
                blipFills[i] = fill ? fill.GetComponent<Image>() : null;
            }
            Image pipSource = blips.Length > 0 ? blips[0] : null;
            energyThresholdMarker = CreateThresholdMarker("EnergyThresholdMarker", pipSource, 11f);
            overchargeThresholdMarker = CreateThresholdMarker("OverchargeThresholdMarker", pipSource, 9f);
        }

        Image CreateThresholdMarker(string markerName, Image source, float size)
        {
            if (!barRect)
                return null;
            GameObject go = new GameObject(markerName, typeof(RectTransform), typeof(Image));
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.SetParent(barRect, false);
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(size, size);
            Image image = go.GetComponent<Image>();
            if (source)
                image.sprite = source.sprite;
            image.color = new Color(1f, 0.86f, 0.3f, 0.95f);
            image.raycastTarget = false;
            image.type = Image.Type.Simple;
            return image;
        }

        /// <summary>
        /// Smaller curved purple bar left of the Abyssal Energy bar, cloned at
        /// runtime from the same arc sprite so the prefab stays unchanged.
        /// </summary>
        void CreateOverchargeBar()
        {
            Image sourceBack = FindChildComponent<Image>("SiphonBack");
            Image sourceFill = FindChildComponent<Image>("SiphonFill");
            if (!sourceBack || !sourceFill)
                return;

            overchargeFill = Instantiate(sourceFill, sourceFill.transform.parent);
            overchargeFill.name = "OverchargeFill";
            Image overchargeBack = Instantiate(sourceBack, sourceBack.transform.parent);
            overchargeBack.name = "OverchargeBack";
            // Keep the fill drawn above its back.
            overchargeFill.transform.SetAsLastSibling();

            Vector2 size = new Vector2(56f, 224f);
            Vector2 position = new Vector2(-16f, 0f);
            RectTransform backRect = overchargeBack.rectTransform;
            backRect.anchorMin = new Vector2(0.5f, 0.5f);
            backRect.anchorMax = new Vector2(0.5f, 0.5f);
            backRect.pivot = new Vector2(0.5f, 0.5f);
            backRect.sizeDelta = size;
            backRect.anchoredPosition = position;
            backRect.localScale = Vector3.one;
            RectTransform fillRect = overchargeFill.rectTransform;
            fillRect.anchorMin = new Vector2(0.5f, 0.5f);
            fillRect.anchorMax = new Vector2(0.5f, 0.5f);
            fillRect.pivot = new Vector2(0.5f, 0.5f);
            fillRect.sizeDelta = size;
            fillRect.anchoredPosition = position;
            fillRect.localScale = Vector3.one;

            overchargeBack.raycastTarget = false;
            overchargeBack.color = new Color(0.07f, 0.03f, 0.11f, 0.85f);
            overchargeFill.raycastTarget = false;
            overchargeFill.type = Image.Type.Filled;
            overchargeFill.fillMethod = Image.FillMethod.Vertical;
            overchargeFill.fillOrigin = (int)Image.OriginVertical.Bottom;
            overchargeFill.fillAmount = 0f;
            overchargeFill.color = new Color(0.72f, 0.38f, 1f, 0.95f);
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
        }

        void Update()
        {
            ApplyOffsets();

            LocalUser localUser = LocalUserManager.GetFirstLocalUser();
            CharacterBody body = localUser != null ? localUser.cachedBody : null;
            TerminusAbyssalEnergyMeter meter = body ? body.GetComponent<TerminusAbyssalEnergyMeter>() : null;
            TerminusCalamityCharge charges = body ? body.GetComponent<TerminusCalamityCharge>() : null;

            bool visible = meter || charges;
            for (int i = 0; i < transform.childCount; i++)
                transform.GetChild(i).gameObject.SetActive(visible);
            if (!visible)
                return;

            if (siphonFill && meter)
                siphonFill.fillAmount = Mathf.Clamp01(meter.meter / meter.MaxMeter);
            if (overchargeFill && meter)
                overchargeFill.fillAmount = Mathf.Clamp01(meter.Overcharge / meter.MaxOvercharge);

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

            // Threshold markers: the 20-energy mark for Power Siphon and the
            // 25% Overcharge mark for Abyssal Ritual Boons.
            bool ritualEquipped = TerminusAbyssalEmpowering.IsAbyssalRitualEquipped(body);
            if (energyThresholdMarker && meter)
            {
                energyThresholdMarker.gameObject.SetActive(!ritualEquipped);
                if (!ritualEquipped)
                {
                    float threshold = Mathf.Clamp01(TerminusTuning.SiphonMinToRaisePoints /
                        Mathf.Max(1f, meter.MaxMeter));
                    Vector2 point = ArcPoint(threshold);
                    energyThresholdMarker.rectTransform.anchoredPosition =
                        new Vector2(point.x * barWidth, point.y * barHeight);
                }
            }
            if (overchargeThresholdMarker && meter)
            {
                overchargeThresholdMarker.gameObject.SetActive(ritualEquipped);
                if (ritualEquipped)
                {
                    float threshold = Mathf.Clamp01(
                        TerminusTuning.AbyssalRitualOverchargeMinFraction);
                    Vector2 point = ArcPoint(threshold);
                    // Overcharge bar is 56x224 at x = -16 relative to bar center.
                    overchargeThresholdMarker.rectTransform.anchoredPosition =
                        new Vector2(-16f + point.x * 56f, point.y * 224f);
                }
            }

            for (int i = 0; i < blips.Length; i++)
            {
                Image blip = blips[i];
                if (!blip)
                    continue;
                bool active = i < max;
                blip.gameObject.SetActive(active);
                if (!active)
                    continue;

                // Lower pips first: the arc runs from the bottom up.
                int column = i / perColumn;
                int indexInColumn = i % perColumn;
                // Centered along the arc: half a step from each end, not the end itself.
                Vector2 point = ArcPoint((indexInColumn + 0.5f) / perColumn);
                blip.rectTransform.anchoredPosition = new Vector2(
                    point.x * barWidth + PipBaseOffsetX + column * columnStep + PipOffsetX,
                    point.y * barHeight + PipBaseOffsetY + PipOffsetY);
                blip.rectTransform.sizeDelta = new Vector2(20f, 20f) * pipScale;

                // Charged pips are full, the next one fills, the rest stay dark.
                Image fill = blipFills[i];
                if (fill)
                    fill.fillAmount = i < count ? 1f : (i == count ? partial : 0f);
            }
        }
    }
}
