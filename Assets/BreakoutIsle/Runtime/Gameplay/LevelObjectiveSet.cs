using UnityEngine;

namespace BreakoutIsle.Gameplay
{
    [CreateAssetMenu(menuName = "Breakout Isle/Level Objectives", fileName = "LevelObjectives")]
    public sealed class LevelObjectiveSet : ScriptableObject
    {
        public string levelId;
        [Tooltip("Name of the level's main quest; its chained objectives are listed under it as numbered steps.")]
        public string mainQuestTitle;
        public ObjectiveStepDefinition[] steps;
    }
}
