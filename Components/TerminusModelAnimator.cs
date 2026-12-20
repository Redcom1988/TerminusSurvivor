using RoR2;
using UnityEngine;

namespace TerminusSurvivor.Components
{
    /// <summary>
    /// Points the skill states at the bundled Terminus model animator,
    /// not the hidden Commando placeholder animator.
    /// </summary>
    public class TerminusModelAnimator : MonoBehaviour
    {
        public Animator animator;
        int comboIndex;
        float lastAxeTime;
        // Long enough for the 3/4-speed swing, wait loop and return (about 2.44 s).
        const float ComboWindowEnd = 2.4f;

        /// <summary>
        /// Alternates fire_01 and fire_02. The combo restarts once the window
        /// since the last swing has passed.
        /// </summary>
        public string NextAxeClip()
        {
            if (Time.time - lastAxeTime > ComboWindowEnd)
                comboIndex = 0;
            lastAxeTime = Time.time;
            string clip = comboIndex % 2 == 0 ? "Shoot" : "Shoot2";
            Log.Debug("Anim", $"Combo swing {comboIndex % 2 + 1}: {clip}");
            comboIndex++;
            return clip;
        }

        int cleaveIndex;
        float lastCleaveTime;

        /// <summary>
        /// Seismic Cleave steps: Shoot (fire_01), Shoot2 (fire_02), then
        /// Slam (the third press always starts the hop slam). Resets after
        /// the same combo window as the default axe combo.
        /// </summary>
        public string NextCleaveClip()
        {
            if (Time.time - lastCleaveTime > ComboWindowEnd)
                cleaveIndex = 0;
            lastCleaveTime = Time.time;
            string clip = cleaveIndex == 0 ? "Shoot" : (cleaveIndex == 1 ? "Shoot2" : "Slam");
            Log.Debug("Anim", $"Cleave step {cleaveIndex + 1}: {clip}");
            cleaveIndex = (cleaveIndex + 1) % 3;
            return clip;
        }

        public static string NextCleave(CharacterBody body)
        {
            TerminusModelAnimator holder = body ? body.GetComponent<TerminusModelAnimator>() : null;
            return holder ? holder.NextCleaveClip() : "Shoot";
        }

        public void ResetCombo()
        {
            if (comboIndex != 0 || cleaveIndex != 0)
                Log.Debug("Anim", "Combo reset.");
            comboIndex = 0;
            cleaveIndex = 0;
        }

        public static void ResetCombo(CharacterBody body)
        {
            TerminusModelAnimator holder = body ? body.GetComponent<TerminusModelAnimator>() : null;
            if (holder)
                holder.ResetCombo();
        }

        int consecutiveShots;
        float lastShotTime;

        /// <summary>1..10, resets after a short pause. Drives the ConsecutiveShot RTPC.</summary>
        public int NextConsecutiveShot()
        {
            if (Time.time - lastShotTime > 1.5f)
                consecutiveShots = 0;
            lastShotTime = Time.time;
            consecutiveShots = Mathf.Min(10, consecutiveShots + 1);
            return Mathf.Max(1, consecutiveShots);
        }

        public static int NextConsecutiveShot(CharacterBody body)
        {
            TerminusModelAnimator holder = body ? body.GetComponent<TerminusModelAnimator>() : null;
            return holder ? holder.NextConsecutiveShot() : 1;
        }

        public static string NextAxe(CharacterBody body)
        {
            TerminusModelAnimator holder = body ? body.GetComponent<TerminusModelAnimator>() : null;
            return holder ? holder.NextAxeClip() : "Shoot";
        }

        public static Animator Get(CharacterBody body)
        {
            TerminusModelAnimator holder = body ? body.GetComponent<TerminusModelAnimator>() : null;
            return holder ? holder.animator : null;
        }

        public static Transform FindChild(CharacterBody body, string childName)
        {
            if (!body || !body.modelLocator || !body.modelLocator.modelTransform)
                return null;
            ChildLocator locator = body.modelLocator.modelTransform.GetComponent<ChildLocator>();
            if (!locator)
                locator = body.modelLocator.modelTransform.GetComponentInChildren<ChildLocator>(true);
            return locator ? locator.FindChild(childName) : null;
        }

        public static Transform FindBone(CharacterBody body, string boneName)
        {
            if (!body || !body.modelLocator || !body.modelLocator.modelTransform)
                return null;
            return FindBone(body.modelLocator.modelTransform, boneName);
        }

        // Works on uninstantiated prefabs too, where CharacterBody.modelLocator
        // is still null because Awake has not run.
        public static Transform FindBone(Transform modelRoot, string boneName)
        {
            if (!modelRoot)
                return null;
            SkinnedMeshRenderer[] renderers =
                modelRoot.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Transform[] bones = renderers[i].bones;
                for (int j = 0; j < bones.Length; j++)
                {
                    if (bones[j] && bones[j].name == boneName)
                        return bones[j];
                }
            }
            return null;
        }

