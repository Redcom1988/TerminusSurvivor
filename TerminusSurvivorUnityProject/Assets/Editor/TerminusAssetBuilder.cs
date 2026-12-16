using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using TMPro;
using UnityEngine.UI;
using UnityEngine;

public static class TerminusAssetBuilder
{
    const string AssetsFolder = "Assets/TerminusAssets";
    const string FbxPath = AssetsFolder + "/terminus_unity.fbx";
    const string AbominableFbxPath = AssetsFolder + "/terminus_abominable.fbx";
    const string TextureFolder = AssetsFolder + "/Textures";
    const string MaterialFolder = AssetsFolder + "/Materials";
    const string PrefabFolder = AssetsFolder + "/Prefabs";
    const string ControllerPath = AssetsFolder + "/animTerminus.controller";
    const string ModelPrefabPath = PrefabFolder + "/mdlTerminus.prefab";
    const string AbominablePrefabPath = PrefabFolder + "/mdlTerminusAbominable.prefab";
    const string DisplayPrefabPath = PrefabFolder + "/TerminusDisplay.prefab";
    const string HudPrefabPath = PrefabFolder + "/TerminusHud.prefab";
    const string AimClipFolder = AssetsFolder + "/AimClips";
    const string BundleName = "terminusassetbundle";
    const string BundleOutput = "AssetBundles";

    [MenuItem("Terminus/Dump Renderers")]
    public static void DumpRenderers()
    {
        Dump(FbxPath);
        Dump(AbominableFbxPath);
    }

    static void Dump(string path)
    {
        GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (source == null)
        {
            Debug.Log("DUMP missing " + path);
            return;
        }
        SkinnedMeshRenderer[] renderers = source.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        Debug.Log("DUMP " + path + " renderers=" + renderers.Length);
        foreach (SkinnedMeshRenderer renderer in renderers)
            Debug.Log("DUMP obj=" + renderer.gameObject.name +
                      " mesh=" + (renderer.sharedMesh ? renderer.sharedMesh.name : "null") +
                      " mat=" + (renderer.sharedMaterial ? renderer.sharedMaterial.name : "null") +
                      " bones=" + renderer.bones.Length);
    }

    [MenuItem("Terminus/Build Asset Bundle")]
    public static void BuildAssetBundle()
    {
        Directory.CreateDirectory(MaterialFolder);
        Directory.CreateDirectory(PrefabFolder);
        Directory.CreateDirectory(BundleOutput);
        AssetDatabase.Refresh();

        ModelImporter importer = AssetImporter.GetAtPath(FbxPath) as ModelImporter;
        if (importer == null)
            throw new InvalidOperationException("Terminus FBX was not imported: " + FbxPath);

        importer.animationType = ModelImporterAnimationType.Generic;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.importAnimation = true;
        importer.importCameras = false;
        importer.importLights = false;
        importer.optimizeGameObjects = false;
        importer.animationCompression = ModelImporterAnimationCompression.KeyframeReduction;
        importer.animationWrapMode = WrapMode.Once;
        importer.isReadable = false;
        importer.bakeAxisConversion = false;
        importer.useFileScale = true;
        importer.globalScale = 1f;
        ConfigureClips(importer);
        importer.SaveAndReimport();
        AssetDatabase.Refresh();

        AnimationClip[] clips = AssetDatabase.LoadAllAssetsAtPath(FbxPath)
            .OfType<AnimationClip>()
            .Where(clip => !clip.name.StartsWith("__preview__"))
            .ToArray();
        Debug.Log("TERMINUS_CLIPS " + clips.Length);
        foreach (AnimationClip clip in clips)
            Debug.Log("TERMINUS_CLIP " + clip.name + " " + clip.length.ToString("0.###"));
        if (clips.Length < 60)
            throw new InvalidOperationException("Terminus FBX animation import is incomplete: " + clips.Length);
        foreach (AnimationClip clip in clips)
        {
            clip.wrapMode = IsLoopingClip(clip.name) ? WrapMode.Loop : WrapMode.Once;
            EditorUtility.SetDirty(clip);
        }
        string[] aimClipPaths;
        AnimationClip[] aimClips = CreateAimClips(clips, out aimClipPaths);
        AnimationClip[] allClips = clips.Concat(aimClips).ToArray();

        foreach (string file in Directory.GetFiles(TextureFolder, "*.png"))
            ConfigureTexture(file.Replace("\\", "/"), file.Contains("_nrm"));

        Material bodyMaterial = CreateMaterial("matTerminusBody", "t_pc_terminus_skin00a");
        Material headMaterial = CreateMaterial("matTerminusHead", "t_acc_terminus_skin00a");
        Material crystalMaterial = CreateMaterial("matTerminusCrystal", "t_dpl_terminus_crystal_skin00a");
        Material weaponMaterial = CreateMaterial("matTerminusWeapon", "t_wep_terminus_skin01a_1p");
        Material abomBodyMaterial = CreateMaterial("matTerminusAbomBody", "t_pc_terminus_id1_skin02a");
        Material abomHeadMaterial = CreateMaterial("matTerminusAbomHead", "t_pc_terminus_id2_skin02a");
        Material abomWeaponMaterial = CreateMaterial("matTerminusAbomWeapon", "t_wep_terminus_skin02a_1p");

        AnimatorController controller = CreateController(allClips);
        GameObject modelPrefab = CreateModelPrefab(FbxPath, ModelPrefabPath, "mdlTerminus",
            controller, bodyMaterial, headMaterial, crystalMaterial, weaponMaterial);
        CreateDisplayPrefab(modelPrefab);
        CreateHudPrefab();

        // Abominable skin: meshes and materials only, no animation.
        ModelImporter abomImporter = AssetImporter.GetAtPath(AbominableFbxPath) as ModelImporter;
        if (abomImporter == null)
            throw new InvalidOperationException("Abominable FBX was not imported: " + AbominableFbxPath);
        abomImporter.animationType = ModelImporterAnimationType.Generic;
        abomImporter.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        abomImporter.importAnimation = false;
        abomImporter.importCameras = false;
        abomImporter.importLights = false;
        abomImporter.optimizeGameObjects = false;
        abomImporter.isReadable = false;
        abomImporter.bakeAxisConversion = false;
        abomImporter.useFileScale = true;
        abomImporter.globalScale = 1f;
        abomImporter.SaveAndReimport();
        AssetDatabase.Refresh();
        CreateModelPrefab(AbominableFbxPath, AbominablePrefabPath, "mdlTerminusAbominable",
            null, abomBodyMaterial, abomHeadMaterial, null, abomWeaponMaterial);

        string[] textures = Directory.GetFiles(TextureFolder, "*.png")
            .Select(path => path.Replace("\\", "/"))
            .ToArray();
        string[] assets = new[]
        {
            FbxPath,
            AbominableFbxPath,
            ControllerPath,
            ModelPrefabPath,
            AbominablePrefabPath,
            DisplayPrefabPath,
            HudPrefabPath,
            MaterialFolder + "/matTerminusBody.mat",
            MaterialFolder + "/matTerminusHead.mat",
            MaterialFolder + "/matTerminusCrystal.mat",
            MaterialFolder + "/matTerminusWeapon.mat",
            MaterialFolder + "/matTerminusAbomBody.mat",
            MaterialFolder + "/matTerminusAbomHead.mat",
            MaterialFolder + "/matTerminusAbomWeapon.mat",
        }.Concat(textures).Concat(aimClipPaths).ToArray();

        AssetBundleBuild[] buildMap =
        {
            new AssetBundleBuild
            {
                assetBundleName = BundleName,
                assetNames = assets
            }
        };
        AssetBundleManifest result = BuildPipeline.BuildAssetBundles(
            BundleOutput, buildMap, BuildAssetBundleOptions.None, BuildTarget.StandaloneWindows64);
        Debug.Log("TERMINUS_BUNDLE_RESULT " + result);
        if (result == null)
            throw new InvalidOperationException("Terminus asset bundle build failed.");
        Debug.Log("TERMINUS_BUNDLE_BUILT");
    }

