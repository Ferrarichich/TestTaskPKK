using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Documents;
using System.Windows;
using TestTaskPKK.Models;
using System.Text.RegularExpressions;
using System.Windows.Media;

namespace TestTaskPKK.Services
{
    public class ReportService
    {
        // Общие параметры оформления
        private readonly FontFamily _font = new("Arial");
        private readonly double _fontSize = 13.3; // ≈ 10 pt в Word
        private readonly Thickness _paragraphMargin = new(0, 0, 0, 10);

        public FlowDocument BuildReport(
            IEnumerable<ResponsibleStat> statistics,
            string sortDescription)
        {
            var doc = new FlowDocument
            {
                FontFamily = _font,
                FontSize = _fontSize,
                PagePadding = new Thickness(76, 40, 40, 40)
            };

            AddTitle(doc);
            AddSummary(doc, statistics, sortDescription);
            AddTable(doc, statistics);
            AddDate(doc);

            return doc;
        }

        public void SaveToRtf(FlowDocument document, string path)
        {
            using var fs = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None);
            new TextRange(document.ContentStart, document.ContentEnd)
                .Save(fs, DataFormats.Rtf);
        }

        public void SaveToTxt(IEnumerable<ResponsibleStat> statistics, string sortDescription, string path)
        {
            var sb = new StringBuilder();

            sb.AppendLine("Справка о неисполненных документах и обращениях граждан");
            sb.AppendLine();

            int totalRkk = statistics.Sum(x => x.RkkCount);
            int totalAppeal = statistics.Sum(x => x.AppealCount);
            int total = totalRkk + totalAppeal;

            sb.AppendLine($"Не исполнено в срок {total} документов, из них:");
            sb.AppendLine($"- количество неисполненных входящих документов: {totalRkk};");
            sb.AppendLine($"- количество неисполненных письменных обращений граждан: {totalAppeal}.");
            sb.AppendLine();

            sb.AppendLine($"Сортировка: {sortDescription}.");
            sb.AppendLine();

            sb.AppendLine("№\tОтветственный\tРКК\tОбращения\tВсего");

            int index = 1;
            foreach (var s in statistics)
            {
                sb.AppendLine(
                    $"{index++}\t" +
                    $"{s.FullName}\t" +
                    $"{s.RkkCount}\t" +
                    $"{s.AppealCount}\t" +
                    $"{s.Total}");
            }

            sb.AppendLine();
            sb.AppendLine($"Дата составления справки: {DateTime.Now:dd.MM.yyyy}");

            File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
        }

        // ---------------- private helpers ----------------

        private void AddTitle(FlowDocument doc)
        {
            doc.Blocks.Add(new Paragraph(new Run(
                "Справка о неисполненных документах и обращениях граждан"))
            {
                FontSize = 18.7,
                FontWeight = FontWeights.Bold,
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(40)
            });
        }

        private void AddSummary(
            FlowDocument doc,
            IEnumerable<ResponsibleStat> stats,
            string sortDescription)
        {
            int totalRkk = stats.Sum(x => x.RkkCount);
            int totalAppeal = stats.Sum(x => x.AppealCount);
            int total = totalRkk + totalAppeal;

            var p1 = new Paragraph { FontFamily = _font, FontSize = _fontSize, Margin = _paragraphMargin };
            p1.Inlines.Add("Не исполнено в срок ");
            p1.Inlines.Add(new Run(total.ToString()) { FontWeight = FontWeights.Bold });
            p1.Inlines.Add(" документов, из них:");
            doc.Blocks.Add(p1);

            var p2 = new Paragraph { FontFamily = _font, FontSize = _fontSize, Margin = _paragraphMargin };
            p2.Inlines.Add("- количество неисполненных входящих документов: ");
            p2.Inlines.Add(new Run(totalRkk.ToString()) { FontWeight = FontWeights.Bold });
            p2.Inlines.Add(";");
            doc.Blocks.Add(p2);

            var p3 = new Paragraph { FontFamily = _font, FontSize = _fontSize, Margin = _paragraphMargin };
            p3.Inlines.Add("- количество неисполненных письменных обращений граждан: ");
            p3.Inlines.Add(new Run(totalAppeal.ToString()) { FontWeight = FontWeights.Bold });
            p3.Inlines.Add(".");
            doc.Blocks.Add(p3);

            var sortParagraph = new Paragraph { FontFamily = _font, FontSize = _fontSize, Margin = _paragraphMargin };
            sortParagraph.Inlines.Add("Сортировка: ");
            sortParagraph.Inlines.Add(new Run(sortDescription) { FontWeight = FontWeights.Bold });
            sortParagraph.Inlines.Add(".");
            doc.Blocks.Add(sortParagraph);
        }

