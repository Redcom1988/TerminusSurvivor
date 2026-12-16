using static AkSoundEngine;
using R2API;
using RoR2;
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Path = System.IO.Path;

namespace TerminusSurvivor.Modules
{
    internal static class TerminusSounds
    {
        internal static bool UseWwise;

        static readonly Dictionary<string, float> eventDurations = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase)
        {
            { "Play_lazarus_mvt_armor_heavy_play", 0.765f },
            { "Play_lazarus_mvt_footsteps_play", 0.775f },
            { "Play_lazarus_mvt_footsteps_play_02", 0.775f },
            { "Play_lazarus_mvt_footsteps_play_03", 0.775f },
            { "Play_lazarus_mvt_footsteps_play_04", 0.775f },
            { "Play_lazarus_mvt_footsteps_play_05", 0.775f },
            { "Play_lazarus_mvt_footsteps_play_06", 0.775f },
            { "Play_lazarus_mvt_footsteps_play_07", 0.775f },
            { "Play_lazarus_mvt_footsteps_play_08", 0.621f },
            { "Play_lazarus_mvt_footsteps_play_09", 0.649f },
            { "Play_lazarus_mvt_footsteps_play_10", 0.65f },
            { "Play_lazarus_mvt_footsteps_play_11", 0.65f },
            { "Play_lazarus_mvt_footsteps_play_12", 0.621f },
            { "Play_lazarus_mvt_footsteps_play_13", 0.621f },
            { "Play_lazarus_mvt_footsteps_play_14", 0.621f },
            { "Play_lazarus_mvt_jump_play", 0.792f },
            { "Play_lazarus_mvt_jump_play_02", 0.416f },
            { "Play_lazarus_mvt_land_play", 0.837f },
            { "Play_lazarus_mvt_land_play_02", 0.434f },
            { "Play_lazarus_sp_calamity_fire_play", 1.164f },
            { "Play_lazarus_sp_calamity_impact_play", 1.258f },
            { "Play_lazarus_sp_calamity_tail_play", 1.164f },
            { "Play_lazarus_sp_powersiphon_activate_play", 1.751f },
            { "Play_lazarus_sp_powersiphon_charge_play", 0.779f },
            { "Play_lazarus_sp_powersiphon_end_play", 0.599f },
            { "Play_lazarus_sp_powersiphon_impact_play", 0.792f },
            { "Play_lazarus_sp_powersiphon_loop_play", 3.903f },
            { "Play_lazarus_sp_shatterfall_impact_play", 4.28f },
            { "Play_lazarus_sp_shatterfall_leap_play", 1.169f },
            { "Play_lazarus_sp_ultimate_activation_play", 2.345f },
            { "Play_lazarus_sp_ultimate_explo_play", 3.713f },
            { "Play_lazarus_sp_ultimate_forming_play", 2.719f },
            { "Play_wep_lazarus_impact_play", 0.732f },
            { "Play_wep_lazarus_swing_a_play", 1.317f },
            { "Play_wep_lazarus_swing_b_play", 1.248f },
        };

        // C# distance fallback when a remote client does not apply the Wwise
        // attenuation share. Max distances match the Wwise project.
        static float MaxDistanceFor(string eventName)
        {
            if (string.IsNullOrEmpty(eventName))
                return 0f;
            string name = eventName.ToLowerInvariant();
            if (name.Contains("wep_lazarus_swing")) return 40f;
            if (name.Contains("wep_lazarus_impact")) return 45f;
            if (name.Contains("calamity_fire")) return 45f;
            if (name.Contains("calamity_impact")) return 50f;
            if (name.Contains("calamity_tail")) return 35f;
            if (name.Contains("powersiphon_activate")) return 35f;
            if (name.Contains("powersiphon_loop")) return 30f;
            if (name.Contains("powersiphon_end")) return 30f;
            if (name.Contains("powersiphon_impact")) return 35f;
            if (name.Contains("powersiphon_charge")) return 30f;
            if (name.Contains("shatterfall_leap")) return 45f;
            if (name.Contains("shatterfall_impact")) return 55f;
            if (name.Contains("ultimate_activation")) return 60f;
            if (name.Contains("ultimate_forming")) return 55f;
            if (name.Contains("ultimate_explo")) return 70f;
            if (name.Contains("armor_heavy")) return 20f;
            if (name.Contains("footsteps")) return 18f;
            if (name.Contains("jump")) return 20f;
            if (name.Contains("land")) return 22f;
            return 40f;
        }

