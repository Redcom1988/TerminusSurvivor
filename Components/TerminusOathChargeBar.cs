using RoR2;
using UnityEngine;

namespace TerminusSurvivor.Components
{
    /// <summary>
    /// Small hold-to-channel charge bar for Undying Oath, drawn like Drogoz
    /// Salvo's charge bar: only for the local player while kneeling.
    /// </summary>
    public class TerminusOathChargeBar : MonoBehaviour
    {
        /// <summary>Server-side last granted Oath buff duration, for kill extensions.</summary>
        public float lastBuffDuration;

        CharacterBody body;
        float charge01;
        bool charging;
        float maxDuration = 3f;
        float interval = 1f;

        void Awake()
        {
            body = GetComponent<CharacterBody>();
        }

        public void SetCharge(float value01, float maxDuration, float interval)
        {
            charge01 = Mathf.Clamp01(value01);
            this.maxDuration = Mathf.Max(0.05f, maxDuration);
            this.interval = Mathf.Max(0.05f, interval);
            charging = true;
        }

        public void Clear()
        {
            charging = false;
            charge01 = 0f;
        }

        void OnGUI()
        {
            if (!charging || !body || !body.isPlayerControlled || !body.hasEffectiveAuthority ||
                PauseManager.isPaused || !body.healthComponent || !body.healthComponent.alive)
                return;

            const float width = 260f;
            const float height = 12f;
            float x = (Screen.width - width) * 0.5f;
            float y = Screen.height - 92f;

            Color oldColor = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.7f);
            GUI.DrawTexture(new Rect(x - 2f, y - 2f, width + 4f, height + 4f), Texture2D.whiteTexture);
            GUI.color = new Color(1f, 0.8f, 0.2f, 1f);
            GUI.DrawTexture(new Rect(x, y, width * charge01, height), Texture2D.whiteTexture);
            // Reward tick marks: each full interval heals and grants charge progress.
            GUI.color = new Color(0f, 0f, 0f, 0.8f);
            for (float t = interval; t < maxDuration - 0.001f; t += interval)
                GUI.DrawTexture(new Rect(x + width * (t / maxDuration) - 1f, y, 2f, height),
                    Texture2D.whiteTexture);
            GUI.color = oldColor;
        }
    }
}
