using CoffeeShop.Business.ViewModels;

namespace CoffeeShop.Business.Services;

public sealed class StatisticsPivotTable
{
    public List<string> Columns { get; init; } = new();
    public Dictionary<string, Dictionary<string, decimal>> Rows { get; init; } = new();
}

public static class StatisticsTableBuilder
{
    public static StatisticsPivotTable Pivot(
        IEnumerable<StatisticsTripleViewModel> rows,
        IEnumerable<string> columns)
    {
        var columnList = columns.ToList();
        var result = new Dictionary<string, Dictionary<string, decimal>>(StringComparer.Ordinal);

        foreach (var row in rows)
        {
            if (!result.TryGetValue(row.Row, out var values))
            {
                values = new Dictionary<string, decimal>(StringComparer.Ordinal);
                result[row.Row] = values;
            }

            values.TryGetValue(row.Column, out var current);
            values[row.Column] = current + row.Value;
        }

        return new StatisticsPivotTable
        {
            Columns = columnList,
            Rows = result
        };
    }

    public static object?[][] GetChartData(
        StatisticsPivotTable pivot,
        int? selectedRowIndex = null)
    {
        return pivot.Rows.Select(row => new object?[]
        {
            row.Key,
            pivot.Columns.Select(column => row.Value.GetValueOrDefault(column)).ToArray()
        }).ToList().ToArray();
    }
}
