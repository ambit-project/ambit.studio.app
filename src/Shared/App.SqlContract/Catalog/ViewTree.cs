using System.Globalization;
using System.Text.RegularExpressions;

namespace App.SqlContract.Catalog;

/// <summary>
/// PostgreSQL does not say whether a column of a view can be null, so it is read from the query of the view: a column taken
/// straight from a table, which no outer join can empty, is as strict as in the table. Everything else may be null. When the
/// text looks different than expected, columns only become nullable, and never the other way round.
/// </summary>
internal static partial class ViewTree
{
    /// <summary>The number of a column of the view, and the column of a table that it comes from.</summary>
    public static Dictionary<int, (long Table, int Column)> Origins(string? tree)
    {
        var origins = new Dictionary<int, (long, int)>();
        if (tree is null)
        {
            return origins;
        }
        var depths = Depths(tree);
        foreach (Match entry in PlainColumn().Matches(tree))
        {
            var column = entry.Groups["column"].Value;
            var isOfTheViewItself = depths[entry.Index] == 2;
            var isNeverEmptied =
                column.Contains(":varnullingrels (b)", StringComparison.Ordinal)
                && column.Contains(":varlevelsup 0", StringComparison.Ordinal);
            if (isOfTheViewItself && isNeverEmptied)
            {
                origins[Number("position")] = (
                    long.Parse(entry.Groups["table"].Value, CultureInfo.InvariantCulture),
                    Number("attribute")
                );
            }

            int Number(string group) => int.Parse(entry.Groups[group].Value, CultureInfo.InvariantCulture);
        }
        return origins;
    }

    private static int[] Depths(string tree)
    {
        var depths = new int[tree.Length];
        var depth = 0;
        for (var i = 0; i < tree.Length; i++)
        {
            if (tree[i] == '{')
            {
                depth++;
            }
            depths[i] = depth;
            if (tree[i] == '}')
            {
                depth--;
            }
        }
        return depths;
    }

    [GeneratedRegex(
        @"\{TARGETENTRY :expr \{VAR (?<column>[^{}]*)\} :resno (?<position>\d+) :resname \S+ :ressortgroupref \d+ :resorigtbl (?<table>\d+) :resorigcol (?<attribute>\d+)"
    )]
    private static partial Regex PlainColumn();
}