    static bool IsLoopingClip(string clipName)
    {
        // Unity names clips "<armature>|clip", so match on the simple name.
        int separator = clipName.LastIndexOf('|');
        string simpleName = separator >= 0 ? clipName.Substring(separator + 1) : clipName;
        return simpleName.StartsWith("idle_") || simpleName.StartsWith("run_") ||
               simpleName.StartsWith("ability_q_run_") ||
               simpleName == "ability_q_idle" || simpleName.EndsWith("_waitloop");
    }

    // fire_01 swings until frame 20, holds until frame 55, then returns to idle.
    // Split it so the hold can loop and the return can play on its own.
    // Loop flags are set on the importer, so they survive reimports.
    static void ConfigureClips(ModelImporter importer)
    {
        ModelImporterClipAnimation[] defaults = importer.defaultClipAnimations;
        System.Collections.Generic.List<ModelImporterClipAnimation> result =
            new System.Collections.Generic.List<ModelImporterClipAnimation>();
        int spliced = 0;
        foreach (ModelImporterClipAnimation clip in defaults)
        {
            if (clip.name.EndsWith("ability_rmb"))
            {
                // Frames 0-2 are the shoot pose (held while firing); the rest
                // is the transition back to idle.
                result.Add(CreateRange(clip, "ability_rmb_fire", 0, 2, true));
                result.Add(CreateRange(clip, "ability_rmb_return", 2, 13, false));
                continue;
            }
            if (!clip.name.EndsWith("fire_01"))
            {
                clip.loopTime = IsLoopingClip(clip.name);
                result.Add(clip);
                continue;
            }
            spliced++;
            result.Add(CreateRange(clip, "fire_01_swing", 0, 20, false));
            result.Add(CreateRange(clip, "fire_01_waitloop", 20, 55, true));
            result.Add(CreateRange(clip, "fire_01_return", 55, 98, false));
        }
        importer.clipAnimations = result.ToArray();
        Debug.Log("TERMINUS_SPLICED " + spliced);
    }

    static ModelImporterClipAnimation CreateRange(ModelImporterClipAnimation source,
        string name, int firstFrame, int lastFrame, bool loop)
    {
        return new ModelImporterClipAnimation
        {
            name = name,
            takeName = source.takeName,
            firstFrame = firstFrame,
            lastFrame = lastFrame,
            loopTime = loop,
            loopPose = loop,
            lockRootRotation = source.lockRootRotation,
            lockRootHeightY = source.lockRootHeightY,
            lockRootPositionXZ = source.lockRootPositionXZ,
            keepOriginalOrientation = source.keepOriginalOrientation,
            keepOriginalPositionY = source.keepOriginalPositionY,
            keepOriginalPositionXZ = source.keepOriginalPositionXZ,
        };
    }

    // Gesture clips are authored as full-body swings. The Gesture layer plays
    // them with the torso Aim layer on, so make variants that keep only the
    // shoulder, arm, hand, finger, and weapon curves. Spine, neck, head, hips,
    // and legs come from the base layer and the Aim layer.
    static readonly string[] AimClipSources =
    {
        "fire_01_swing", "fire_01_waitloop", "fire_01_return", "fire_02",
        "ability_rmb_fire", "ability_rmb_return"
    };