        internal static string[] AxeSwingEvents = { "Play_wep_lazarus_swing_a_play", "Play_wep_lazarus_swing_b_play" };
        internal static string[] AxeImpactEvents = { "Play_wep_lazarus_impact_play" };
        internal static string[] CalamityFireEvents = { "Play_lazarus_sp_calamity_fire_play" };
        internal static string[] CalamityImpactEvents = { "Play_lazarus_sp_calamity_impact_play" };
        internal static string[] CalamityTailEvents = { "Play_lazarus_sp_calamity_tail_play" };
        internal static string[] SiphonActivateEvents = { "Play_lazarus_sp_powersiphon_activate_play" };
        internal static string[] SiphonLoopEvents = { "Play_lazarus_sp_powersiphon_loop_play" };
        internal static string[] SiphonEndEvents = { "Play_lazarus_sp_powersiphon_end_play" };
        internal static string[] SiphonImpactEvents = { "Play_lazarus_sp_powersiphon_impact_play" };
        internal static string[] SiphonChargeEvents = { "Play_lazarus_sp_powersiphon_charge_play" };
        internal static string[] ShatterfallLeapEvents = { "Play_lazarus_sp_shatterfall_leap_play" };
        internal static string[] ShatterfallImpactEvents = { "Play_lazarus_sp_shatterfall_impact_play" };
        internal static string[] UltimateActivationEvents = { "Play_lazarus_sp_ultimate_activation_play" };
        internal static string[] UltimateFormingEvents = { "Play_lazarus_sp_ultimate_forming_play" };
        internal static string[] UltimateExplosionEvents = { "Play_lazarus_sp_ultimate_explo_play" };
        internal static string[] WalkEvents =
        {
            "Play_lazarus_mvt_footsteps_play", "Play_lazarus_mvt_footsteps_play_02", "Play_lazarus_mvt_footsteps_play_03",
            "Play_lazarus_mvt_footsteps_play_04", "Play_lazarus_mvt_footsteps_play_05", "Play_lazarus_mvt_footsteps_play_06",
            "Play_lazarus_mvt_footsteps_play_07", "Play_lazarus_mvt_footsteps_play_08", "Play_lazarus_mvt_footsteps_play_09",
            "Play_lazarus_mvt_footsteps_play_10", "Play_lazarus_mvt_footsteps_play_11", "Play_lazarus_mvt_footsteps_play_12",
            "Play_lazarus_mvt_footsteps_play_13", "Play_lazarus_mvt_footsteps_play_14"
        };
        internal static string[] JumpEvents = { "Play_lazarus_mvt_jump_play", "Play_lazarus_mvt_jump_play_02" };
        internal static string[] LandEvents = { "Play_lazarus_mvt_land_play", "Play_lazarus_mvt_land_play_02" };
        internal static string[] ArmorHeavyEvents = { "Play_lazarus_mvt_armor_heavy_play" };

        internal static void Init()
        {
            UseWwise = LoadSoundBank();
            Log.Message($"Terminus audio mode: {(UseWwise ? "Wwise" : "Wwise unavailable")}. " +
                $"axe={AxeSwingEvents.Length}, blast={CalamityFireEvents.Length}, siphon={SiphonLoopEvents.Length}, " +
                $"shatterfall={ShatterfallLeapEvents.Length}, walk={WalkEvents.Length}, durations={eventDurations.Count}.");
        }

        static bool LoadSoundBank()
        {
            string pluginDirectory = Path.GetDirectoryName(TerminusSurvivorPlugin.instance.Info.Location);
            string bankPath = Path.Combine(pluginDirectory, "SoundBanks", "TerminusSoundbank.bnk");
            if (!File.Exists(bankPath))
                bankPath = Path.Combine(pluginDirectory, "TerminusSoundbank.bnk");
            if (!File.Exists(bankPath))
            {
                Log.Warning("Terminus Wwise soundbank is missing. No audio will play.");
                return false;
            }

            byte[] bankData = File.ReadAllBytes(bankPath);
            if (bankData.Length < 12 || bankData[0] != 'B' || bankData[1] != 'K' ||
                bankData[2] != 'H' || bankData[3] != 'D')
            {
                Log.Warning("Terminus Wwise soundbank header is invalid. No audio will play.");
                return false;
            }

            uint bankVersion = BitConverter.ToUInt32(bankData, 8);
            if (bankVersion != 150)
            {
                Log.Warning($"Terminus Wwise bank version {bankVersion} does not match the game's version 150. No audio will play.");
                return false;
            }

            SoundAPI.SoundBanks.Add(bankData);
            Log.Message("Terminus Wwise soundbank queued: " + bankPath);
            return true;
        }

        static void Play(string[] events, Vector3 position, float volumeMultiplier = 1f)
        {
            if (!UseWwise || events == null || events.Length == 0)
                return;

            string eventName = events[UnityEngine.Random.Range(0, events.Length)];
            if (string.IsNullOrEmpty(eventName))
                return;
            Log.Debug("Audio", eventName);

            GameObject sourceObject = new GameObject("TerminusOneShotSound");
            sourceObject.transform.position = position;
            sourceObject.AddComponent<AkGameObj>();
            ApplyDistanceVolume(sourceObject, position, MaxDistanceFor(eventName), volumeMultiplier);
            uint playingId = Util.PlaySound(eventName, sourceObject);
            if (playingId != 0)
            {
                float destroyAfter = eventDurations.TryGetValue(eventName, out float duration) ? duration + 0.1f : 6f;
                UnityEngine.Object.Destroy(sourceObject, destroyAfter);
                return;
            }
            UnityEngine.Object.Destroy(sourceObject);
        }

