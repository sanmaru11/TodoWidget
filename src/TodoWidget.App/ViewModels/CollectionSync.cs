using System.Collections.ObjectModel;

namespace TodoWidget.App.ViewModels;

public static class CollectionSync
{
    /// <summary>
    /// target을 desired와 같게 만들되, 이미 있는 요소는 그대로 둔다.
    /// (통째로 지우고 다시 넣으면 스크롤이 맨 위로 튀기 때문)
    /// </summary>
    public static void Apply<T>(ObservableCollection<T> target, IReadOnlyList<T> desired) where T : class
    {
        var keep = new HashSet<T>(desired);
        for (int i = target.Count - 1; i >= 0; i--)
            if (!keep.Contains(target[i])) target.RemoveAt(i);

        for (int i = 0; i < desired.Count; i++)
        {
            if (i < target.Count && ReferenceEquals(target[i], desired[i])) continue;
            var at = target.IndexOf(desired[i]);
            if (at >= 0) target.Move(at, i);
            else target.Insert(i, desired[i]);
        }
    }
}
