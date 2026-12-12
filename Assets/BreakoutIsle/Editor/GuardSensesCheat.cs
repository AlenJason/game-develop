using BreakoutIsle.Gameplay;
using UnityEditor;
using UnityEngine;

namespace BreakoutIsle.Editor
{
    /// <summary>Editor-only cheat: guards patrol as usual but cannot see or hear Rook. Persists per machine;
    /// always off in batch mode so tests keep real guards.</summary>
    [InitializeOnLoad]
    internal static class GuardSensesCheat
    {
        private const string MenuPath = "Breakout Isle/Cheats/Guards Blind and Deaf";
        private const string Pref = "BreakoutIsle.GuardsBlindAndDeaf";

        static GuardSensesCheat() => GuardBrain.SensesDisabled = !Application.isBatchMode && EditorPrefs.GetBool(Pref, false);

        [MenuItem(MenuPath)]
        private static void Toggle()
        {
            EditorPrefs.SetBool(Pref, !EditorPrefs.GetBool(Pref, false));
            GuardBrain.SensesDisabled = EditorPrefs.GetBool(Pref);
            Debug.Log("Guards blind and deaf: " + GuardBrain.SensesDisabled);
        }

        [MenuItem(MenuPath, true)]
        private static bool ToggleValidate()
        {
            Menu.SetChecked(MenuPath, EditorPrefs.GetBool(Pref, false));
            return true;
        }
    }
}