        // Distance attenuation should come from the Wwise attenuation share.
        // Some clients do not apply that share to runtime-created AkGameObj
        // emitters, so apply a matching C# per-listener volume fallback too.
        internal static void ApplyDistanceVolume(GameObject sourceObject, Vector3 position,
            float maxDistance, float volumeMultiplier)
        {
            if (!sourceObject)
                return;
            AkAudioListener listener = null;
            List<AkAudioListener> listeners = AkAudioListener.DefaultListeners.ListenerList;
            for (int i = 0; i < listeners.Count; i++)
            {
                if (listeners[i])
                {
                    listener = listeners[i];
                    break;
                }
            }
            if (!listener)
                return;
            float gain = 1f;
            if (maxDistance > 0.001f)
            {
                float distance = Vector3.Distance(position, listener.transform.position);
                float t = Mathf.Clamp01(distance / maxDistance);
                gain = Mathf.Pow(1f - t, 4f);
            }
            gain *= Mathf.Clamp01(volumeMultiplier);
            AkSoundEngine.SetGameObjectOutputBusVolume(sourceObject, listener.gameObject, gain);
        }

        internal static void PlayAxeSwing(Vector3 position) => Play(AxeSwingEvents, position);
        internal static void PlayAxeImpact(Vector3 position) => Play(AxeImpactEvents, position);
        internal static void PlayCalamityFire(Vector3 position) => Play(CalamityFireEvents, position);
        internal static void PlayCalamityImpact(Vector3 position) => Play(CalamityImpactEvents, position);
        internal static void PlayCalamityTail(Vector3 position) => Play(CalamityTailEvents, position);
        internal static void PlaySiphonActivate(Vector3 position) => Play(SiphonActivateEvents, position);
        internal static void PlaySiphonEnd(Vector3 position) => Play(SiphonEndEvents, position);
        internal static void PlaySiphonImpact(Vector3 position) => Play(SiphonImpactEvents, position);
        internal static void PlaySiphonCharge(Vector3 position) => Play(SiphonChargeEvents, position);
        internal static void PlayShatterfallLeap(Vector3 position) => Play(ShatterfallLeapEvents, position);
        // Pitch and weight are handled by the TerminusScale RTPC in Wwise.
        internal static void PlayShatterfallImpact(Vector3 position) =>
            Play(ShatterfallImpactEvents, position);
        internal static void PlayUltimateActivation(Vector3 position) => Play(UltimateActivationEvents, position);
        internal static void PlayUltimateForming(Vector3 position) => Play(UltimateFormingEvents, position);
        internal static void PlayUltimateExplosion(Vector3 position) => Play(UltimateExplosionEvents, position);
        internal static void PlayWalk(Vector3 position) => Play(WalkEvents, position);
        internal static void SetRTPC(string name, float value)
        {
            AkSoundEngine.SetRTPCValue(name, value);
        }

        internal static void PlayJump(Vector3 position) => Play(JumpEvents, position);
        internal static void PlayLand(Vector3 position) => Play(LandEvents, position);
        internal static void PlayArmorHeavy(Vector3 position, float volumeMultiplier = 1f) =>
            Play(ArmorHeavyEvents, position, volumeMultiplier);

        internal static GameObject StartSiphonLoop(GameObject owner)
        {
            if (!owner || !UseWwise || SiphonLoopEvents.Length == 0)
                return null;

            GameObject loopObject = new GameObject("TerminusSiphonLoop");
            loopObject.transform.SetParent(owner.transform, false);
            loopObject.transform.localPosition = Vector3.zero;
            loopObject.AddComponent<AkGameObj>();
            TerminusSpatialAudio spatial = loopObject.AddComponent<TerminusSpatialAudio>();
            spatial.maxDistance = MaxDistanceFor(SiphonLoopEvents[0]);
            spatial.volumeMultiplier = 1f;

            uint playingId = Util.PlaySound(SiphonLoopEvents[0], loopObject);
            if (playingId != 0)
                return loopObject;

            UnityEngine.Object.Destroy(loopObject);
            return null;
        }

        internal static void StopSiphonLoop(GameObject loopObject)
        {
            if (!loopObject)
                return;
            StopAll(loopObject);
            UnityEngine.Object.Destroy(loopObject);
        }
    }


    // Keeps a looped emitter at the same listener-relative distance falloff
    // as one-shot sounds.
    public class TerminusSpatialAudio : MonoBehaviour
    {
        public float maxDistance = 40f;
        public float volumeMultiplier = 1f;
        float nextUpdate;

        void Update()
        {
            if (Time.time < nextUpdate)
                return;
            nextUpdate = Time.time + 0.1f;
            TerminusSounds.ApplyDistanceVolume(gameObject, transform.position, maxDistance, volumeMultiplier);
        }
    }

}
