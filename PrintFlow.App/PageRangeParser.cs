namespace PrintFlow;

public static class PageRangeParser
{
    public static IReadOnlyList<int> Parse(string? text, int pageCount)
    {
        if (pageCount <= 0) return [];
        text = text?.Trim();
        if (string.IsNullOrWhiteSpace(text) || text is "全部" or "all" or "All") return Enumerable.Range(0, pageCount).ToArray();
        var pages = new SortedSet<int>();
        foreach (var rawPart in text.Split([',', '，'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var part = rawPart.Replace("–", "-").Replace("—", "-");
            if (part.Contains('-'))
            {
                var ends = part.Split('-', 2, StringSplitOptions.TrimEntries);
                if (!int.TryParse(ends[0], out var start) || !int.TryParse(ends[1], out var end)) throw new FormatException($"无法识别页码范围：{rawPart}");
                if (start > end) (start, end) = (end, start);
                if (start < 1 || end > pageCount) throw new ArgumentOutOfRangeException(nameof(text), $"页码范围必须在 1 至 {pageCount} 之间。");
                for (var page = start; page <= end; page++) pages.Add(page - 1);
            }
            else
            {
                if (!int.TryParse(part, out var page) || page < 1 || page > pageCount) throw new ArgumentOutOfRangeException(nameof(text), $"页码必须在 1 至 {pageCount} 之间：{rawPart}");
                pages.Add(page - 1);
            }
        }
        if (pages.Count == 0) throw new FormatException("请填写有效页码，例如 1-3,5。");
        return pages.ToArray();
    }
}
