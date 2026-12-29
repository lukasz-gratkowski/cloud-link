namespace CloudLink.Core;

/// <summary>
/// Brings a shown list up to date by removing and inserting only the rows that changed. A list control given
/// a new list starts again from nothing (WinUI's ListView drops every row it made and clears the selection);
/// given these changes, it keeps the rows that stay, with their selection and keyboard focus.
/// </summary>
public static class ListUpdate
{
    /// <summary>
    /// Makes <paramref name="shown"/> hold <paramref name="wanted"/>, in that order. Rows in both stay where
    /// they are (the same objects, never taken out and put back) as long as their order is the same in both,
    /// which it is when both are taken from one list, as the filtered views of the file list are. Otherwise
    /// <paramref name="shown"/> is emptied and filled again.
    /// </summary>
    public static void Match<T>(IList<T> shown, IReadOnlyList<T> wanted) where T : class
    {
        var position = new Dictionary<T, int>(wanted.Count, ReferenceEqualityComparer.Instance);
        for (int i = 0; i < wanted.Count; i++) position.TryAdd(wanted[i], i);

        // What no longer belongs goes, from the end so that the places of the others hold.
        for (int i = shown.Count - 1; i >= 0; i--)
            if (!position.ContainsKey(shown[i])) shown.RemoveAt(i);

        // What stays must already be in the wanted order (and there only once), or nothing can stay.
        for (int i = 1; i < shown.Count; i++)
        {
            if (position[shown[i - 1]] >= position[shown[i]])
            {
                shown.Clear();
                break;
            }
        }

        // What stays is now the wanted list with gaps; each new row goes into its gap.
        for (int i = 0; i < wanted.Count; i++)
            if (i >= shown.Count || !ReferenceEquals(shown[i], wanted[i])) shown.Insert(i, wanted[i]);
    }
}
