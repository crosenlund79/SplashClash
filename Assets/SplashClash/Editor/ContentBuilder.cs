using System.IO;
using SplashClash;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;

namespace SplashClash.EditorTools
{
    /// <summary>Creates missing config assets, the scene and project settings. Existing config assets are kept, so tuning in the Inspector is safe.</summary>
    public static class ContentBuilder
    {
        const string Config = "Assets/SplashClash/Resources/Config/";

        /// <summary>Imports all game assets again. For a Library whose import results got lost (missing resources in a build).</summary>
        [MenuItem("Splash Clash/Reimport Game Assets")]
        public static void Reimport() { AssetDatabase.ImportAsset("Assets/SplashClash", ImportAssetOptions.ForceUpdate | ImportAssetOptions.ImportRecursive); Debug.Log("[SplashClash] Reimported game assets"); }

        [MenuItem("Splash Clash/Create missing content")]
        public static void Build()
        {
            Tags(); Configs(); Panel(); VolumeAsset(); Scene(); Quality(); Player();
            AssetDatabase.SaveAssets();
            Debug.Log("[SplashClash] Content ready");
        }

        static T Asset<T>(string name, System.Action<T> init) where T : ScriptableObject
        {
            string path = Config + name + ".asset"; var a = AssetDatabase.LoadAssetAtPath<T>(path); if (a != null) return a;
            a = ScriptableObject.CreateInstance<T>(); init(a); AssetDatabase.CreateAsset(a, path); return a;
        }

