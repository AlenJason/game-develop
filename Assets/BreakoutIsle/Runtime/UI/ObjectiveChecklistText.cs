using System.Collections.Generic;
using System.Text;
using BreakoutIsle.Gameplay;

namespace BreakoutIsle.UI
{
    /// <summary>Text of the objectives tab: free objectives as check boxes (□ / ✓), then the level's main quest by name
    /// with its chained objectives as numbered steps; finished steps are greyed and ticked.</summary>
    public static class ObjectiveChecklistText
    {
        private const string DoneColor = "#8C8C8C";

        public static string Build(ObjectiveProgress progress, LevelObjectiveSet set)
        {
            if (progress == null || set == null || set.steps == null) return string.Empty;
            var text = new StringBuilder("NHIỆM VỤ\n");
            var chain = new List<ObjectiveStepDefinition>();
            foreach (var step in set.steps)
            {
                if (!ObjectiveProgress.IsFree(step)) { chain.Add(step); continue; }
                text.Append(progress.IsCompleted(step.id) ? "✓  " : "□  ").Append(Name(step)).Append('\n');
            }
            if (chain.Count > 0)
            {
                var title = string.IsNullOrWhiteSpace(set.mainQuestTitle) ? "Nhiệm vụ chính" : set.mainQuestTitle;
                text.Append(title).Append(":\n");
                for (var i = 0; i < chain.Count; i++)
                {
                    var line = "    " + (i + 1) + ". " + Name(chain[i]);
                    text.Append(progress.IsCompleted(chain[i].id) ? "<color=" + DoneColor + ">" + line + "  ✓</color>" : line).Append('\n');
                }
            }
            return text.ToString().TrimEnd();
        }

        private static string Name(ObjectiveStepDefinition step)
        {
            var name = QuestText.Objective(step);
            return step.optional && !name.Contains("tùy chọn") ? name + " (tùy chọn)" : name;
        }
    }
}
