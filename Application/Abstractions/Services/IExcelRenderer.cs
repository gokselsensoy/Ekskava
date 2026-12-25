namespace Application.Abstractions.Services
{
    /// <summary>Flag: dolu hücre dikkat çekmesi için sarıyla boyanan metin.</summary>
    public enum ExcelFormat { Text, Date, Money, UnitPrice, Number, Integer, Flag }

    /// <param name="Total">Alt satırda SUM formülüyle toplanır.</param>
    public record ExcelColumn(string Header, int Width = 14, ExcelFormat Format = ExcelFormat.Text, bool Total = false, bool Bold = false);

    /// <summary>Sayfadaki bir tablo. Hücre türleri: string, decimal, int, DateOnly, null.</summary>
    public record ExcelTable(string? Title, IReadOnlyList<ExcelColumn> Columns, IReadOnlyList<object?[]> Rows, string TotalLabel = "TOPLAM");

    /// <summary>Etiket-değer özeti; Strong satırlar kalın yazılır.</summary>
    public record ExcelSummaryLine(string Label, object? Value, ExcelFormat Format = ExcelFormat.Money, bool Strong = false, string? Note = null);
    public record ExcelSummary(string Title, IReadOnlyList<ExcelSummaryLine> Lines);

    /// <summary>Blocks: sırayla alt alta yazılan ExcelTable ve ExcelSummary öğeleri.</summary>
    public record ExcelSheet(string Name, string Title, IReadOnlyList<string> Info, IReadOnlyList<object> Blocks);

    public interface IExcelRenderer
    {
        byte[] Render(IReadOnlyList<ExcelSheet> sheets);
    }
}
