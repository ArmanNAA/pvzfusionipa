using System.Collections.Generic;

namespace GodFruitNinja
{
    public sealed class FruitSwipeScore
    {
        private readonly Dictionary<int, (int Count, SliceImpact Impact)> totalsByGesture =
            new Dictionary<int, (int Count, SliceImpact Impact)>();

        public int GestureId { get; private set; }
        public int Count => GetTotals(GestureId).Count;
        public SliceImpact Impact => GetTotals(GestureId).Impact;

        public int Register(FruitSliceFeedback feedback)
        {
            if (feedback.Source != SliceSource.Manual) return 0;
            GestureId = feedback.GestureId;
            var totals = GetTotals(GestureId);
            totals.Count = GestureId == 0 ? 1 : totals.Count + 1;
            totalsByGesture[GestureId] = totals;
            return totals.Count;
        }

        public void AddImpact(FruitSliceFeedback feedback, SliceImpact impact)
        {
            if (feedback.Source != SliceSource.Manual || feedback.GestureId == 0
                || !totalsByGesture.TryGetValue(feedback.GestureId, out var totals)) return;
            totals.Impact = totals.Impact.Add(impact);
            totalsByGesture[feedback.GestureId] = totals;
        }

        internal (int Count, SliceImpact Impact) GetTotals(int gestureId) =>
            totalsByGesture.TryGetValue(gestureId, out var totals) ? totals : default;

        public void Suspend()
        {
            GestureId = 0;
            totalsByGesture.Clear();
        }

        public static bool IsMilestone(int count)
        {
            if (count < 3) return false;
            if (count >= 10) return count % 5 == 0;
            return true;
        }
    }
}