        static void Configs()
        {
            Directory.CreateDirectory(Config);
            var g = Asset<GameConfig>("GameConfig", _ => { });
            g.match = Asset<MatchConfig>("Match", _ => { }); g.impact = Asset<ImpactConfig>("Impact", _ => { });
            g.balloons = new[]
            {
                Asset<BalloonDefinition>("Balloon_1_Small", b => { b.size = BalloonSize.Small; b.displayName = "Small"; b.mass = 0.35f; b.minLaunchSpeed = 13f; b.maxLaunchSpeed = 36f; b.quickThrowCharge = 0.35f; b.chargeTime = 0.65f; b.gravityScale = 1f; b.visualRadius = 0.11f; b.waterCost = 5f; b.throwInterval = 0.38f; b.windup = 0.07f; b.splashRadius = 1.25f; b.coverageStrength = 0.8f; b.satellites = 2; b.soakDirect = 20f; b.soakSplash = 8f; b.impactImpulse = 1.05f; b.reactionModifier = 1f; b.headshotModifier = 1.25f; b.splashReaction = 3f; }),
                Asset<BalloonDefinition>("Balloon_2_Medium", b => { b.size = BalloonSize.Medium; b.displayName = "Medium"; b.mass = 1f; b.minLaunchSpeed = 11f; b.maxLaunchSpeed = 26f; b.quickThrowCharge = 0.42f; b.chargeTime = 0.8f; b.gravityScale = 1.15f; b.visualRadius = 0.17f; b.waterCost = 10f; b.throwInterval = 0.75f; b.windup = 0.11f; b.splashRadius = 2.1f; b.soakDirect = 34f; b.soakSplash = 18f; b.splashReaction = 6f; }),
                Asset<BalloonDefinition>("Balloon_3_Large", b => { b.size = BalloonSize.Large; b.displayName = "Large"; b.mass = 2.5f; b.minLaunchSpeed = 9f; b.maxLaunchSpeed = 18.5f; b.quickThrowCharge = 0.45f; b.chargeTime = 1f; b.gravityScale = 1.35f; b.visualRadius = 0.27f; b.waterCost = 20f; b.throwInterval = 1.3f; b.windup = 0.17f; b.splashRadius = 3.1f; b.satellites = 6; b.soakDirect = 50f; b.soakSplash = 28f; b.impactImpulse = 1.1f; b.reactionModifier = 1.15f; b.splashReaction = 16f; }),
                Asset<BalloonDefinition>("Balloon_4_XXL", b => { b.size = BalloonSize.XXL; b.displayName = "XXL"; b.mass = 6f; b.minLaunchSpeed = 7.5f; b.maxLaunchSpeed = 13.5f; b.quickThrowCharge = 0.5f; b.chargeTime = 1.25f; b.gravityScale = 1.5f; b.visualRadius = 0.44f; b.waterCost = 38f; b.throwInterval = 2.4f; b.windup = 0.3f; b.splashRadius = 4.4f; b.satellites = 9; b.soakDirect = 75f; b.soakSplash = 42f; b.impactImpulse = 1.2f; b.reactionModifier = 1.3f; b.splashReaction = 29f; })
            };
            g.classes = new[]
            {
                Asset<ClassDefinition>("Class_Sprayer", c =>
                {
                    c.id = ClassId.Sprayer; c.displayName = "Sprayer"; c.role = "Ground painter"; c.summary = "Covers and reclaims ground faster than anyone."; c.ratingCoverage = 5; c.ratingImpact = 2; c.ratingRange = 2; c.ratingToughness = 3;
                    c.moveSpeed = 6.4f; c.waterCapacity = 130f; c.soakCapacity = 118f; c.firingSlow = 0.86f;
                    c.primary = new WeaponStats { waterCost = 0.85f, interval = 0.07f, speed = 19f, gravityScale = 1.5f, spread = 9f, lifetime = 1.6f, paintRadius = 0.72f, paintStrength = 0.75f, dripRadius = 0.42f, dripSpacing = 1.1f, soak = 2.3f, knockback = 0.35f };
                    c.secondary = new WeaponStats { waterCost = 13f, interval = 1.5f, projectiles = 18, speed = 12f, gravityScale = 1.4f, spread = 105f, lifetime = 1.2f, paintRadius = 0.8f, paintStrength = 0.9f, dripRadius = 0.5f, dripSpacing = 1f, soak = 4f, knockback = 1.2f };
                    c.ability = new AbilityStats { displayName = "Pressure Surge", description = "wider, stronger spray for a few seconds", cooldown = 20f, duration = 5f, spreadMultiplier = 4.5f, rateMultiplier = 1.6f, paintMultiplier = 1.25f, waterMultiplier = 1.15f };
                }),
                Asset<ClassDefinition>("Class_Bomber", c =>
                {
                    c.id = ClassId.Bomber; c.displayName = "Bomber"; c.role = "Balloon artist"; c.summary = "Reaches over cover and flattens groups."; c.ratingCoverage = 3; c.ratingImpact = 5; c.ratingRange = 5; c.ratingToughness = 2;
                    c.moveSpeed = 6.2f; c.waterCapacity = 100f; c.soakCapacity = 110f; c.firingSlow = 0.85f;
                    c.primary = new WeaponStats { spread = 70f };
                    c.ability = new AbilityStats { displayName = "Splash Party", description = "a fan of small balloons", cooldown = 17f, duration = 0.6f, count = 8, paintMultiplier = 1.3f };
                }),
                Asset<ClassDefinition>("Class_Defender", c =>
                {
                    c.id = ClassId.Defender; c.displayName = "Defender"; c.role = "Route keeper"; c.summary = "Shoves opponents out of narrow routes and shields the team."; c.ratingCoverage = 2; c.ratingImpact = 4; c.ratingRange = 3; c.ratingToughness = 5;
                    c.moveSpeed = 5.5f; c.sprintMultiplier = 1.3f; c.waterCapacity = 110f; c.soakCapacity = 145f; c.impactResistance = 1.25f; c.firingSlow = 0.7f; c.jumpSpeed = 7.4f;
                    c.primary = new WeaponStats { waterCost = 7f, interval = 0.72f, speed = 24f, gravityScale = 1.1f, spread = 0f, lifetime = 1.6f, paintRadius = 1.15f, dripRadius = 0.62f, dripSpacing = 0.9f, soak = 17f, knockback = 6.5f, impactMass = 1f, maxReaction = 2 };
                    c.secondary = new WeaponStats { waterCost = 14f, interval = 4.5f, projectiles = 5, speed = 24f, spread = 110f, paintRadius = 0.7f, soak = 12f, knockback = 13f, impactMass = 1f, maxReaction = 2, range = 5f };
                    c.ability = new AbilityStats { displayName = "Inflatable Barricade", description = "bouncy cover that stops enemy water", cooldown = 19f, duration = 10f, durability = 130f };
                })
            };
            g.difficulties = new[]
            {
                Asset<AiDifficulty>("Bots_1_Easy", d => { d.displayName = "Relaxed"; d.aimError = 11f; d.leadAccuracy = 0.35f; d.turnSpeed = 170f; d.reactionTime = 0.8f; d.decisionInterval = 1.3f; d.paintCandidates = 6; d.sightRange = 15f; d.aggression = 0.24f; d.headshotIntent = 0.04f; d.chargedThrowChance = 0.12f; d.abilityUse = 0.35f; }),
                Asset<AiDifficulty>("Bots_2_Normal", d => { d.displayName = "Playful"; d.aimError = 6f; d.aggression = 0.32f; }),
                Asset<AiDifficulty>("Bots_3_Hard", d => { d.displayName = "Soaking"; d.aimError = 2.8f; d.leadAccuracy = 0.95f; d.turnSpeed = 420f; d.reactionTime = 0.2f; d.decisionInterval = 0.5f; d.paintCandidates = 28; d.sightRange = 24f; d.aggression = 0.48f; d.headshotIntent = 0.3f; d.chargedThrowChance = 0.55f; d.abilityUse = 1f; })
            };
            EditorUtility.SetDirty(g);
        }

