using Application.Abstractions.Services;
using ClosedXML.Excel;

namespace Integration.Services
{
    /// <summary>Rapor modelini .xlsx dosyasına çevirir. Sütun genişlikleri sabittir (sunucuda yazı tipi ölçümü gerekmez).</summary>
    public class ExcelRenderer : IExcelRenderer
    {
        private static readonly XLColor Head = XLColor.FromHtml("#1F2937"), TotalFill = XLColor.FromHtml("#F3F4F6"), Line = XLColor.FromHtml("#D1D5DB");

        public byte[] Render(IReadOnlyList<ExcelSheet> sheets)
        {
            using var book = new XLWorkbook();
            foreach (var sheet in sheets) Write(book.Worksheets.Add(sheet.Name), sheet);
            using var stream = new MemoryStream();
            // Toplam formüllerinin sonucu dosyaya yazılır; telefondaki görüntüleyiciler de toplamı gösterir.
            book.SaveAs(stream, new SaveOptions { EvaluateFormulasBeforeSaving = true });
            return stream.ToArray();
        }

        private static void Write(IXLWorksheet ws, ExcelSheet sheet)
        {
            var tables = sheet.Blocks.OfType<ExcelTable>().ToList();
            var columns = Math.Max(3, tables.Count == 0 ? 0 : tables.Max(t => t.Columns.Count));
            for (var c = 1; c <= columns; c++)
            {
                var width = tables.Where(t => t.Columns.Count >= c).Select(t => t.Columns[c - 1].Width).DefaultIfEmpty(16).Max();
                if (c == 1 && sheet.Blocks.OfType<ExcelSummary>().Any()) width = Math.Max(width, 34);
                ws.Column(c).Width = width;
            }

            var row = 1;
            ws.Cell(row, 1).SetValue(sheet.Title).Style.Font.SetBold().Font.SetFontSize(14);
            row++;
            foreach (var info in sheet.Info)
                ws.Cell(row++, 1).SetValue(info).Style.Font.SetFontColor(XLColor.FromHtml("#4B5563"));
            row++;

            foreach (var block in sheet.Blocks)
            {
                row = block switch
                {
                    ExcelTable table => WriteTable(ws, table, row, tables.Count == 1),
                    ExcelSummary summary => WriteSummary(ws, summary, row),
                    _ => throw new ArgumentException("Bilinmeyen blok: " + block.GetType().Name)
                };
                row++;
            }

            ws.PageSetup.PageOrientation = columns > 6 ? XLPageOrientation.Landscape : XLPageOrientation.Portrait;
            ws.PageSetup.PaperSize = XLPaperSize.A4Paper;
            ws.PageSetup.FitToPages(1, 0);
        }

        private static int WriteTable(IXLWorksheet ws, ExcelTable table, int row, bool freeze)
        {
            if (table.Title is not null) ws.Cell(row++, 1).SetValue(table.Title).Style.Font.SetBold().Font.SetFontSize(12);
            var count = table.Columns.Count;
            for (var c = 0; c < count; c++) ws.Cell(row, c + 1).SetValue(table.Columns[c].Header);
            var header = ws.Range(row, 1, row, count);
            header.Style.Font.SetBold().Font.SetFontColor(XLColor.White).Fill.SetBackgroundColor(Head);
            header.Style.Alignment.SetWrapText().Alignment.SetVertical(XLAlignmentVerticalValues.Center);
            if (freeze) ws.SheetView.FreezeRows(row);
            row++;

            if (table.Rows.Count == 0)
            {
                ws.Cell(row, 1).SetValue("Bu aralıkta kayıt yok.").Style.Font.SetItalic();
                return row + 1;
            }

            var first = row;
            foreach (var values in table.Rows)
            {
                for (var c = 0; c < count; c++) SetCell(ws.Cell(row, c + 1), values[c], table.Columns[c].Format);
                row++;
            }
            var body = ws.Range(first, 1, row - 1, count);
            body.Style.Border.SetInsideBorder(XLBorderStyleValues.Thin).Border.SetInsideBorderColor(Line)
                .Border.SetOutsideBorder(XLBorderStyleValues.Thin).Border.SetOutsideBorderColor(Line);

            for (var c = 0; c < count; c++)
                if (table.Columns[c].Bold) ws.Range(first, c + 1, row - 1, c + 1).Style.Font.SetBold();

            if (table.Columns.Any(c => c.Total))
            {
                ws.Cell(row, 1).SetValue(table.TotalLabel);
                for (var c = 0; c < count; c++)
                {
                    if (!table.Columns[c].Total) continue;
                    var cell = ws.Cell(row, c + 1);
                    cell.FormulaA1 = $"SUM({ws.Cell(first, c + 1).Address}:{ws.Cell(row - 1, c + 1).Address})";
                    ApplyFormat(cell, table.Columns[c].Format);
                }
                ws.Range(row, 1, row, count).Style.Font.SetBold().Fill.SetBackgroundColor(TotalFill).Border.SetTopBorder(XLBorderStyleValues.Medium);
                row++;
            }
            return row;
        }

        private static int WriteSummary(IXLWorksheet ws, ExcelSummary summary, int row)
        {
            ws.Cell(row, 1).SetValue(summary.Title);
            ws.Range(row, 1, row, 3).Style.Font.SetBold().Font.SetFontColor(XLColor.White).Fill.SetBackgroundColor(Head);
            row++;
            foreach (var line in summary.Lines)
            {
                ws.Cell(row, 1).SetValue(line.Label);
                SetCell(ws.Cell(row, 2), line.Value, line.Format);
                if (line.Note is not null) ws.Cell(row, 3).SetValue(line.Note).Style.Font.SetFontColor(XLColor.FromHtml("#6B7280"));
                var range = ws.Range(row, 1, row, 3);
                range.Style.Border.SetBottomBorder(XLBorderStyleValues.Thin).Border.SetBottomBorderColor(Line);
                if (line.Strong) range.Style.Font.SetBold().Fill.SetBackgroundColor(TotalFill);
                row++;
            }
            return row;
        }

        private static void SetCell(IXLCell cell, object? value, ExcelFormat format)
        {
            switch (value)
            {
                case null: return;
                case decimal d: cell.SetValue(d); break;
                case int i: cell.SetValue(i); break;
                case DateOnly date: cell.SetValue(date.ToDateTime(TimeOnly.MinValue)); break;
                default: cell.SetValue(value.ToString()); break; // metin olarak yazılır; "=" ile başlasa da formül olmaz
            }
            if (format == ExcelFormat.Flag) cell.Style.Fill.SetBackgroundColor(XLColor.FromHtml("#FEF3C7")).Font.SetFontColor(XLColor.FromHtml("#92400E"));
            ApplyFormat(cell, value is string ? ExcelFormat.Text : format);
        }

        private static void ApplyFormat(IXLCell cell, ExcelFormat format)
        {
            var code = format switch
            {
                ExcelFormat.Date => "dd.mm.yyyy",
                ExcelFormat.Money => "#,##0.00 \"₺\"",
                ExcelFormat.UnitPrice => "#,##0.00## \"₺\"",
                ExcelFormat.Number => "#,##0.##",
                ExcelFormat.Integer => "#,##0",
                _ => null
            };
            if (code is not null) cell.Style.NumberFormat.Format = code;
            if (format == ExcelFormat.Date) cell.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Left);
        }
    }
}
