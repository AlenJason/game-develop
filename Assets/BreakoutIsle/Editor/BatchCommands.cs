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
