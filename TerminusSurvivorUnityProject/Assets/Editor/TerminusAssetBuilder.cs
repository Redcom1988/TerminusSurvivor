using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class TerminusAssetBuilder
{
    const string AssetsFolder = "Assets/TerminusAssets";
    const string FbxPath = AssetsFolder + "/terminus_unity.fbx";
    const string TextureFolder = AssetsFolder + "/Textures";
    const string MaterialFolder = AssetsFolder + "/Materials";
    const string PrefabFolder = AssetsFolder + "/Prefabs";
    const string ControllerPath = AssetsFolder + "/animTerminus.controller";
    const string ModelPrefabPath = PrefabFolder + "/mdlTerminus.prefab";
    const string DisplayPrefabPath = PrefabFolder + "/TerminusDisplay.prefab";
    const string BundleName = "terminusassetbundle";
    const string BundleOutput = "AssetBundles";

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
        importer.SaveAndReimport();
        AssetDatabase.Refresh();

        AnimationClip[] clips = AssetDatabase.LoadAllAssetsAtPath(FbxPath)
            .OfType<AnimationClip>()
            .Where(clip => !clip.name.StartsWith("__preview__"))
            .ToArray();
        Debug.Log("TERMINUS_CLIPS " + clips.Length);
        if (clips.Length < 60)
            throw new InvalidOperationException("Terminus FBX animation import is incomplete: " + clips.Length);
        foreach (AnimationClip clip in clips)
        {
            clip.wrapMode = IsLoopingClip(clip.name) ? WrapMode.Loop : WrapMode.Once;
            EditorUtility.SetDirty(clip);
        }

        foreach (string file in Directory.GetFiles(TextureFolder, "*.png"))
            ConfigureTexture(file.Replace("\\", "/"), file.Contains("_nrm"));

        Material bodyMaterial = CreateMaterial("matTerminusBody", "t_pc_terminus_skin00a");
        Material headMaterial = CreateMaterial("matTerminusHead", "t_acc_terminus_skin00a");
        Material crystalMaterial = CreateMaterial("matTerminusCrystal", "t_dpl_terminus_crystal_skin00a");
        Material weaponMaterial = CreateMaterial("matTerminusWeapon", "t_wep_terminus_skin03a_1p");

        AnimatorController controller = CreateController(clips);
        GameObject modelPrefab = CreateModelPrefab(controller, bodyMaterial, headMaterial, crystalMaterial, weaponMaterial);
        CreateDisplayPrefab(modelPrefab);

        string[] textures = Directory.GetFiles(TextureFolder, "*.png")
            .Select(path => path.Replace("\\", "/"))
            .ToArray();
        string[] assets = new[]
        {
            FbxPath,
            ControllerPath,
            ModelPrefabPath,
            DisplayPrefabPath,
            MaterialFolder + "/matTerminusBody.mat",
            MaterialFolder + "/matTerminusHead.mat",
            MaterialFolder + "/matTerminusCrystal.mat",
            MaterialFolder + "/matTerminusWeapon.mat",
        }.Concat(textures).ToArray();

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
        return clipName.StartsWith("idle_") || clipName.StartsWith("run_") ||
               clipName == "ability_q_idle";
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

        // Base layer: locomotion driven by the moveSpeed parameter.
        AnimationClip idle = FindClip(clips, "idle_com") ?? clips[0];
        AnimationClip run = FindClip(clips, "run_com_f") ?? idle;
        AnimatorState locomotion = controller.CreateBlendTreeInController("Locomotion", out BlendTree tree, 0);
        tree.blendType = BlendTreeType.Simple1D;
        tree.blendParameter = "moveSpeed";
        tree.useAutomaticThresholds = false;
        tree.AddChild(idle, 0f);
        tree.AddChild(run, 1f);
        controller.layers[0].stateMachine.defaultState = locomotion;

        // Gesture layer: axe swing, played by PlayCrossfade("Gesture, Override", "Shoot").
        AddOverrideLayer(controller, "Gesture, Override", "Shoot", FindClip(clips, "fire_01") ?? idle);

        // Full body layer: Shatterfall leap, played by PlayCrossfade("FullBody, Override", "Roll").
        AddOverrideLayer(controller, "FullBody, Override", "Roll", FindClip(clips, "ability_f_upstate") ?? idle);

        // Aim layer: 9 one-frame aim poses, driven by AimX/AimY. The runtime
        // TerminusMainState sets the layer weight from AimWeight.
        AddAimLayer(controller, clips);

        AssetDatabase.SaveAssets();
        return controller;
    }

    static void AddAimLayer(AnimatorController controller, AnimationClip[] clips)
    {
        controller.AddLayer("Aim");
        int index = controller.layers.Length - 1;
        AnimatorControllerLayer[] layers = controller.layers;
        layers[index].defaultWeight = 0f;
        layers[index].blendingMode = AnimatorLayerBlendingMode.Override;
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

    static GameObject CreateModelPrefab(AnimatorController controller, Material bodyMaterial,
        Material headMaterial, Material crystalMaterial, Material weaponMaterial)
    {
        GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
        if (source == null)
            throw new InvalidOperationException("Could not load the Terminus model prefab.");

        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(source);
        instance.name = "mdlTerminus";
        // Paladins units are not RoR2 meters. Normalize, then scale at runtime.
        instance.transform.localScale = Vector3.one * 0.01f;

        SkinnedMeshRenderer[] renderers = instance.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        if (renderers.Length != 4)
            throw new InvalidOperationException("Terminus FBX must have four renderers. Found " + renderers.Length);
        foreach (SkinnedMeshRenderer renderer in renderers)
        {
            Material material;
            if (renderer.gameObject.name.Contains("TerminusHead"))
                material = headMaterial;
            else if (renderer.gameObject.name.Contains("TerminusCrystal"))
                material = crystalMaterial;
            else if (renderer.gameObject.name.ToLowerInvariant().Contains("wep_terminus"))
                material = weaponMaterial;
            else
                material = bodyMaterial;
            renderer.sharedMaterial = material;
            renderer.updateWhenOffscreen = true;
        }

        Avatar avatar = AssetDatabase.LoadAllAssetsAtPath(FbxPath).OfType<Avatar>().FirstOrDefault();
        Animator animator = instance.GetComponentInChildren<Animator>(true);
        if (animator == null)
            animator = instance.AddComponent<Animator>();
        animator.avatar = avatar;
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(instance, ModelPrefabPath);
        UnityEngine.Object.DestroyImmediate(instance);
        Debug.Log("TERMINUS_MODEL_RENDERERS " + renderers.Length);
        return prefab;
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