        static void Tags()
        {
            var so = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]); var l = so.FindProperty("layers");
            string[] n = { "Arena", "Character", "Hitbox", "Ragdoll", "Barricade", "Prop", "Bounds" }; for (int i = 0; i < n.Length; i++) l.GetArrayElementAtIndex(6 + i).stringValue = n[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void Panel()
        {
            const string path = "Assets/SplashClash/Resources/UI/SplashPanel.asset"; if (AssetDatabase.LoadAssetAtPath<PanelSettings>(path) != null) return;
            var p = ScriptableObject.CreateInstance<PanelSettings>(); p.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>("Assets/SplashClash/Resources/UI/SplashTheme.tss");
            p.scaleMode = PanelScaleMode.ScaleWithScreenSize; p.referenceResolution = new Vector2Int(1920, 1080); p.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight; p.match = 0.5f; AssetDatabase.CreateAsset(p, path);
        }

        static void VolumeAsset()
        {
            const string path = Config + "SplashVolume.asset"; if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(path) != null) return;
            var v = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(v, path);
            var t = v.Add<Tonemapping>(true); t.mode.value = TonemappingMode.Neutral;
            var b = v.Add<Bloom>(true); b.intensity.value = 0.22f; b.threshold.value = 1.15f; b.scatter.value = 0.6f;
            var vg = v.Add<Vignette>(true); vg.intensity.value = 0.16f; vg.smoothness.value = 0.5f;
            var c = v.Add<ColorAdjustments>(true); c.saturation.value = 10f; c.contrast.value = 7f; c.postExposure.value = 0.05f;
            foreach (var o in v.components) AssetDatabase.AddObjectToAsset(o, v);
            EditorUtility.SetDirty(v);
        }

        static void Scene()
        {
            const string path = "Assets/SplashClash/Scenes/SplashClash.unity";
            if (!File.Exists(path)) { var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); new GameObject("Game").AddComponent<GameApp>(); EditorSceneManager.SaveScene(s, path); }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(path, true) };
        }

        static void Urp(string path, int msaa, float scale, int shadowRes, float dist, int cascades, bool soft)
        {
            var so = new SerializedObject(AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path));
            so.FindProperty("m_MSAA").intValue = msaa; so.FindProperty("m_RenderScale").floatValue = scale; so.FindProperty("m_MainLightShadowmapResolution").intValue = shadowRes; so.FindProperty("m_ShadowDistance").floatValue = dist; so.FindProperty("m_ShadowCascadeCount").intValue = cascades;
            so.FindProperty("m_SoftShadowsSupported").boolValue = soft; so.FindProperty("m_MainLightShadowsSupported").boolValue = true; so.FindProperty("m_SupportsHDR").boolValue = true; so.FindProperty("m_RequireOpaqueTexture").boolValue = false; so.FindProperty("m_RequireDepthTexture").boolValue = false; so.FindProperty("m_AdditionalLightsRenderingMode").intValue = 0; so.FindProperty("m_AdditionalLightShadowsSupported").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void Quality()
        {
            const string low = "Assets/Settings/Mobile_RPAsset.asset", high = "Assets/Settings/PC_RPAsset.asset", mid = "Assets/Settings/Balanced_RPAsset.asset";
            if (!File.Exists(mid)) { AssetDatabase.CopyAsset(high, mid); AssetDatabase.Refresh(); }
            Urp(low, 1, 0.8f, 1024, 38f, 1, false); Urp(mid, 2, 1f, 2048, 50f, 2, true); Urp(high, 4, 1f, 4096, 70f, 3, true);
            var so = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]); var l = so.FindProperty("m_QualitySettings");
            if (l.arraySize == 2) l.InsertArrayElementAtIndex(1);
            string[] names = { "Performance", "Balanced", "High" }, assets = { low, mid, high };
            for (int i = 0; i < 3; i++)
            {
                var q = l.GetArrayElementAtIndex(i); q.FindPropertyRelative("name").stringValue = names[i]; q.FindPropertyRelative("customRenderPipeline").objectReferenceValue = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(assets[i]);
                q.FindPropertyRelative("excludedTargetPlatforms").ClearArray(); q.FindPropertyRelative("vSyncCount").intValue = 1; q.FindPropertyRelative("lodBias").floatValue = 2f;
            }
            so.FindProperty("m_CurrentQuality").intValue = 2; var per = so.FindProperty("m_PerPlatformDefaultQuality");
            for (int i = 0; per != null && i < per.arraySize; i++) if (per.GetArrayElementAtIndex(i).FindPropertyRelative("first").stringValue == "Standalone") per.GetArrayElementAtIndex(i).FindPropertyRelative("second").intValue = 2;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void Player()
        {
            PlayerSettings.companyName = "FrogBox Games"; PlayerSettings.productName = "Splash Clash"; PlayerSettings.bundleVersion = "0.2.0"; PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.defaultScreenWidth = 1920; PlayerSettings.defaultScreenHeight = 1080; PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow; PlayerSettings.resizableWindow = true; PlayerSettings.runInBackground = true;
            PlayerSettings.SplashScreen.showUnityLogo = false;
        }
    }
}
