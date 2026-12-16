namespace Currency.UI.Views;

/// <summary>拖拽槽位、让位位移与边界阻尼的换算规则。纯函数。</summary>
public static class RowDragMath
{
    /// <summary>按被拖行中心 Y 计算目标槽位（结果钳制到 [minSlot, maxSlot]）。otherCentersY 为其余未变换行的原始中心 Y。</summary>
    public static int GetSlot(double draggedCenterY, IReadOnlyList<double> otherCentersY, int minSlot, int maxSlot)
    {
        var slot = 0;
        foreach (var centerY in otherCentersY)
        {
            if (draggedCenterY > centerY) slot++;
        }
        return Math.Clamp(slot, minSlot, maxSlot);
    }

    /// <summary>其他行让位位移：位于原索引与目标槽位之间的行平移 ±rowHeight。</summary>
    public static double GetSiblingShift(int rowIndex, int oldIndex, int slot, double rowHeight)
    {
        if (slot < oldIndex && rowIndex >= slot && rowIndex < oldIndex) return rowHeight;
        if (slot > oldIndex && rowIndex > oldIndex && rowIndex <= slot) return -rowHeight;
        return 0;
    }

    /// <summary>被拖行落位时相对其原布局位置的 Y 偏移。</summary>
    public static double GetDraggedRestingOffset(int oldIndex, int slot, double rowHeight) =>
        (slot - oldIndex) * rowHeight;

    /// <summary>目标槽位换算成 MainViewModel.MoveRowTo 的 insertionIndex。</summary>
    public static int ToInsertionIndex(int oldIndex, int slot) =>
        slot >= oldIndex ? slot + 1 : slot;

    /// <summary>越界阻尼：超出 [min, max] 的部分按比例衰减。</summary>
    public static double ApplyRubberBand(double value, double min, double max, double factor = 0.35)
    {
        if (value < min) return min + (value - min) * factor;
        if (value > max) return max + (value - max) * factor;
        return value;
    }

    /// <summary>指针靠近视口上下边缘时的单次滚动增量（向上为负，向下为正）。</summary>
    public static double GetAutoScrollDelta(double pointerY, double viewportHeight, double edgeZone = 32, double maxStep = 8)
    {
        if (pointerY < edgeZone)
        {
            var ratio = 1 - Math.Max(0, pointerY) / edgeZone;
            return -maxStep * ratio;
        }
        if (pointerY > viewportHeight - edgeZone)
        {
            var ratio = 1 - Math.Max(0, viewportHeight - pointerY) / edgeZone;
            return maxStep * ratio;
        }
        return 0;
    }
}
