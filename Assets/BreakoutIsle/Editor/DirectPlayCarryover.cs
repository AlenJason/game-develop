using BreakoutIsle.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BreakoutIsle.Editor
{
    /// <summary>Pressing Play straight in a mid-campaign level skips the level before it, so Rook would miss what it
    /// hands over (Level 8's first valve needs the cipher note). Editor only; the campaign carries these for real.</summary>
    [InitializeOnLoad]
    internal static class DirectPlayCarryover
    {
        static DirectPlayCarryover()
        {
            EditorApplication.playModeStateChanged -= OnPlayMode;
            EditorApplication.playModeStateChanged += OnPlayMode;
        }

        private static void OnPlayMode(PlayModeStateChange change)
        {
            if (change != PlayModeStateChange.EnteredPlayMode) return;
            var session = Object.FindAnyObjectByType<LevelSession>();
            if (session == null || session.Inventory == null) return;
            switch (SceneManager.GetActiveScene().name)
            {
                case "Level08_Sewer": Give(session, "cipher_note"); break;
                case "Level09_NightMarket": if (session.OutfitId != "civilian") session.SetOutfit("civilian"); break;
                case "Level10_Harbor": Give(session, "port_pass"); break;
            }
        }

        private static void Give(LevelSession session, string itemId)
        {
            if (session.Inventory.HasQuestItem(itemId)) return;
            session.Inventory.AddQuestItem(itemId);
            Debug.Log("Direct play: Rook carries " + itemId + " from the previous level.");
        }
    }
}