    static readonly string[] AimBoneTokens =
    {
        "clavicle", "shoulder", "upperarm", "forearm", "hand", "finger",
        "wep", "weapon", "prop", "muzzle", "axeblur"
    };

    static bool IsAimBonePath(string path)
    {
        if (string.IsNullOrEmpty(path))
            return false;
        int slash = path.LastIndexOf('/');
        string leaf = (slash >= 0 ? path.Substring(slash + 1) : path).ToLowerInvariant();
        return AimBoneTokens.Any(token => leaf.Contains(token));
    }

    static AnimationClip[] CreateAimClips(AnimationClip[] clips, out string[] paths)
    {
        AssetDatabase.DeleteAsset(AimClipFolder);
        AssetDatabase.CreateFolder(AssetsFolder, "AimClips");
        System.Collections.Generic.List<AnimationClip> result = new System.Collections.Generic.List<AnimationClip>();
        System.Collections.Generic.List<string> assetPaths = new System.Collections.Generic.List<string>();
        foreach (string sourceName in AimClipSources)
        {
            AnimationClip source = FindClip(clips, sourceName);
            if (!source)
            {
                Debug.LogWarning("Aim clip source missing: " + sourceName);
                continue;
            }
            AnimationClip aimed = new AnimationClip();
            aimed.name = sourceName + "_aim";
            aimed.frameRate = source.frameRate;
            aimed.wrapMode = source.wrapMode;
            aimed.legacy = false;
            int copied = 0;
            foreach (EditorCurveBinding binding in AnimationUtility.GetCurveBindings(source))
            {
                if (!IsAimBonePath(binding.path))
                    continue;
                AnimationCurve curve = AnimationUtility.GetEditorCurve(source, binding);
                if (curve == null)
                    continue;
                AnimationUtility.SetEditorCurve(aimed, binding, curve);
                copied++;
            }
            string path = AimClipFolder + "/" + aimed.name + ".anim";
            AssetDatabase.CreateAsset(aimed, path);
            result.Add(aimed);
            assetPaths.Add(path);
            Debug.Log("TERMINUS_AIM_CLIP " + aimed.name + " curves=" + copied);
        }
        AssetDatabase.SaveAssets();
        paths = assetPaths.ToArray();
        return result.ToArray();
    }

    static AnimationClip FindClip(AnimationClip[] clips, string simpleName)
    {
        return clips.FirstOrDefault(clip =>
            string.Equals(clip.name, simpleName, StringComparison.OrdinalIgnoreCase) ||
            clip.name.EndsWith("|" + simpleName, StringComparison.OrdinalIgnoreCase));
    }

    static void ConfigureTexture(string path, bool normalMap)
    {
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (!importer)
            return;
        importer.textureType = normalMap ? TextureImporterType.NormalMap : TextureImporterType.Default;
        importer.sRGBTexture = !normalMap;
        importer.maxTextureSize = 2048;
        importer.SaveAndReimport();
    }

