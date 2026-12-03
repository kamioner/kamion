using System;
using System.Collections.Generic;
using Game.Controls;

namespace Game.UI.Settings
{
    /// <summary>Focus policy for the settings panel's single column of button rows.</summary>
    internal static class PcSettingsNavigation
    {
        internal static void Wire<T>(IReadOnlyList<T[]> rows, Func<T, bool> available,
            Action<T, T, T, T, T> setLinks) where T : class
        {
            var items = new T[rows.Count][];
            var lengths = new[] { new int[rows.Count] };
            for (int r = 0; r < rows.Count; r++)
            {
                var active = new List<T>(rows[r].Length);
                foreach (var item in rows[r])
                {
                    if (available(item)) active.Add(item);
                    else if (item != null) setLinks(item, null, null, null, null);
                }
                items[r] = active.ToArray();
                lengths[0][r] = active.Count;
            }

            for (int r = 0; r < items.Length; r++)
            for (int i = 0; i < items[r].Length; i++)
                setLinks(items[r][i], Neighbour(r, i, NavDir.Left), Neighbour(r, i, NavDir.Right),
                    Neighbour(r, i, NavDir.Up), Neighbour(r, i, NavDir.Down));

            T Neighbour(int row, int index, NavDir direction) =>
                MenuNavGrid.Neighbour(lengths, 0, row, index, direction, out _, out int nextRow, out int nextIndex)
                    ? items[nextRow][nextIndex] : null;
        }

        /// <summary>First available content control, or the open tab when there is no available content.</summary>
        internal static T Entry<T>(IReadOnlyList<T[]> rows, T openTab, Func<T, bool> available) where T : class
        {
            // Row 0 is the tab strip. The last row is the footer.
            for (int r = 1; r < rows.Count - 1; r++)
                foreach (var item in rows[r])
                    if (available(item)) return item;
            return available(openTab) ? openTab : null;
        }
    }
}
