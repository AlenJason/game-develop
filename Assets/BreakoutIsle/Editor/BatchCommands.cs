using UnityEditor;
using UnityEngine;

namespace BreakoutIsle.Editor
{
    /// <summary>Entry points for headless builds: Unity -batchmode -executeMethod BreakoutIsle.Editor.BatchCommands.X</summary>
    public static class BatchCommands
    {
        public static void RebuildPrisonLevels()
        {
            Run(() =>
            {
                GuardAnimationBuilder.Build();
                PoliceDogAnimationBuilder.Build();
                Level01SceneBuilder.Build();
                Level02SceneBuilder.Build();
            });
        }

        public static void BuildLevel03() => Run(Level03SceneBuilder.Build);
        public static void BuildLevel04() => Run(Level04SceneBuilder.Build);
        [MenuItem("Breakout Isle/Play Level 04")]
        public static void PlayLevel04()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/BreakoutIsle/Scenes/Level04_ForestEdge.unity");
            EditorApplication.update += EnterPlayWhenIdle;
        }
        public static void BuildLevel05() => Run(Level05SceneBuilder.Build);
        [MenuItem("Breakout Isle/Play Level 05")]
        public static void PlayLevel05()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/BreakoutIsle/Scenes/Level05_Swamp.unity");
            EditorApplication.update += EnterPlayWhenIdle;
        }
        public static void BuildLevel06() => Run(Level06SceneBuilder.Build);
        public static void BuildSwitch0607() => Run(() => { Switch0607SceneBuilder.Build(); ConfigureCampaign(); });
        [MenuItem("Breakout Isle/Play From Start")]
        public static void PlayBootstrap()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/BreakoutIsle/Scenes/Bootstrap.unity");
            EditorApplication.update += EnterPlayWhenIdle;
        }
        [MenuItem("Breakout Isle/Play Switch 06-07")]
        public static void PlaySwitch0607()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/BreakoutIsle/Scenes/Switch0607_ForestToCity.unity");
            EditorApplication.update += EnterPlayWhenIdle;
        }
        public static void CaptureSwitch0607() =>
            SceneOverviewCapture.Capture(LevelKit.Root + "/Scenes/Switch0607_ForestToCity.unity", System.IO.Path.Combine(System.Environment.GetEnvironmentVariable("CAPTURE_DIR") ?? "Logs", "switch0607_overview.png"), 24);
        public static void BuildLevel07() => Run(() => { Level07SceneBuilder.Build(); ConfigureCampaign(); });
        /// <summary>Interactive: open Level 7 and enter Play mode (menu, or -executeMethod without -batchmode).</summary>
        [MenuItem("Breakout Isle/Play Level 07")]
        public static void PlayLevel07()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/BreakoutIsle/Scenes/Level07_ShantyTown.unity");
            EditorApplication.update += EnterPlayWhenIdle;
        }

        // Entering Play while a startup compile / reload request is pending reloads scripts mid-play (Reload Domain is off),
        // which drops runtime event subscriptions — e.g. pressing E at a level exit then no longer loads the next scene.
        // isCompiling alone is not enough right after launch, so wait until the editor has been idle for 3 seconds.
        private static double _idleSince = -1;

        private static void EnterPlayWhenIdle()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) { _idleSince = -1; return; }
            if (_idleSince < 0) _idleSince = EditorApplication.timeSinceStartup;
            if (EditorApplication.timeSinceStartup - _idleSince < 3.0) return;
            EditorApplication.update -= EnterPlayWhenIdle;
            _idleSince = -1;
            EditorApplication.isPlaying = true;
        }

        public static void CaptureLevel07() =>
            SceneOverviewCapture.Capture(LevelKit.Root + "/Scenes/Level07_ShantyTown.unity", System.IO.Path.Combine(System.Environment.GetEnvironmentVariable("CAPTURE_DIR") ?? "Logs", "level07_overview.png"), 24);
        public static void BuildLevel08() => Run(() => { Level08SceneBuilder.Build(); ConfigureCampaign(); });
        [MenuItem("Breakout Isle/Play Level 08")]
        public static void PlayLevel08()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/BreakoutIsle/Scenes/Level08_Sewer.unity");
            EditorApplication.update += EnterPlayWhenIdle;
        }
        public static void CaptureLevel08() =>
            SceneOverviewCapture.Capture(LevelKit.Root + "/Scenes/Level08_Sewer.unity", System.IO.Path.Combine(System.Environment.GetEnvironmentVariable("CAPTURE_DIR") ?? "Logs", "level08_overview.png"), 24);
        public static void BuildLevel09() => Run(() => { Level09SceneBuilder.Build(); ConfigureCampaign(); });
        [MenuItem("Breakout Isle/Play Level 09")]
        public static void PlayLevel09()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/BreakoutIsle/Scenes/Level09_NightMarket.unity");
            EditorApplication.update += EnterPlayWhenIdle;
        }
        public static void CaptureLevel09() =>
            SceneOverviewCapture.Capture(LevelKit.Root + "/Scenes/Level09_NightMarket.unity", System.IO.Path.Combine(System.Environment.GetEnvironmentVariable("CAPTURE_DIR") ?? "Logs", "level09_overview.png"), 24);
        public static void BuildLevel10() => Run(() => { Level10SceneBuilder.Build(); ConfigureCampaign(); });
        [MenuItem("Breakout Isle/Play Level 10")]
        public static void PlayLevel10()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/BreakoutIsle/Scenes/Level10_Harbor.unity");
            EditorApplication.update += EnterPlayWhenIdle;
        }
        public static void CaptureLevel10() =>
            SceneOverviewCapture.Capture(LevelKit.Root + "/Scenes/Level10_Harbor.unity", System.IO.Path.Combine(System.Environment.GetEnvironmentVariable("CAPTURE_DIR") ?? "Logs", "level10_overview.png"), 24);
        public static void BuildAllLevels() => Run(() =>
        {
            Level01SceneBuilder.Build(); Level02SceneBuilder.Build(); Level03SceneBuilder.Build();
            Level04SceneBuilder.Build(); Level05SceneBuilder.Build(); Level06SceneBuilder.Build();
            Level07SceneBuilder.Build(); Level08SceneBuilder.Build(); Level09SceneBuilder.Build(); Level10SceneBuilder.Build();
            ConfigureCampaign();
        });
        public static void CaptureAllLevels() => Run(() =>
        {
            var dir = System.Environment.GetEnvironmentVariable("CAPTURE_DIR") ?? "Logs";
            foreach (var scene in new[] { "Level01_Prison", "Level02_DiningLaundry", "Level03_PrisonYard", "Level04_ForestEdge", "Level05_Swamp",
                         "Level06_RangerStation", "Level07_ShantyTown", "Level08_Sewer", "Level09_NightMarket", "Level10_Harbor" })
                SceneOverviewCapture.Capture(LevelKit.Root + "/Scenes/" + scene + ".unity", System.IO.Path.Combine(dir, scene + "_overview.png"), 24);
        });
        public static void BuildMap2() => Run(() => { Level04SceneBuilder.Build(); Level05SceneBuilder.Build(); Level06SceneBuilder.Build(); ConfigureCampaign(); });
        public static void ConfigureCampaignOnly() => Run(ConfigureCampaign);

        /// <summary>Orders build scenes (Bootstrap first) and points the main menu at the campaign chain.</summary>
        public static void ConfigureCampaign()
        {
            var order = new[]
            {
                "Bootstrap", "Level01_Prison", "Level02_DiningLaundry", "Level03_PrisonYard",
                "Level04_ForestEdge", "Level05_Swamp", "Level06_RangerStation", "Switch0607_ForestToCity", "Level07_ShantyTown", "Level08_Sewer", "Level09_NightMarket", "Level10_Harbor"
            };
            var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>();
            foreach (var name in order)
            {
                var path = "Assets/BreakoutIsle/Scenes/" + name + ".unity";
                if (System.IO.File.Exists(path)) scenes.Add(new EditorBuildSettingsScene(path, true));
            }
            EditorBuildSettings.scenes = scenes.ToArray();

            var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/BreakoutIsle/Scenes/Bootstrap.unity");
            var menu = Object.FindAnyObjectByType<BreakoutIsle.UI.MainMenuController>(FindObjectsInactive.Include);
            var first = AssetDatabase.LoadAssetAtPath<BreakoutIsle.Gameplay.CampaignLevelDefinition>("Assets/BreakoutIsle/Data/CampaignLevel01.asset");
            if (menu != null && first != null)
            {
                LevelKit.Set(menu, "firstCampaignLevel", first);
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
                UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
            }
            else Debug.LogWarning("Bootstrap main menu or CampaignLevel01 not found.");
        }

        private static void Run(System.Action action)
        {
            try
            {
                action();
                AssetDatabase.SaveAssets();
                EditorApplication.Exit(0);
            }
            catch (System.Exception exception)
            {
                Debug.LogException(exception);
                EditorApplication.Exit(1);
            }
        }
    }
}
