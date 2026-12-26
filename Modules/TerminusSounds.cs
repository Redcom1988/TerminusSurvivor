using static AkSoundEngine;
using R2API;
using RoR2;
using TerminusSurvivor.Components;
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
        internal static string[] RiftLandEvents = { "Play_lazarus_mvt_land_play" };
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

        static void Play(CharacterBody body, string[] events, Vector3 position,
            float volumeMultiplier = 1f, float? verticalMomentum = null, int? consecutiveShot = null,
            bool distorted = false)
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
            ApplyObjectRtpc(sourceObject, body, verticalMomentum, consecutiveShot);
            if (distorted)
                AkSoundEngine.SetRTPCValue("OathDistort", 100f, sourceObject);
            ApplyOutputVolume(sourceObject, volumeMultiplier);
            uint playingId = Util.PlaySound(eventName, sourceObject);
            if (playingId != 0)
            {
                float destroyAfter = eventDurations.TryGetValue(eventName, out float duration) ? duration + 0.1f : 6f;
                UnityEngine.Object.Destroy(sourceObject, destroyAfter);
                return;
            }
            UnityEngine.Object.Destroy(sourceObject);
        }

        // RTPCs are set on the source game object, not globally. Otherwise two
        // Terminus bodies on one machine change each other's pitch and volume.
        static void ApplyObjectRtpc(GameObject target, CharacterBody body,
            float? verticalMomentum = null, int? consecutiveShot = null)
        {
            if (!target)
                return;
            if (body)
                AkSoundEngine.SetRTPCValue("TerminusScale", ScaleRtpc(body), target);
            if (verticalMomentum.HasValue)
                AkSoundEngine.SetRTPCValue("VerticalMomentum", verticalMomentum.Value, target);
            if (consecutiveShot.HasValue)
                AkSoundEngine.SetRTPCValue("ConsecutiveShot", consecutiveShot.Value, target);
        }

        internal static float ScaleRtpc(CharacterBody body)
        {
            if (!body)
                return TerminusTuning.TerminusScaleRtpcMin;
            float scale = TerminusSeethingRage.ScaleFactor(body);
            return Mathf.Lerp(TerminusTuning.TerminusScaleRtpcMin, TerminusTuning.TerminusScaleRtpcMax,
                Mathf.Clamp01((scale - 1f) /
                Mathf.Max(0.01f, 100f * TerminusTuning.SeethingRageScalePerPercent)));
        }

        internal static void UpdateBodyRtpc(GameObject target, CharacterBody body)
        {
            if (!target || !body)
                return;
            AkSoundEngine.SetRTPCValue("TerminusScale", ScaleRtpc(body), target);
        }

        // Wwise attenuation handles distance. This only applies config volume
        // and the optional layered volume multiplier, and binds the listener.
        static void ApplyOutputVolume(GameObject sourceObject, float volumeMultiplier)
        {
            if (!sourceObject)
                return;
            List<AkAudioListener> listeners = AkAudioListener.DefaultListeners.ListenerList;
            float volume = Mathf.Clamp01(volumeMultiplier);
            for (int i = 0; i < listeners.Count; i++)
            {
                if (listeners[i])
                {
                    AkSoundEngine.SetGameObjectOutputBusVolume(sourceObject,
                        listeners[i].gameObject, volume);
                }
            }
        }

        // Blast volleys fire several shots close together. Throttle per body
        // and trim volume so overlapping identical samples do not stack into a
        // very loud blast. A second Terminus on the same machine keeps its own
        // timer.
        const float CalamityFireVolume = 0.8f;
        const float CalamityImpactVolume = 0.65f;
        const float CalamityFireMinInterval = 0.05f;
        const float CalamityImpactMinInterval = 0.06f;
        static readonly Dictionary<int, float> lastCalamityFireTimes = new Dictionary<int, float>();
        static readonly Dictionary<int, float> lastCalamityImpactTimes = new Dictionary<int, float>();

        static bool ShouldPlay(Dictionary<int, float> times, CharacterBody body, float interval)
        {
            if (times.Count > 64)
            {
                List<int> stale = null;
                foreach (KeyValuePair<int, float> pair in times)
                {
                    if (Time.time - pair.Value > 10f)
                    {
                        if (stale == null)
                            stale = new List<int>();
                        stale.Add(pair.Key);
                    }
                }
                if (stale != null)
                {
                    for (int i = 0; i < stale.Count; i++)
                        times.Remove(stale[i]);
                }
            }
            int key = body ? body.GetInstanceID() : 0;
            if (times.TryGetValue(key, out float last) && Time.time - last < interval)
                return false;
            times[key] = Time.time;
            return true;
        }

        internal static void PlayAxeSwing(CharacterBody body, Vector3 position) =>
            Play(body, AxeSwingEvents, position);
        internal static void PlayAxeImpact(CharacterBody body, Vector3 position) =>
            Play(body, AxeImpactEvents, position);
        internal static void PlayCalamityFire(CharacterBody body, Vector3 position, int consecutiveShot)
        {
            if (!ShouldPlay(lastCalamityFireTimes, body, CalamityFireMinInterval))
                return;
            Play(body, CalamityFireEvents, position, CalamityFireVolume, null,
                Mathf.Max(1, consecutiveShot));
        }
        internal static void PlayCalamityImpact(CharacterBody body, Vector3 position, int consecutiveShot)
        {
            if (!ShouldPlay(lastCalamityImpactTimes, body, CalamityImpactMinInterval))
                return;
            Play(body, CalamityImpactEvents, position, CalamityImpactVolume, null,
                Mathf.Max(1, consecutiveShot));
        }
        internal static void PlayCalamityTail(CharacterBody body, Vector3 position, int consecutiveShot = 1) =>
            Play(body, CalamityTailEvents, position, 1f, null, Mathf.Max(1, consecutiveShot));
        internal static void PlaySiphonActivate(CharacterBody body, Vector3 position, bool distorted = false) =>
            Play(body, SiphonActivateEvents, position, 1f, null, null, distorted);
        internal static void PlaySiphonEnd(CharacterBody body, Vector3 position, bool distorted = false) =>
            Play(body, SiphonEndEvents, position, 1f, null, null, distorted);
        internal static void PlaySiphonImpact(CharacterBody body, Vector3 position) =>
            Play(body, SiphonImpactEvents, position);
        internal static void PlaySiphonCharge(CharacterBody body, Vector3 position) =>
            Play(body, SiphonChargeEvents, position);
        internal static void PlayShatterfallLeap(CharacterBody body, Vector3 position) =>
            Play(body, ShatterfallLeapEvents, position);
        internal static void PlayShatterfallImpact(CharacterBody body, Vector3 position, float verticalMomentum) =>
            Play(body, ShatterfallImpactEvents, position, 1f, verticalMomentum);
        internal static void PlayUltimateActivation(CharacterBody body, Vector3 position) =>
            Play(body, UltimateActivationEvents, position);
        internal static void PlayUltimateForming(CharacterBody body, Vector3 position) =>
            Play(body, UltimateFormingEvents, position);
        internal static void PlayUltimateExplosion(CharacterBody body, Vector3 position) =>
            Play(body, UltimateExplosionEvents, position);
        internal static void PlayWalk(CharacterBody body, Vector3 position) =>
            Play(body, WalkEvents, position);
        internal static void PlayJump(CharacterBody body, Vector3 position) =>
            Play(body, JumpEvents, position);
        internal static void PlayLand(CharacterBody body, Vector3 position, float verticalMomentum) =>
            Play(body, LandEvents, position, 1f, verticalMomentum);
        internal static void PlayRiftLand(CharacterBody body, Vector3 position) =>
            Play(body, RiftLandEvents, position, 1f, 100f);
        internal static void PlayArmorHeavy(CharacterBody body, Vector3 position, float volumeMultiplier = 1f) =>
            Play(body, ArmorHeavyEvents, position, volumeMultiplier);

        internal static GameObject StartSiphonLoop(GameObject owner, bool distorted = false)
        {
            if (!owner || !UseWwise || SiphonLoopEvents.Length == 0)
                return null;

            GameObject loopObject = new GameObject("TerminusSiphonLoop");
            loopObject.transform.SetParent(owner.transform, false);
            loopObject.transform.localPosition = Vector3.zero;
            loopObject.AddComponent<AkGameObj>();
            ApplyObjectRtpc(loopObject, owner.GetComponent<CharacterBody>());
            if (distorted)
                AkSoundEngine.SetRTPCValue("OathDistort", 100f, loopObject);
            ApplyOutputVolume(loopObject, 1f);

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

}
