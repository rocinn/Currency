namespace Currency.UI.Views;

/// <summary>拖拽插入点的换算规则。纯函数，规格见 2026-12-15 设计文档第 2 节。</summary>
public static class RowDragMath
{
    /// <summary>指针在行上半区返回该行之前（k = 行索引），下半区返回之后（k = 行索引 + 1）。</summary>
    public static int GetInsertionIndex(int rowIndex, double pointerYInRow, double rowHeight) =>
        pointerYInRow * 2 < rowHeight ? rowIndex : rowIndex + 1;

    /// <summary>
    /// 插入点换算成 <see cref="System.Collections.ObjectModel.Collection{T}.Move(int, int)"/> 的目标索引；
    /// 原地放回（k 等于原索引或原索引 + 1）返回 null。
    /// </summary>
    public static int? ToMoveIndex(int oldIndex, int insertionIndex) =>
        insertionIndex == oldIndex || insertionIndex == oldIndex + 1
            ? null
            : insertionIndex > oldIndex ? insertionIndex - 1 : insertionIndex;
}