        // Slightly longer fades smooth the transitions between states.
        public const float FadeMultiplier = 1.5f;

        bool deathPlaying;

        // A late skill OnExit or FixedUpdate must not overwrite the Death clip.
        // deathPlaying closes the race where an observer receives the Death
        // state before the replicated health alive flag turns false.
        static bool IsDead(CharacterBody body)
        {
            if (!body)
                return false;
            if (body.healthComponent && !body.healthComponent.alive)
                return true;
            TerminusModelAnimator holder = body.GetComponent<TerminusModelAnimator>();
            return holder && holder.deathPlaying;
        }

        public static void Play(CharacterBody body, string layer, string state, float fade)
        {
            if (IsDead(body))
                return;
            Animator target = Get(body);
            if (!target)
                return;
            int index = target.GetLayerIndex(layer);
            if (index < 0)
                return;
            Log.Debug("Anim", layer + "/" + state + " fade=" + fade);
            target.CrossFadeInFixedTime(state, fade * FadeMultiplier, index);
        }

        public static void PlayAt(CharacterBody body, string layer, string state, float fade,
            float normalizedTime)
        {
            if (IsDead(body))
                return;
            Animator target = Get(body);
            if (!target)
                return;
            int index = target.GetLayerIndex(layer);
            if (index < 0)
                return;
            Log.Debug("Anim", layer + "/" + state + " at " + normalizedTime + " fade=" + fade);
            // normalizedTime lets a negative-speed state play backwards from the end.
            target.CrossFadeInFixedTime(state, fade * FadeMultiplier, index, normalizedTime);
        }

        public static void SetBool(CharacterBody body, string parameter, bool value)
        {
            Animator target = Get(body);
            if (target)
                target.SetBool(parameter, value);
        }

        static void SetLayerWeight(Animator target, string layerName, float weight)
        {
            if (!target)
                return;
            int index = target.GetLayerIndex(layerName);
            if (index >= 0)
                target.SetLayerWeight(index, weight);
        }

        /// <summary>
        /// Plays the full-body Death clip and disables the upper-body layers.
        /// Gesture, Special, and Aim sit above FullBody, so a late skill exit
        /// or aim pose can otherwise override parts of the death animation.
        /// </summary>
        public static void PlayDeath(CharacterBody body, bool reanimate = false)
        {
            Animator target = Get(body);
            if (!target)
                return;
            TerminusModelAnimator holder = body ? body.GetComponent<TerminusModelAnimator>() : null;
            if (holder)
                holder.deathPlaying = !reanimate;
            SetLayerWeight(target, "Gesture, Override", 0f);
            SetLayerWeight(target, "Special", 0f);
            SetLayerWeight(target, "Aim", 0f);
            int fullBody = target.GetLayerIndex("FullBody, Override");
            if (fullBody >= 0)
            {
                target.SetLayerWeight(fullBody, 1f);
                target.CrossFadeInFixedTime("Death", 0f, fullBody);
            }
            Log.Debug("Anim", "FullBody, Override/Death (upper layers muted)");
        }

        /// <summary>
        /// Re-enables every layer and clears all override clips. Use when
        /// entering main, respawning, or recovering from a stun so a death,
        /// Shatterfall, Reanimate, or interrupt pose cannot stay on the model.
        /// </summary>
        public static void RestoreLayers(CharacterBody body)
        {
            Animator target = Get(body);
            if (!target)
                return;
            TerminusModelAnimator holder = body ? body.GetComponent<TerminusModelAnimator>() : null;
            if (holder)
                holder.deathPlaying = false;
            ResetLayerToEmpty(target, "Gesture, Override");
            ResetLayerToEmpty(target, "Special");
            ResetLayerToEmpty(target, "FullBody, Override");
            SetLayerWeight(target, "Gesture, Override", 1f);
            SetLayerWeight(target, "FullBody, Override", 1f);
            SetLayerWeight(target, "Special", 1f);
            SetLayerWeight(target, "Aim", 0f);
        }

        /// <summary>
        /// Clears the upper-body layers but leaves a full-body one-shot clip
        /// playing. Reanimate uses this after UltExplode so the explosion can
        /// finish and hand control back through its animator exit transition.
        /// </summary>
        public static void RestoreUpperLayers(CharacterBody body)
        {
            Animator target = Get(body);
            if (!target)
                return;
            ResetLayerToEmpty(target, "Gesture, Override");
            ResetLayerToEmpty(target, "Special");
            SetLayerWeight(target, "Gesture, Override", 1f);
            SetLayerWeight(target, "FullBody, Override", 1f);
            SetLayerWeight(target, "Special", 1f);
            SetLayerWeight(target, "Aim", 0f);
        }

        static void ResetLayerToEmpty(Animator target, string layerName)
        {
            int index = target.GetLayerIndex(layerName);
            if (index >= 0)
                target.CrossFadeInFixedTime("Empty", 0f, index);
        }
    }
}
