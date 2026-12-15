using Mono.Cecil.Cil;
using MonoMod.Cil;
using RoR2;
using TerminusSurvivor.Components;
using UnityEngine;

namespace TerminusSurvivor.Modules
{
    /// <summary>
    /// Camera patches instead of overwriting camera params, following
    /// ZetSizeController. The camera distance scales with the body's size and
    /// the pivot gets a half-height offset, so other camera mods keep working.
    /// </summary>
    internal static class TerminusCamera
    {
        internal static void Init()
        {
            try
            {
                IL.RoR2.CameraModes.CameraModePlayerBasic.UpdateInternal += PatchCameraDistance;
                IL.RoR2.CameraModes.CameraModePlayerBasic.CalculateTargetPivotPosition += PatchPivotHeight;
                Log.Message("Camera patches applied.");
            }
            catch (System.Exception exception)
            {
                Log.Warning("Camera patches failed: " + exception.Message);
            }
        }

        static void PatchCameraDistance(ILContext il)
        {
            ILCursor cursor = new ILCursor(il);
            const int directionIndex = 13;
            if (!cursor.TryGotoNext(x => x.MatchStloc(directionIndex)))
            {
                Log.Warning("Camera distance hook failed to match.");
                return;
            }

            cursor.Index += 1;
            cursor.Emit(OpCodes.Ldloc, directionIndex);
            cursor.Emit(OpCodes.Ldloc, 1);
            cursor.EmitDelegate<System.Func<Vector3, CameraRigController, Vector3>>((direction, camRig) =>
            {
                CharacterBody body = camRig.targetBody;
                if (!body || !body.healthComponent || !body.healthComponent.alive)
                    return direction;
                return direction * body.currentScale * (1f + CinematicBoost(body));
            });
            cursor.Emit(OpCodes.Stloc, directionIndex);
        }

        static float cinematicBoost;

        /// <summary>Smoothed extra distance while Reanimate plays, then back to normal.</summary>
        static float CinematicBoost(CharacterBody body)
        {
            TerminusApoptosis apoptosis = body ? body.GetComponent<TerminusApoptosis>() : null;
            float target = apoptosis && apoptosis.IsReanimating ? 0.35f : 0f;
            cinematicBoost = Mathf.MoveTowards(cinematicBoost, target, Time.deltaTime * 0.8f);
            return cinematicBoost;
        }

        static void PatchPivotHeight(ILContext il)
        {
            ILCursor cursor = new ILCursor(il);
            if (!cursor.TryGotoNext(
                x => x.MatchLdflda<CharacterCameraParamsData>("pivotVerticalOffset"),
                x => x.MatchLdfld<HG.BlendableTypes.BlendableFloat>("value")))
            {
                Log.Warning("Camera pivot hook failed to match.");
                return;
            }

            cursor.Index += 2;
            cursor.Emit(OpCodes.Ldloc, 0);
            cursor.EmitDelegate<System.Func<float, CameraRigController, float>>((vertical, camRig) =>
            {
                CharacterBody body = camRig.targetBody;
                if (!body || !body.healthComponent || !body.healthComponent.alive)
                    return vertical;
                float currentScale = body.currentScale;
                float halfHeight = Mathf.Abs(body.corePosition.y - body.footPosition.y);
                float originalHalfHeight = halfHeight / currentScale;
                float heightVerticalOffset = originalHalfHeight * (currentScale - 1f);
                return vertical * currentScale + heightVerticalOffset;
            });
        }
    }
}
