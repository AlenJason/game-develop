using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace BreakoutIsle.Editor
{
    /// <summary>
    /// Builds an eight-direction locomotion controller for an NPC from its per-action sprite sheets.
    /// A single float parameter selects the action band (e.g. GuardMode 0 idle .. 4 capture).
    /// </summary>
    internal static class DirectionalNpcAnimationBuilder
    {
        [Serializable]
        private sealed class ActionManifest
        {
            public string action;
            public string sheet;
            public string[] directionOrder;
            public int frameCount;
            public int fps;
            public bool loop;
        }

        public static AnimatorController Build(string artPath, string outputPath, string controllerName, string modeParameter, string[] actionsByMode)
        {
            EnsureFolder(outputPath);
            EnsureFolder(outputPath + "/Clips");
            var controllerPath = outputPath + "/" + controllerName + ".controller";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);

            var stateMachine = controller.layers[0].stateMachine;
            foreach (var child in stateMachine.states) stateMachine.RemoveState(child.state);
            stateMachine.defaultState = null;
            for (var i = controller.parameters.Length - 1; i >= 0; i--) controller.RemoveParameter(i);
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(controllerPath))
                if (asset is BlendTree oldTree) UnityEngine.Object.DestroyImmediate(oldTree, true);

            controller.AddParameter(modeParameter, AnimatorControllerParameterType.Float);
            controller.AddParameter("FacingX", AnimatorControllerParameterType.Float);
            controller.AddParameter("FacingY", AnimatorControllerParameterType.Float);

            var modes = new BlendTree
            {
                name = controllerName + " Modes",
                blendType = BlendTreeType.Simple1D,
                blendParameter = modeParameter,
                useAutomaticThresholds = false
            };
            AssetDatabase.AddObjectToAsset(modes, controller);
            for (var mode = 0; mode < actionsByMode.Length; mode++)
            {
                var clips = BuildAction(artPath, outputPath + "/Clips", actionsByMode[mode]);
                var directional = new BlendTree
                {
                    name = actionsByMode[mode] + " 8 Directions",
                    blendType = BlendTreeType.FreeformDirectional2D,
                    blendParameter = "FacingX",
                    blendParameterY = "FacingY",
                    useAutomaticThresholds = false
                };
                AssetDatabase.AddObjectToAsset(directional, controller);
                foreach (var pair in clips) directional.AddChild(pair.Value, DirectionVector(pair.Key));
                modes.AddChild(directional, mode);
            }

            var state = stateMachine.AddState(controllerName + " Locomotion");
            state.motion = modes;
            stateMachine.defaultState = state;
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return controller;
        }

        private static Dictionary<string, AnimationClip> BuildAction(string artPath, string clipsFolder, string actionName)
        {
            var actionFolder = artPath + "/" + actionName;
            var manifestPath = actionFolder + "/unity-import-settings.json";
            var manifest = JsonUtility.FromJson<ActionManifest>(File.ReadAllText(manifestPath));
            if (manifest == null || manifest.directionOrder == null || manifest.frameCount < 1 || manifest.fps < 1)
                throw new InvalidDataException("Invalid animation manifest: " + manifestPath);
            var sheetPath = actionFolder + "/" + manifest.sheet;
            var spritesByName = new Dictionary<string, Sprite>();
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(sheetPath))
                if (asset is Sprite sprite) spritesByName[sprite.name] = sprite;

            var prefix = Path.GetFileName(artPath).ToLowerInvariant();
            var clips = new Dictionary<string, AnimationClip>();
            foreach (var direction in manifest.directionOrder)
            {
                var frames = new ObjectReferenceKeyframe[manifest.frameCount + 1];
                for (var frame = 0; frame < manifest.frameCount; frame++)
                {
                    var spriteName = $"{actionName}_{direction}_{frame:00}";
                    if (!spritesByName.TryGetValue(spriteName, out var sprite))
                        throw new InvalidDataException($"Sprite '{spriteName}' is missing from '{sheetPath}'.");
                    frames[frame] = new ObjectReferenceKeyframe { time = (float)frame / manifest.fps, value = sprite };
                }
                frames[manifest.frameCount] = new ObjectReferenceKeyframe
                {
                    time = (float)manifest.frameCount / manifest.fps,
                    value = frames[manifest.frameCount - 1].value
                };
                var generated = new AnimationClip
                {
                    name = $"{prefix}_{actionName}_{direction}",
                    frameRate = manifest.fps,
                    wrapMode = manifest.loop ? WrapMode.Loop : WrapMode.Once
                };
                AnimationUtility.SetObjectReferenceCurve(generated,
                    EditorCurveBinding.PPtrCurve(string.Empty, typeof(SpriteRenderer), "m_Sprite"), frames);
                var settings = AnimationUtility.GetAnimationClipSettings(generated);
                settings.loopTime = manifest.loop;
                AnimationUtility.SetAnimationClipSettings(generated, settings);
                clips.Add(direction, StoreClip(generated, clipsFolder + "/" + generated.name + ".anim"));
            }
            return clips;
        }

        private static AnimationClip StoreClip(AnimationClip generated, string path)
        {
            var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(generated, path);
                return generated;
            }
            EditorUtility.CopySerialized(generated, existing);
            EditorUtility.SetDirty(existing);
            UnityEngine.Object.DestroyImmediate(generated);
            return existing;
        }

        private static Vector2 DirectionVector(string direction)
        {
            const float d = 0.70710678f;
            switch (direction)
            {
                case "S": return new Vector2(0f, -1f);
                case "SW": return new Vector2(-d, -d);
                case "W": return new Vector2(-1f, 0f);
                case "NW": return new Vector2(-d, d);
                case "N": return new Vector2(0f, 1f);
                case "NE": return new Vector2(d, d);
                case "E": return new Vector2(1f, 0f);
                case "SE": return new Vector2(d, -d);
                default: throw new InvalidDataException($"Unknown direction '{direction}'.");
            }
        }

        private static void EnsureFolder(string path)
        {
            var parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            if (string.IsNullOrEmpty(parent) || AssetDatabase.IsValidFolder(path)) return;
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }

    public static class GuardAnimationBuilder
    {
        // GuardBrain drives GuardMode: 0 idle, 1 walk, 2 run (chase), 3 search, 4 capture.
        [MenuItem("Breakout Isle/Characters/Build Guard Animations")]
        public static AnimatorController Build() => DirectionalNpcAnimationBuilder.Build(
            "Assets/BreakoutIsle/Art/Characters/Guard", "Assets/BreakoutIsle/Animations/Guard", "Guard", "GuardMode",
            new[] { "idle", "walk", "run", "search", "capture" });
    }

    public static class CivilianAnimationBuilder
    {
        // Civilians / pawnshop owner reuse GuardMode (0 idle, 1 walk) so CivilianWitness/PawnshopOwner stay agnostic.
        // Sheets come from Tools/draw_civilians.py (Slum/City) and Tools/recolor_civilians.py (PawnOwner). Built once;
        // delete the controller to rebuild.
        public static AnimatorController Get(string look)
        {
            var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>($"Assets/BreakoutIsle/Animations/{look}/{look}.controller");
            return existing != null ? existing : DirectionalNpcAnimationBuilder.Build(
                "Assets/BreakoutIsle/Art/Characters/" + look, "Assets/BreakoutIsle/Animations/" + look, look, "GuardMode",
                new[] { "idle", "walk" });
        }
    }

    public static class PoliceDogAnimationBuilder
    {
        // PoliceDogBrain drives DogMode: 0 idle, 1 walk, 2 run, 3 sniff, 4 bark, 5 eat.
        [MenuItem("Breakout Isle/Characters/Build Police Dog Animations")]
        public static AnimatorController Build() => DirectionalNpcAnimationBuilder.Build(
            "Assets/BreakoutIsle/Art/Characters/PoliceDog", "Assets/BreakoutIsle/Animations/PoliceDog", "PoliceDog", "DogMode",
            new[] { "idle", "walk", "run", "sniff", "bark", "eat" });
    }
}
