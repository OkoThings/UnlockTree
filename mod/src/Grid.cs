using System;

namespace UnlockTree
{
    /// Grid sizes for several tiles shown together. At most 5 wide (user rule), except a leaf box of more than 15
    /// tiles in the tree, which keeps 3 rows and grows wider rather than taller.
    public static class Grid
    {
        public const int MaxCols = 5, MaxRows = 3;

        /// leaf children of a node, boxed in the tree: as few rows as rows of 5 allow (max 3), then balanced:
        /// 6 -> 3+3, 7 -> 4+3, 11 -> 4+4+3; beyond 15, 3 longer rows
        public static (int rows, int cols) Leaves(int n)
        {
            if (n <= 0) return (0, 0);
            int rows = Math.Min(MaxRows, (n + MaxCols - 1) / MaxCols);
            return (rows, (n + rows - 1) / rows);
        }

        /// members of an open group, in its floating panel: 5 wide, as tall as needed
        public static (int rows, int cols) Popup(int n)
        {
            if (n <= 0) return (0, 0);
            int cols = Math.Min(n, MaxCols);
            return ((n + cols - 1) / cols, cols);
        }
    }
}
