using System.Collections.Generic;
using System.Text;
using BreakoutIsle.Gameplay;

namespace BreakoutIsle.UI
{
    /// <summary>Text of the objectives tab: free objectives first (any order), then the numbered chain, each marked
    /// ✓ done, □ doable now or ✕ locked with what is still missing.</summary>
    public static class ObjectiveChecklistText
    {
        public static string Build(ObjectiveProgress progress, IReadOnlyList<ObjectiveStepDefinition> steps)
        {
            if (progress == null || steps == null) return string.Empty;
            var free = new StringBuilder();
            var chain = new StringBuilder();
            var number = 0;
            foreach (var step in steps)
            {
                if (ObjectiveProgress.IsFree(step))
                    free.Append("  ").Append(Line(progress, step, null));
                else
                    chain.Append("  ").Append(Line(progress, step, ++number));
            }
            var text = new StringBuilder();
            if (free.Length > 0) text.Append("LÀM BẤT CỨ LÚC NÀO\n").Append(free);
            if (chain.Length > 0) text.Append("CHUỖI NHIỆM VỤ\n").Append(chain);
            return text.ToString().TrimEnd();
        }

        private static string Line(ObjectiveProgress progress, ObjectiveStepDefinition step, int? number)
        {
            var status = progress.Status(step.id);
            var line = new StringBuilder(status == ObjectiveStatus.Completed ? "✓ " : status == ObjectiveStatus.Available ? "□ " : "✕ ");
            if (number.HasValue) line.Append(number.Value).Append(". ");
            var name = QuestText.Objective(step);
            line.Append(name);
            if (step.optional && !name.Contains("tùy chọn")) line.Append(" (tùy chọn)");
            if (status == ObjectiveStatus.Locked)
            {
                var needs = new List<string>();
                var item = progress.MissingItem(step);
                foreach (var id in progress.MissingObjectives(step))
                {
                    var missing = progress.Find(id);
                    if (item == null || missing.rewardQuestItemId != item) needs.Add(QuestText.Objective(missing));   // the item says it
                }
                if (item != null) needs.Add(QuestText.Item(item));
                line.Append(" — cần: ").Append(string.Join(", ", needs));
            }
            return line.Append('\n').ToString();
        }
    }
}