    static Texture2D LoadTexture(string fileName)
    {
        string path = TextureFolder + "/" + fileName;
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static Material CreateMaterial(string name, string texturePrefix)
    {
        string path = MaterialFolder + "/" + name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            material = new Material(Shader.Find("Standard"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.shader = Shader.Find("Standard");
        Texture2D diffuse = LoadTexture(texturePrefix + "_diff.png");
        Texture2D normal = LoadTexture(texturePrefix + "_nrm.png");
        if (diffuse)
            material.SetTexture("_MainTex", diffuse);
        if (normal)
        {
            material.SetTexture("_BumpMap", normal);
            material.EnableKeyword("_NORMALMAP");
        }
        material.SetFloat("_Glossiness", 0.15f);
        EditorUtility.SetDirty(material);
        return material;
    }

    static AnimatorController CreateController(AnimationClip[] clips)
    {
        AssetDatabase.DeleteAsset(ControllerPath);
        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        AnimationClip idle = FindClip(clips, "idle_com") ?? clips[0];

        AddFloat(controller, "MoveX");
        AddFloat(controller, "MoveY");
        AddFloat(controller, "LocomotionSpeed", 1f);
        AddFloat(controller, "VerticalSpeed");
        AddBool(controller, "Grounded", true);

        // ---- Base layer: 8-way locomotion plus air states ----
        AnimatorState locomotion = controller.CreateBlendTreeInController("Locomotion", out BlendTree tree, 0);
        tree.blendType = BlendTreeType.FreeformDirectional2D;
        tree.blendParameter = "MoveX";
        tree.blendParameterY = "MoveY";
        tree.useAutomaticThresholds = false;
        AddBlendMotion(tree, clips, "idle_com", 0f, 0f);
        AddBlendMotion(tree, clips, "run_com_f", 0f, 1f);
        AddBlendMotion(tree, clips, "run_com_b", 0f, -1f);
        AddBlendMotion(tree, clips, "run_com_l", -1f, 0f);
        AddBlendMotion(tree, clips, "run_com_r", 1f, 0f);
        AddBlendMotion(tree, clips, "run_com_fl", -1f, 1f);
        AddBlendMotion(tree, clips, "run_com_fr", 1f, 1f);
        AddBlendMotion(tree, clips, "run_com_bl", -1f, -1f);
        AddBlendMotion(tree, clips, "run_com_br", 1f, -1f);

        AnimatorStateMachine baseMachine = controller.layers[0].stateMachine;
        baseMachine.defaultState = locomotion;
        locomotion.speedParameter = "LocomotionSpeed";
        locomotion.speedParameterActive = true;
        // Named state for display previews that play "Idle" directly.
        AddState(baseMachine, "Idle", idle);
        AnimatorState jump = AddState(baseMachine, "Jump", FindClip(clips, "jump_com_upstate"));
        AnimatorState fall = AddState(baseMachine, "Fall", FindClip(clips, "jump_com_downstate"));
        AnimatorState land = AddState(baseMachine, "Land", FindClip(clips, "jump_com_land"));
        AddTransition(locomotion, jump, AnimatorConditionMode.IfNot, 0f, "Grounded");
        AddTransition(locomotion, fall, AnimatorConditionMode.Less, 0f, "VerticalSpeed");
        AddTransition(jump, fall, AnimatorConditionMode.Less, 0f, "VerticalSpeed");
        AddTransition(jump, land, AnimatorConditionMode.If, 0f, "Grounded");
        AddTransition(fall, land, AnimatorConditionMode.If, 0f, "Grounded");
        AddExitTimeTransition(land, locomotion, 0.9f);

        // Turn in place, like Drogoz: only while standing still and rotating.
        AddBool(controller, "TurnLeft");
        AddBool(controller, "TurnRight");
        AnimatorState turnLeft = AddState(baseMachine, "TurnLeft", FindClip(clips, "turn_com_l90"));
        AnimatorState turnRight = AddState(baseMachine, "TurnRight", FindClip(clips, "turn_com_r90"));
        AddTransition(locomotion, turnLeft, AnimatorConditionMode.If, 0f, "TurnLeft");
        AddTransition(locomotion, turnRight, AnimatorConditionMode.If, 0f, "TurnRight");
        AddTransition(turnLeft, locomotion, AnimatorConditionMode.IfNot, 0f, "TurnLeft");
        AddTransition(turnRight, locomotion, AnimatorConditionMode.IfNot, 0f, "TurnRight");

        // Aim layer: 9 one-frame aim poses, driven by AimX/AimY. It sits BELOW
        // the gesture layer, so a swing fully overrides the aim pose instead of
        // blending with it, while the torso still aims when nothing is playing.

        // ---- Gesture layer: spliced axe combo and blast ----
        AnimatorStateMachine gesture = AddLayer(controller, "Gesture, Override", 1f);
        // Upper body only, so the legs keep their locomotion.
        SetLayerMask(controller, "Gesture, Override", UpperBodyMask());
        AnimatorState gestureEmpty = AddState(gesture, "Empty");
        gesture.defaultState = gestureEmpty;
        // 50% longer swings: play the axe clips at two thirds speed.
        AnimatorState shoot = AddState(gesture, "Shoot",
            FindClip(clips, "fire_01_swing_aim") ?? FindClip(clips, "fire_01_swing") ?? FindClip(clips, "fire_01") ?? idle);
        shoot.speed = 1f;
        AnimatorState waitLoop = AddState(gesture, "WaitLoop",
            FindClip(clips, "fire_01_waitloop_aim") ?? FindClip(clips, "fire_01_waitloop"));
        AnimatorState axeReturn = AddState(gesture, "Return",
            FindClip(clips, "fire_01_return_aim") ?? FindClip(clips, "fire_01_return"));
        AnimatorState shoot2 = AddState(gesture, "Shoot2",
            FindClip(clips, "fire_02_aim") ?? FindClip(clips, "fire_02") ?? idle);
        shoot2.speed = 1f;
        AnimatorState blastState = AddState(gesture, "Blast",
            FindClip(clips, "ability_rmb_fire_aim") ?? FindClip(clips, "ability_rmb_fire") ?? idle);
        // The shoot pose loops while the volley fires; C# plays the return.
        AnimatorState blastReturn = AddState(gesture, "BlastReturn",
            FindClip(clips, "ability_rmb_return_aim") ?? FindClip(clips, "ability_rmb_return"));
        // Plays the return backwards, quickly, as the enter animation.
        AnimatorState blastEnter = AddState(gesture, "BlastEnter",
            FindClip(clips, "ability_rmb_return_aim") ?? FindClip(clips, "ability_rmb_return"));
        blastEnter.speed = -2f;
        AddExitTimeTransition(blastReturn, gestureEmpty, 1f);
        AddExitTimeTransition(shoot, waitLoop, 1f);
        AddExitTimeTransition(waitLoop, axeReturn, 1f);
        AddExitTimeTransition(axeReturn, gestureEmpty, 0.95f);
        AddExitTimeTransition(shoot2, gestureEmpty, 1f);

        // ---- Full body layer: Shatterfall, Unfinished Death, death ----
        AnimatorStateMachine fullBody = AddLayer(controller, "FullBody, Override", 1f);
        AnimatorState fullBodyEmpty = AddState(fullBody, "Empty");
        fullBody.defaultState = fullBodyEmpty;
        AddState(fullBody, "PreJump", FindClip(clips, "ability_f_prejump"));
        AddState(fullBody, "Roll", FindClip(clips, "ability_f_upstate") ?? idle);
        AddState(fullBody, "Apex", FindClip(clips, "ability_f_apex"));
        AddState(fullBody, "Slam", FindClip(clips, "ability_f_downstate"));
        AnimatorState fallLand = AddState(fullBody, "FallLand", FindClip(clips, "ability_f_land"));
        AddState(fullBody, "UltAssemble", FindClip(clips, "ability_ult_assemble"));
        AddState(fullBody, "UltCharge", FindClip(clips, "ability_ult_charge"));
        AnimatorState ultExplode = AddState(fullBody, "UltExplode", FindClip(clips, "ability_ult_explode"));
        AddState(fullBody, "Death", FindClip(clips, "death"));
        // One-shot states must hand control back, or the layer holds their last frame.
        AddExitTimeTransition(fallLand, fullBodyEmpty, 1f);
        AddExitTimeTransition(ultExplode, fullBodyEmpty, 1f);

        // ---- Special layer: Power Siphon, with its own run and jump set ----
        AnimatorStateMachine special = AddLayer(controller, "Special", 1f);
        int specialIndex = controller.layers.Length - 1;
        AddBool(controller, "Moving");
        AnimatorState specialEmpty = AddState(special, "Empty");
        special.defaultState = specialEmpty;
        AnimatorState qIntro = AddState(special, "QIntro", FindClip(clips, "ability_q_intro"));
        AnimatorState qIdle = AddState(special, "QIdle", FindClip(clips, "ability_q_idle"));
        AnimatorState qOutro = AddState(special, "QOutro", FindClip(clips, "ability_q_outro"));
        AnimatorState qRun = controller.CreateBlendTreeInController("QRun", out BlendTree qRunTree, specialIndex);
        qRunTree.blendType = BlendTreeType.FreeformDirectional2D;
        qRunTree.blendParameter = "MoveX";
        qRunTree.blendParameterY = "MoveY";
        qRunTree.useAutomaticThresholds = false;
        AddBlendMotion(qRunTree, clips, "ability_q_run_com_f", 0f, 1f);
        AddBlendMotion(qRunTree, clips, "ability_q_run_com_b", 0f, -1f);
        AddBlendMotion(qRunTree, clips, "ability_q_run_com_l", -1f, 0f);
        AddBlendMotion(qRunTree, clips, "ability_q_run_com_r", 1f, 0f);
        AddBlendMotion(qRunTree, clips, "ability_q_run_com_fl", -1f, 1f);
        AddBlendMotion(qRunTree, clips, "ability_q_run_com_fr", 1f, 1f);
        AddBlendMotion(qRunTree, clips, "ability_q_run_com_bl", -1f, -1f);
        AddBlendMotion(qRunTree, clips, "ability_q_run_com_br", 1f, -1f);
        AnimatorState qJump = AddState(special, "QJump", FindClip(clips, "ability_q_jump_upstate"));
        AnimatorState qFall = AddState(special, "QFall", FindClip(clips, "ability_q_jump_downstate"));
        AnimatorState qLand = AddState(special, "QLand", FindClip(clips, "ability_q_jump_land"));

        AddTransition(qIdle, qRun, AnimatorConditionMode.If, 0f, "Moving");
        AddTransition(qRun, qIdle, AnimatorConditionMode.IfNot, 0f, "Moving");
        AddTransition(qIdle, qJump, AnimatorConditionMode.IfNot, 0f, "Grounded");
        AddTransition(qRun, qJump, AnimatorConditionMode.IfNot, 0f, "Grounded");
        AddTransition(qJump, qFall, AnimatorConditionMode.Less, 0f, "VerticalSpeed");
        AddTransition(qJump, qLand, AnimatorConditionMode.If, 0f, "Grounded");
        AddTransition(qFall, qLand, AnimatorConditionMode.If, 0f, "Grounded");
        AddExitTimeTransition(qLand, qIdle, 0.8f);
        AddExitTimeTransition(qOutro, specialEmpty, 1f);

        // Aim last: with a torso-only mask it pitches the torso over the swing.
        AddAimLayer(controller, clips);

        AssetDatabase.SaveAssets();
        return controller;
    }

    static AnimatorStateMachine AddLayer(AnimatorController controller, string layerName, float weight)
    {
        controller.AddLayer(layerName);
        int index = controller.layers.Length - 1;
        AnimatorControllerLayer[] layers = controller.layers;
        layers[index].defaultWeight = weight;
        layers[index].blendingMode = AnimatorLayerBlendingMode.Override;
        controller.layers = layers;
        return controller.layers[index].stateMachine;
    }

    static void SetLayerMask(AnimatorController controller, string layerName, AvatarMask mask)
    {
        int index = System.Array.FindIndex(controller.layers, layer => layer.name == layerName);
        if (index < 0)
            return;
        AnimatorControllerLayer[] layers = controller.layers;
        layers[index].avatarMask = mask;
        controller.layers = layers;
    }

    static AnimatorState AddState(AnimatorStateMachine machine, string stateName, AnimationClip clip = null)
    {
        AnimatorState state = machine.AddState(stateName);
        state.motion = clip;
        if (clip == null && stateName != "Empty")
            Debug.LogWarning("Missing clip for animator state: " + stateName);
        return state;
    }

    static void AddTransition(AnimatorState from, AnimatorState to, AnimatorConditionMode mode,
        float threshold, string parameter)
    {
        AnimatorStateTransition transition = from.AddTransition(to);
        transition.hasExitTime = false;
        transition.duration = 0.1f;
        transition.AddCondition(mode, threshold, parameter);
    }

    static void AddExitTimeTransition(AnimatorState from, AnimatorState to, float exitTime)
    {
        AnimatorStateTransition transition = from.AddTransition(to);
        transition.hasExitTime = true;
        transition.exitTime = exitTime;
        transition.duration = 0.1f;
    }

    static void AddAimLayer(AnimatorController controller, AnimationClip[] clips)
    {
        controller.AddLayer("Aim");
        int index = controller.layers.Length - 1;
        AnimatorControllerLayer[] layers = controller.layers;
        layers[index].defaultWeight = 0f;
        layers[index].blendingMode = AnimatorLayerBlendingMode.Override;
        layers[index].avatarMask = TorsoMask();
        controller.layers = layers;

        AddFloat(controller, "AimX");
        AddFloat(controller, "AimY");
        AddFloat(controller, "AimWeight");

        AnimatorState state = controller.CreateBlendTreeInController("AimBlend", out BlendTree tree, index);
        tree.blendType = BlendTreeType.FreeformCartesian2D;
        tree.blendParameter = "AimX";
        tree.blendParameterY = "AimY";
        tree.useAutomaticThresholds = false;
        AddBlendMotion(tree, clips, "aim_com_cc", 0f, 0f);
        AddBlendMotion(tree, clips, "aim_com_cu", 0f, 1f);
        AddBlendMotion(tree, clips, "aim_com_cd", 0f, -1f);
        AddBlendMotion(tree, clips, "aim_com_lc", -1f, 0f);
        AddBlendMotion(tree, clips, "aim_com_rc", 1f, 0f);
        AddBlendMotion(tree, clips, "aim_com_lu", -1f, 1f);
        AddBlendMotion(tree, clips, "aim_com_ru", 1f, 1f);
        AddBlendMotion(tree, clips, "aim_com_ld", -1f, -1f);
        AddBlendMotion(tree, clips, "aim_com_rd", 1f, -1f);
        controller.layers[index].stateMachine.defaultState = state;

        // While Power Siphon is up, the shield-specific aim poses replace the generic ones.
        AddBool(controller, "Siphoning");
        AnimatorState siphonAim = controller.CreateBlendTreeInController("SiphonAim", out BlendTree siphonTree, index);
        siphonTree.blendType = BlendTreeType.FreeformCartesian2D;
        siphonTree.blendParameter = "AimX";
        siphonTree.blendParameterY = "AimY";
        siphonTree.useAutomaticThresholds = false;
        AddBlendMotion(siphonTree, clips, "ability_q_aim_com_cc", 0f, 0f);
        AddBlendMotion(siphonTree, clips, "ability_q_aim_com_cu", 0f, 1f);
        AddBlendMotion(siphonTree, clips, "ability_q_aim_com_cd", 0f, -1f);
        AddBlendMotion(siphonTree, clips, "ability_q_aim_com_lc", -1f, 0f);
        AddBlendMotion(siphonTree, clips, "ability_q_aim_com_rc", 1f, 0f);
        AddBlendMotion(siphonTree, clips, "ability_q_aim_com_lu", -1f, 1f);
        AddBlendMotion(siphonTree, clips, "ability_q_aim_com_ru", 1f, 1f);
        AddBlendMotion(siphonTree, clips, "ability_q_aim_com_ld", -1f, -1f);
        AddBlendMotion(siphonTree, clips, "ability_q_aim_com_rd", 1f, -1f);
        AddTransition(state, siphonAim, AnimatorConditionMode.If, 0f, "Siphoning");
        AddTransition(siphonAim, state, AnimatorConditionMode.IfNot, 0f, "Siphoning");
    }

    static AvatarMask upperBodyMask;

    static AvatarMask torsoMask;

    static AvatarMask TorsoMask()
    {
        if (torsoMask == null)
            torsoMask = CreateTorsoMask();
        return torsoMask;
    }

    static AvatarMask CreateTorsoMask()
    {
        string maskPath = AssetsFolder + "/animTerminusTorsoMask.mask";
        if (AssetDatabase.LoadAssetAtPath<AvatarMask>(maskPath) != null)
            AssetDatabase.DeleteAsset(maskPath);
        GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
        if (source == null)
            throw new InvalidOperationException("Could not load the Terminus FBX for the torso mask.");

        // Head is left to the base animation so aiming cannot twist it while walking.
        string[] torsoBones = { "spine", "spine1", "spine2", "neck" };
        Transform[] bones = source.GetComponentsInChildren<Transform>(true)
            .Where(bone => torsoBones.Contains(bone.name.ToLowerInvariant()))
            .ToArray();
        AvatarMask mask = new AvatarMask();
        for (int i = 0; i < mask.transformCount; i++)
            mask.SetTransformActive(i, false);
        // recursive=false: recursive=true would also include the arms,
        // hands, and weapon under spine2 and let the Aim layer hide attacks.
        foreach (Transform bone in bones)
            mask.AddTransformPath(bone, false);
        AssetDatabase.CreateAsset(mask, maskPath);
        Debug.Log("TERMINUS_TORSO_BONES " + bones.Length + " MASK_PATHS " + mask.transformCount);
        return mask;
    }

    static AvatarMask UpperBodyMask()
    {
        if (upperBodyMask == null)
            upperBodyMask = CreateUpperBodyMask();
        return upperBodyMask;
    }

    static AvatarMask CreateUpperBodyMask()
    {
        string maskPath = AssetsFolder + "/animTerminusUpperBodyMask.mask";
        if (AssetDatabase.LoadAssetAtPath<AvatarMask>(maskPath) != null)
            AssetDatabase.DeleteAsset(maskPath);
        GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
        if (source == null)
            throw new InvalidOperationException("Could not load the Terminus FBX for the upper-body mask.");

        Transform[] bones = source.GetComponentsInChildren<Transform>(true)
            .Where(IsUpperBodyBone)
            .ToArray();
        AvatarMask mask = new AvatarMask();
        for (int i = 0; i < mask.transformCount; i++)
            mask.SetTransformActive(i, false);
        foreach (Transform bone in bones)
            mask.AddTransformPath(bone, false);
        AssetDatabase.CreateAsset(mask, maskPath);
        Debug.Log("TERMINUS_UPPER_BODY_BONES " + bones.Length + " MASK_PATHS " + mask.transformCount);
        return mask;
    }

    static bool IsUpperBodyBone(Transform bone)
    {
        string name = bone.name.ToLowerInvariant();
        string[] tokens =
        {
            "spine", "neck", "head", "clavicle", "shoulder", "upperarm",
            "forearm", "hand", "finger", "wep", "jaw"
        };
        return tokens.Any(token => name.Contains(token));
    }

    static void AddBlendMotion(BlendTree tree, AnimationClip[] clips, string clipName, float x, float y)
    {
        AnimationClip clip = FindClip(clips, clipName);
        if (clip == null)
        {
            Debug.LogWarning("Aim clip missing: " + clipName);
            return;
        }
        tree.AddChild(clip, new Vector2(x, y));
    }

    static void AddBool(AnimatorController controller, string name, bool defaultValue = false)
    {
        if (controller.parameters.Any(parameter => parameter.name == name))
            return;
        controller.AddParameter(name, AnimatorControllerParameterType.Bool);
        AnimatorControllerParameter[] parameters = controller.parameters;
        parameters[parameters.Length - 1].defaultBool = defaultValue;
        controller.parameters = parameters;
    }

    static void AddFloat(AnimatorController controller, string name, float defaultValue = 0f)
    {
        if (controller.parameters.Any(parameter => parameter.name == name))
            return;
        controller.AddParameter(name, AnimatorControllerParameterType.Float);
        AnimatorControllerParameter[] parameters = controller.parameters;
        parameters[parameters.Length - 1].defaultFloat = defaultValue;
        controller.parameters = parameters;
    }

    static void AddOverrideLayer(AnimatorController controller, string layerName, string stateName, AnimationClip clip)
    {
        controller.AddLayer(layerName);
        int index = controller.layers.Length - 1;
        AnimatorControllerLayer[] layers = controller.layers;
        layers[index].defaultWeight = 1f;
        layers[index].blendingMode = AnimatorLayerBlendingMode.Override;
        controller.layers = layers;

        AnimatorStateMachine machine = controller.layers[index].stateMachine;
        AnimatorState empty = machine.AddState("Empty");
        machine.defaultState = empty;
        AnimatorState state = machine.AddState(stateName);
        state.motion = clip;
    }

    static GameObject CreateModelPrefab(string fbxPath, string prefabPath, string prefabName,
        AnimatorController controller, Material bodyMaterial, Material headMaterial,
        Material crystalMaterial, Material weaponMaterial)
    {
        GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
        if (source == null)
            throw new InvalidOperationException("Could not load model prefab: " + fbxPath);

        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(source);
        instance.name = prefabName;
        // Paladins units are not RoR2 meters. Normalize, then scale at runtime.
        instance.transform.localScale = Vector3.one * 0.01f;

        SkinnedMeshRenderer[] renderers = instance.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        if (renderers.Length == 0)
            throw new InvalidOperationException("No skinned renderers in " + fbxPath);
        foreach (SkinnedMeshRenderer renderer in renderers)
        {
            renderer.sharedMaterial = MaterialForRenderer(renderer,
                bodyMaterial, headMaterial, crystalMaterial, weaponMaterial);
            renderer.updateWhenOffscreen = true;
        }

        Avatar avatar = AssetDatabase.LoadAllAssetsAtPath(fbxPath).OfType<Avatar>().FirstOrDefault();
        Animator animator = instance.GetComponentInChildren<Animator>(true);
        if (animator == null)
            animator = instance.AddComponent<Animator>();
        animator.avatar = avatar;
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
        UnityEngine.Object.DestroyImmediate(instance);
        Debug.Log("TERMINUS_MODEL_RENDERERS " + prefabName + " " + renderers.Length);
        return prefab;
    }

    // Match by material role, because the FBX node names are armature-based
    // (skl_pc_terminus_skin00a.001) and say nothing about body, head, or weapon.
    static Material MaterialForRenderer(SkinnedMeshRenderer renderer, Material bodyMaterial,
        Material headMaterial, Material crystalMaterial, Material weaponMaterial)
    {
        string material = renderer.sharedMaterial ? renderer.sharedMaterial.name.ToLowerInvariant() : string.Empty;
        string name = renderer.gameObject.name.ToLowerInvariant();
        if (material.Contains("_wep_") || name.Contains("wep") || name.Contains("axe"))
            return weaponMaterial ?? bodyMaterial;
        if (material.Contains("_acc_") || name.Contains("head"))
            return headMaterial ?? bodyMaterial;
        if (material.Contains("crystal"))
            return crystalMaterial ?? bodyMaterial;
        return bodyMaterial;
    }

    // ---- Custom HUD: curved Siphon bar with charge pips and percentages ----
    // Arc geometry is mirrored in Components/TerminusHudElement.cs.
    const int ArcTexWidth = 512;
    const int ArcTexHeight = 1024;
    const float ArcRadius = 900f;
    const float ArcCenterX = -516f;
    const float ArcCenterY = 512f;
    const float ArcHalfAngle = 30f;
    const float ArcThickness = 30f;

    static GameObject CreateHudPrefab()
    {
        Sprite arc = LoadOrCreateSprite(TextureFolder + "/texSiphonArcV2.png", GenerateArcTexture);
        Sprite pip = LoadOrCreateSprite(TextureFolder + "/texChargePipDiamond.png", GeneratePipTexture);

        GameObject root = new GameObject("TerminusHud", typeof(RectTransform));
        RectTransform rect = root.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(1f, 0.5f);
        rect.anchorMax = new Vector2(1f, 0.5f);
        rect.pivot = new Vector2(1f, 0.5f);
        rect.anchoredPosition = new Vector2(-220f, 0f);
        rect.sizeDelta = new Vector2(80f, 320f);

        Image back = CreateImageChild(rect, "SiphonBack", arc, Vector2.zero, rect.sizeDelta);
        back.color = new Color(0.05f, 0.05f, 0.07f, 0.85f);

        Image fill = CreateImageChild(rect, "SiphonFill", arc, Vector2.zero, rect.sizeDelta);
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Vertical;
        fill.fillOrigin = (int)Image.OriginVertical.Bottom;
        fill.fillAmount = 0f;
        fill.color = new Color(0.6f, 0.9f, 0.85f, 0.9f);

        // Two columns of pips so a high charge cap stays readable. Each pip is a
        // dark base with a vertical-fill overlay for partial charges.
        for (int i = 0; i < 16; i++)
        {
            Image blip = CreateImageChild(rect, "Blip" + i, pip, Vector2.zero, new Vector2(20f, 20f));
            blip.color = new Color(0.10f, 0.10f, 0.12f, 0.85f);

            Image fillImage = CreateImageChild(blip.rectTransform, "Fill", pip, Vector2.zero, Vector2.zero);
            RectTransform fillRect = fillImage.rectTransform;
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.sizeDelta = Vector2.zero;
            fillImage.type = Image.Type.Filled;
            fillImage.fillMethod = Image.FillMethod.Vertical;
            fillImage.fillOrigin = (int)Image.OriginVertical.Bottom;
            fillImage.fillAmount = 0f;
            fillImage.color = Color.white;
            blip.gameObject.SetActive(false);
        }

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, HudPrefabPath);
        UnityEngine.Object.DestroyImmediate(root);
        return prefab;
    }

    static Image CreateImageChild(RectTransform parent, string name, Sprite sprite,
        Vector2 position, Vector2 size)
    {
        GameObject child = new GameObject(name, typeof(RectTransform), typeof(Image));
        RectTransform rect = child.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        Image image = child.GetComponent<Image>();
        image.sprite = sprite;
        image.raycastTarget = false;
        return image;
    }

    static void CreateTextChild(RectTransform parent, string name, Vector2 anchor,
        Vector2 pivot, Vector2 position, Vector2 size, TextAlignmentOptions alignment)
    {
        GameObject child = new GameObject(name, typeof(RectTransform));
        RectTransform rect = child.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        TextMeshProUGUI text = child.AddComponent<TextMeshProUGUI>();
        text.text = string.Empty;
        text.fontSize = 24f;
        text.alignment = alignment;
        text.raycastTarget = false;
    }

    static Sprite LoadOrCreateSprite(string pngPath, System.Func<Texture2D> generate)
    {
        if (!File.Exists(pngPath))
        {
            Texture2D texture = generate();
            File.WriteAllBytes(pngPath, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
        }
        AssetDatabase.ImportAsset(pngPath);
        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(pngPath);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(pngPath);
    }

    static Texture2D GenerateArcTexture()
    {
        Texture2D texture = new Texture2D(ArcTexWidth, ArcTexHeight, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[ArcTexWidth * ArcTexHeight];
        float halfThickness = ArcThickness * 0.5f;
        for (int y = 0; y < ArcTexHeight; y++)
        {
            for (int x = 0; x < ArcTexWidth; x++)
            {
                float dx = x + 0.5f - ArcCenterX;
                float dy = y + 0.5f - ArcCenterY;
                float distance = Mathf.Sqrt(dx * dx + dy * dy);
                float angle = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
                float fromAim = Mathf.Abs(Mathf.DeltaAngle(0f, angle));
                float band = Mathf.Abs(distance - ArcRadius);
                float alpha = fromAim <= ArcHalfAngle && band <= halfThickness
                    ? Mathf.Clamp01(halfThickness - band) * Mathf.Clamp01(ArcHalfAngle - fromAim + 1f)
                    : 0f;
                pixels[y * ArcTexWidth + x] = new Color(1f, 1f, 1f, alpha);
            }
        }
        texture.SetPixels(pixels);
        texture.Apply();
        return texture;
    }

    // Paladins-style pip: a diamond drawn into the texture, so the vertical
    // fill runs straight up instead of corner to corner.
    static Texture2D GeneratePipTexture()
    {
        const int size = 64;
        Vector2[] polygon =
        {
            new Vector2(0f, 0.85f),
            new Vector2(0.85f, 0f),
            new Vector2(0f, -0.85f),
            new Vector2(-0.85f, 0f)
        };
        const int samples = 3;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                int inside = 0;
                for (int sy = 0; sy < samples; sy++)
                {
                    for (int sx = 0; sx < samples; sx++)
                    {
                        Vector2 p = new Vector2(
                            ((x + (sx + 0.5f) / samples) / size) * 2f - 1f,
                            ((y + (sy + 0.5f) / samples) / size) * 2f - 1f);
                        if (PointInPolygon(p, polygon))
                            inside++;
                    }
                }
                pixels[y * size + x] = new Color(1f, 1f, 1f, inside / (float)(samples * samples));
            }
        }
        texture.SetPixels(pixels);
        texture.Apply();
        return texture;
    }

    static bool PointInPolygon(Vector2 point, Vector2[] polygon)
    {
        bool inside = false;
        for (int i = 0, j = polygon.Length - 1; i < polygon.Length; j = i++)
        {
            if ((polygon[i].y > point.y) != (polygon[j].y > point.y) &&
                point.x < (polygon[j].x - polygon[i].x) * (point.y - polygon[i].y) /
                (polygon[j].y - polygon[i].y) + polygon[i].x)
                inside = !inside;
        }
        return inside;
    }

    static GameObject CreateDisplayPrefab(GameObject modelPrefab)
    {
        GameObject root = new GameObject("TerminusDisplay");
        GameObject model = UnityEngine.Object.Instantiate(modelPrefab, root.transform, false);
        model.name = "TerminusDisplayModel";
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;
        model.transform.localScale = modelPrefab.transform.localScale;
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, DisplayPrefabPath);
        UnityEngine.Object.DestroyImmediate(root);
        return prefab;
    }
}