        private void AddTable(FlowDocument doc, IEnumerable<ResponsibleStat> stats)
        {
            var table = new Table { CellSpacing = 0 };

            table.Columns.Add(new TableColumn { Width = new GridLength(28) });
            table.Columns.Add(new TableColumn { Width = new GridLength(167) });
            table.Columns.Add(new TableColumn { Width = new GridLength(167) });
            table.Columns.Add(new TableColumn { Width = new GridLength(167) });
            table.Columns.Add(new TableColumn { Width = new GridLength(134) });

            var headerGroup = new TableRowGroup();
            var header = new TableRow();

            header.Cells.Add(Cell("№ п.п.", true));
            header.Cells.Add(Cell("Ответственный исполнитель", true));
            header.Cells.Add(Cell("Количество неисполненных входящих документов", true));
            header.Cells.Add(Cell("Количество неисполненных письменных обращений граждан", true));
            header.Cells.Add(Cell("Общее количество документов и обращений", true));

            headerGroup.Rows.Add(header);
            table.RowGroups.Add(headerGroup);

            var bodyGroup = new TableRowGroup();
            int index = 1;

            foreach (var s in stats)
            {
                var row = new TableRow();
                row.Cells.Add(Cell(index++.ToString()));
                row.Cells.Add(Cell(ToShortName(s.FullName), alignment: TextAlignment.Left));
                row.Cells.Add(Cell(s.RkkCount.ToString()));
                row.Cells.Add(Cell(s.AppealCount.ToString()));
                row.Cells.Add(Cell(s.Total.ToString()));
                bodyGroup.Rows.Add(row);
            }

            table.RowGroups.Add(bodyGroup);
            doc.Blocks.Add(table);
        }

        private void AddDate(FlowDocument doc)
        {
            var dateParagraph = new Paragraph
            {
                FontFamily = _font,
                FontSize = _fontSize,
                Margin = new Thickness(0, 20, 0, 0)
            };

            dateParagraph.Inlines.Add("Дата составления справки: ");
            dateParagraph.Inlines.Add(new Run(DateTime.Now.ToString("dd.MM.yyyy"))
            {
                FontWeight = FontWeights.Bold
            });

            doc.Blocks.Add(dateParagraph);
        }

        private TableCell Cell(string text, bool bold = false, TextAlignment alignment = TextAlignment.Center)
        {
            return new TableCell(new Paragraph(new Run(text))
            {
                FontFamily = _font,
                FontSize = _fontSize,
                FontWeight = bold ? FontWeights.Bold : FontWeights.Normal,
                TextAlignment = alignment
            })
            {
                BorderThickness = new Thickness(1),
                BorderBrush = Brushes.Black,
                Padding = new Thickness(5),
                TextAlignment = alignment
            };
        }

        private string ToShortName(string fullName)
        {
            if (string.IsNullOrWhiteSpace(fullName))
                return fullName;

            fullName = Regex.Replace(fullName, @"\s*\(.*?\)", "").Trim();

            if (Regex.IsMatch(fullName, @"^[А-ЯЁA-Z][а-яёa-z]+(\s+[А-ЯЁA-Z]\.[А-ЯЁA-Z]\.)$"))
                return fullName;

            var parts = fullName.Split([' '], StringSplitOptions.RemoveEmptyEntries);

            if (parts.Length < 2)
                return fullName;

            var lastName = parts[0];
            var initials = string.Join(
                "",
                parts.Skip(1)
                     .Where(p => char.IsLetter(p[0]))
                     .Select(p => $"{p[0]}.")
            );

            return $"{lastName} {initials}";
        }
    }
}
