using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using WFC = System.Windows.Forms.DataVisualization.Charting;
using Drawing = System.Drawing;

namespace Anastasia423WPF.Windows
{
    public class SalesRow
    {
        public string ProductName { get; set; }
        public int Quantity { get; set; }
        public decimal Revenue { get; set; }
    }

    public class StockRow
    {
        public int ID { get; set; }
        public string Name { get; set; }
        public decimal Price { get; set; }
        public double Discount { get; set; }
        public int Quantity { get; set; }
        public decimal TotalValue => Price * (1 - (decimal)Discount / 100) * Quantity;
    }

    public partial class SalesReportWindow : Window
    {
        private List<SalesRow> _rows = new List<SalesRow>();
        private List<StockRow> _stockRows = new List<StockRow>();
        private bool _stockReady;

        public SalesReportWindow()
        {
            InitializeComponent();
            StockFilterCombo.SelectedIndex = 0;
            _stockReady = true;

            LoadReport();
            LoadStockReport();
        }

        // ---------- ПРОДАЖИ ЗА ПЕРИОД ----------

        private void LoadReport()
        {
            if (FromPicker.SelectedDate.HasValue && ToPicker.SelectedDate.HasValue &&
                FromPicker.SelectedDate.Value > ToPicker.SelectedDate.Value)
            {
                MessageBox.Show("Дата начала периода не может быть позже даты окончания!", "Ошибка периода",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            DateTime from = FromPicker.SelectedDate ?? new DateTime(2000, 1, 1);
            DateTime to = (ToPicker.SelectedDate ?? new DateTime(2100, 1, 1)).AddDays(1);

            var lines = Core.Context.Product_Order
                .Include(po => po.Product)
                .Include(po => po.Order)
                .Where(po => po.Order.Status == "Выдан"
                          && po.Order.OrderDate >= from
                          && po.Order.OrderDate < to)
                .ToList();

            _rows = lines
                .GroupBy(po => new { po.ProductID, po.Product.Name })
                .Select(g => new SalesRow
                {
                    ProductName = g.Key.Name,
                    Quantity = g.Sum(x => x.CountProd),
                    Revenue = g.Sum(x => x.Product.Price * (1 - (decimal)x.Product.Discount / 100) * x.CountProd)
                })
                .OrderByDescending(r => r.Revenue)
                .ToList();

            SalesGrid.ItemsSource = _rows;
            TotalText.Text = $"Итого: {_rows.Sum(r => r.Quantity)} шт. на сумму {_rows.Sum(r => r.Revenue):N2} руб.";

            if (ChartHost.Child is IDisposable oldChart)
            {
                oldChart.Dispose();
            }
            ChartHost.Child = BuildChart(_rows.Take(10).ToList(), 0, 0);
        }

        private string PeriodText()
        {
            if (FromPicker.SelectedDate == null && ToPicker.SelectedDate == null) return "за всё время";
            string f = FromPicker.SelectedDate?.ToString("dd.MM.yyyy") ?? "начала";
            string t = ToPicker.SelectedDate?.ToString("dd.MM.yyyy") ?? "сегодня";
            return $"с {f} по {t}";
        }

        private void Apply_Click(object sender, RoutedEventArgs e) => LoadReport();

        private void Reset_Click(object sender, RoutedEventArgs e)
        {
            FromPicker.SelectedDate = null;
            ToPicker.SelectedDate = null;
            LoadReport();
        }

        // ---------- СКЛАДСКИЕ ОСТАТКИ ----------

        private void LoadStockReport()
        {
            if (!_stockReady) return;

            var products = Core.Context.Product
                .AsNoTracking()
                .Where(p => p.IsActive)
                .OrderBy(p => p.ID)
                .ToList();

            int filterIdx = StockFilterCombo.SelectedIndex;
            if (filterIdx == 1)
            {
                products = products.Where(p => p.Quantity <= 5).ToList();
            }
            else if (filterIdx == 2)
            {
                products = products.Where(p => p.Quantity == 0).ToList();
            }

            if (!string.IsNullOrWhiteSpace(StockSearchBox.Text))
            {
                string query = StockSearchBox.Text.Trim().ToLower();
                products = products.Where(p => p.Name != null && p.Name.ToLower().Contains(query)).ToList();
            }

            _stockRows = products.Select(p => new StockRow
            {
                ID = p.ID,
                Name = p.Name,
                Price = p.Price,
                Discount = p.Discount,
                Quantity = p.Quantity
            }).ToList();

            StockGrid.ItemsSource = _stockRows;
            StockTotalText.Text =
                $"Позиций: {_stockRows.Count}   |   Всего на складе: {_stockRows.Sum(r => r.Quantity)} шт.   |   Стоимость остатков (со скидкой): {_stockRows.Sum(r => r.TotalValue):N2} руб.";
        }

        private string StockFilterLabel()
        {
            return (StockFilterCombo.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Все товары";
        }

        private void StockFilter_Changed(object sender, SelectionChangedEventArgs e) => LoadStockReport();

        private void StockSearch_TextChanged(object sender, TextChangedEventArgs e) => LoadStockReport();

        private void RefreshStock_Click(object sender, RoutedEventArgs e) => LoadStockReport();

        private void Close_Click(object sender, RoutedEventArgs e) => Close();

        // ---------- ДИАГРАММА ----------

        private WFC.Chart BuildChart(List<SalesRow> data, int width, int height)
        {
            var chart = new WFC.Chart { BackColor = Drawing.Color.White };
            if (width > 0)
            {
                chart.Width = width;
                chart.Height = height;
            }
            else
            {
                chart.Dock = System.Windows.Forms.DockStyle.Fill;
            }

            var area = new WFC.ChartArea("main");
            area.AxisX.Interval = 1;
            area.AxisX.LabelStyle.Angle = -45;
            area.AxisX.MajorGrid.Enabled = false;
            area.AxisY.Title = "Выручка, руб.";
            chart.ChartAreas.Add(area);

            chart.Titles.Add("Топ-10 товаров по выручке");

            var series = new WFC.Series("Выручка")
            {
                ChartType = WFC.SeriesChartType.Column,
                IsValueShownAsLabel = true,
                LabelFormat = "N0",
                Color = Drawing.Color.FromArgb(133, 60, 70)
            };
            foreach (var r in data)
            {
                string name = r.ProductName.Length > 18 ? r.ProductName.Substring(0, 18) + "..." : r.ProductName;
                series.Points.AddXY(name, (double)r.Revenue);
            }
            chart.Series.Add(series);
            return chart;
        }

        // ---------- ОБЩИЕ КНОПКИ ЭКСПОРТА ----------

        private void ExportExcel_Click(object sender, RoutedEventArgs e)
        {
            if (ReportsTab.SelectedIndex == 0)
                ExportSalesToExcel();
            else
                ExportStockToExcel();
        }

        private void ExportWord_Click(object sender, RoutedEventArgs e)
        {
            if (ReportsTab.SelectedIndex == 0)
                ExportSalesToWord();
            else
                ExportStockToWord();
        }

        // ---------- ЭКСПОРТ ПРОДАЖ В EXCEL ----------

        private void ExportSalesToExcel()
        {
            if (_rows.Count == 0)
            {
                MessageBox.Show("Нет данных для экспорта (выданных заказов за выбранный период нет).");
                return;
            }

            System.Type excelType = System.Type.GetTypeFromProgID("Excel.Application");
            if (excelType == null)
            {
                MessageBox.Show("На компьютере не найден Microsoft Excel.", "Ошибка экспорта",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var dlg = new SaveFileDialog
            {
                Filter = "Excel (*.xlsx)|*.xlsx",
                FileName = $"Продажи_{DateTime.Now:yyyy-MM-dd}.xlsx"
            };
            if (dlg.ShowDialog(this) != true) return;

            CultureInfo oldCulture = Thread.CurrentThread.CurrentCulture;
            dynamic app = null;
            dynamic wb = null;
            bool saved = false;
            string errorMessage = null;

            try
            {
                Thread.CurrentThread.CurrentCulture = new CultureInfo("en-US");

                app = Activator.CreateInstance(excelType);
                app.Visible = false;
                app.DisplayAlerts = false;

                wb = app.Workbooks.Add();
                dynamic ws = wb.Worksheets[1];
                ws.Name = "Продажи";

                ws.Range["A1"].Value2 = "Отчёт по продажам товаров";
                ws.Range["A1"].Font.Bold = true;
                ws.Range["A1"].Font.Size = 14;
                ws.Range["A2"].Value2 = "Период: " + PeriodText();

                ws.Range["A4"].Value2 = "Товар";
                ws.Range["B4"].Value2 = "Количество, шт.";
                ws.Range["C4"].Value2 = "Выручка, руб.";
                dynamic head = ws.Range["A4:C4"];
                head.Font.Bold = true;
                head.Interior.Color = Drawing.ColorTranslator.ToOle(Drawing.Color.LightGray);

                int r = 5;
                foreach (var row in _rows)
                {
                    ws.Range["A" + r].Value2 = row.ProductName;
                    ws.Range["B" + r].Value2 = row.Quantity;
                    ws.Range["C" + r].Value2 = (double)row.Revenue;
                    r++;
                }
                int last = r - 1;

                ws.Range["A" + r].Value2 = "Итого";
                ws.Range["B" + r].Formula = $"=SUM(B5:B{last})";
                ws.Range["C" + r].Formula = $"=SUM(C5:C{last})";
                ws.Range[$"A{r}:C{r}"].Font.Bold = true;

                try { ws.Range[$"C5:C{r}"].NumberFormat = "#,##0.00"; } catch { }
                ws.Range[$"A4:C{r}"].Borders.LineStyle = 1;
                ws.Range["A:C"].EntireColumn.AutoFit();

                int chartLast = Math.Min(last, 14);
                dynamic anchor = ws.Range["E4"];
                dynamic charts = ws.ChartObjects();
                dynamic co = charts.Add((double)anchor.Left, (double)anchor.Top, 520, 320);
                dynamic ch = co.Chart;
                ch.ChartType = 51;

                dynamic sc = ch.SeriesCollection();
                dynamic s = sc.NewSeries();
                s.Name = "Выручка, руб.";
                s.Values = ws.Range[$"C5:C{chartLast}"];
                s.XValues = ws.Range[$"A5:A{chartLast}"];
                ch.HasTitle = true;
                ch.ChartTitle.Text = "Топ-10 товаров по выручке";
                ch.HasLegend = false;

                wb.SaveAs(dlg.FileName, 51);
                saved = true;
            }
            catch (Exception ex)
            {
                errorMessage = ex.Message;
            }
            finally
            {
                if (wb != null) { try { wb.Close(false); } catch { } wb = null; }
                if (app != null) { try { app.Quit(); } catch { } app = null; }
                Thread.CurrentThread.CurrentCulture = oldCulture;
                GC.Collect();
                GC.WaitForPendingFinalizers();
            }

            FinishExport(saved, errorMessage, dlg.FileName, "Excel");
        }

        // ---------- ЭКСПОРТ ПРОДАЖ В WORD ----------

        private void ExportSalesToWord()
        {
            if (_rows.Count == 0)
            {
                MessageBox.Show("Нет данных для экспорта (выданных заказов за выбранный период нет).");
                return;
            }

            System.Type wordType = System.Type.GetTypeFromProgID("Word.Application");
            if (wordType == null)
            {
                MessageBox.Show("На компьютере не найден Microsoft Word.", "Ошибка экспорта",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var dlg = new SaveFileDialog
            {
                Filter = "Word (*.docx)|*.docx",
                FileName = $"Продажи_{DateTime.Now:yyyy-MM-dd}.docx"
            };
            if (dlg.ShowDialog(this) != true) return;

            string img = Path.Combine(Path.GetTempPath(), "sales_chart.png");
            using (var chart = BuildChart(_rows.Take(10).ToList(), 900, 450))
            {
                chart.SaveImage(img, WFC.ChartImageFormat.Png);
            }

            dynamic app = null;
            dynamic doc = null;
            bool saved = false;
            string errorMessage = null;

            try
            {
                app = Activator.CreateInstance(wordType);
                app.Visible = false;
                doc = app.Documents.Add();
                dynamic sel = app.Selection;

                WriteLine(sel, "Отчёт по продажам товаров", 16, true, 1);
                WriteLine(sel, "Период: " + PeriodText(), 12, false, 1);
                WriteLine(sel, "Дата формирования: " + DateTime.Now.ToString("dd.MM.yyyy HH:mm"), 12, false, 1);
                WriteLine(sel, "", 12, false, 0);

                dynamic tbl = doc.Tables.Add(sel.Range, _rows.Count + 2, 3);
                tbl.Borders.Enable = 1;
                tbl.Range.Font.Size = 11;

                tbl.Cell(1, 1).Range.Text = "Товар";
                tbl.Cell(1, 2).Range.Text = "Количество, шт.";
                tbl.Cell(1, 3).Range.Text = "Выручка, руб.";
                tbl.Rows[1].Range.Font.Bold = 1;

                for (int i = 0; i < _rows.Count; i++)
                {
                    tbl.Cell(i + 2, 1).Range.Text = _rows[i].ProductName;
                    tbl.Cell(i + 2, 2).Range.Text = _rows[i].Quantity.ToString();
                    tbl.Cell(i + 2, 3).Range.Text = _rows[i].Revenue.ToString("N2");
                }
                int lastRow = _rows.Count + 2;
                tbl.Cell(lastRow, 1).Range.Text = "Итого";
                tbl.Cell(lastRow, 2).Range.Text = _rows.Sum(r => r.Quantity).ToString();
                tbl.Cell(lastRow, 3).Range.Text = _rows.Sum(r => r.Revenue).ToString("N2");
                tbl.Rows[lastRow].Range.Font.Bold = 1;

                sel.EndKey(6);
                WriteLine(sel, "", 12, false, 0);
                WriteLine(sel, "Диаграмма: топ-10 товаров по выручке", 12, true, 1);
                sel.ParagraphFormat.Alignment = 1;
                dynamic pic = sel.InlineShapes.AddPicture(img);
                pic.Width = 450f;
                pic.Height = 225f;

                doc.Content.Font.Name = "Times New Roman";

                doc.SaveAs2(dlg.FileName, 12);
                saved = true;
            }
            catch (Exception ex)
            {
                errorMessage = ex.Message;
            }
            finally
            {
                if (doc != null) { try { doc.Close(false); } catch { } doc = null; }
                if (app != null) { try { app.Quit(false); } catch { } app = null; }
                try { File.Delete(img); } catch { }
                GC.Collect();
                GC.WaitForPendingFinalizers();
            }

            FinishExport(saved, errorMessage, dlg.FileName, "Word");
        }

        // ---------- ЭКСПОРТ СКЛАДСКИХ ОСТАТКОВ В EXCEL ----------

        private void ExportStockToExcel()
        {
            if (_stockRows.Count == 0)
            {
                MessageBox.Show("Нет товаров для экспорта по выбранному фильтру.");
                return;
            }

            System.Type excelType = System.Type.GetTypeFromProgID("Excel.Application");
            if (excelType == null)
            {
                MessageBox.Show("На компьютере не найден Microsoft Excel.", "Ошибка экспорта",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var dlg = new SaveFileDialog
            {
                Filter = "Excel (*.xlsx)|*.xlsx",
                FileName = $"Остатки_{DateTime.Now:yyyy-MM-dd}.xlsx"
            };
            if (dlg.ShowDialog(this) != true) return;

            CultureInfo oldCulture = Thread.CurrentThread.CurrentCulture;
            dynamic app = null;
            dynamic wb = null;
            bool saved = false;
            string errorMessage = null;

            try
            {
                Thread.CurrentThread.CurrentCulture = new CultureInfo("en-US");

                app = Activator.CreateInstance(excelType);
                app.Visible = false;
                app.DisplayAlerts = false;

                wb = app.Workbooks.Add();
                dynamic ws = wb.Worksheets[1];
                ws.Name = "Складские остатки";

                ws.Range["A1"].Value2 = "Складские остатки товаров";
                ws.Range["A1"].Font.Bold = true;
                ws.Range["A1"].Font.Size = 14;
                ws.Range["A2"].Value2 = $"По состоянию на {DateTime.Now:dd.MM.yyyy HH:mm} ({StockFilterLabel()})";

                ws.Range["A4"].Value2 = "Код товара";
                ws.Range["B4"].Value2 = "Наименование товара";
                ws.Range["C4"].Value2 = "Цена, руб.";
                ws.Range["D4"].Value2 = "Скидка, %";
                ws.Range["E4"].Value2 = "В наличии, шт.";
                dynamic head = ws.Range["A4:E4"];
                head.Font.Bold = true;
                head.Interior.Color = Drawing.ColorTranslator.ToOle(Drawing.Color.LightGray);

                int r = 5;
                foreach (var row in _stockRows)
                {
                    ws.Range["A" + r].Value2 = row.ID;
                    ws.Range["B" + r].Value2 = row.Name;
                    ws.Range["C" + r].Value2 = (double)row.Price;
                    ws.Range["D" + r].Value2 = row.Discount;
                    ws.Range["E" + r].Value2 = row.Quantity;
                    r++;
                }
                int last = r - 1;

                ws.Range["A" + r].Value2 = "Итого";
                ws.Range["B" + r].Value2 = $"Позиций: {_stockRows.Count}";
                ws.Range["E" + r].Formula = $"=SUM(E5:E{last})";
                ws.Range[$"A{r}:E{r}"].Font.Bold = true;

                try { ws.Range[$"C5:C{last}"].NumberFormat = "#,##0"; } catch { }
                ws.Range[$"A4:E{r}"].Borders.LineStyle = 1;
                ws.Range["A:E"].EntireColumn.AutoFit();

                wb.SaveAs(dlg.FileName, 51);
                saved = true;
            }
            catch (Exception ex)
            {
                errorMessage = ex.Message;
            }
            finally
            {
                if (wb != null) { try { wb.Close(false); } catch { } wb = null; }
                if (app != null) { try { app.Quit(); } catch { } app = null; }
                Thread.CurrentThread.CurrentCulture = oldCulture;
                GC.Collect();
                GC.WaitForPendingFinalizers();
            }

            FinishExport(saved, errorMessage, dlg.FileName, "Excel");
        }

        // ---------- ЭКСПОРТ СКЛАДСКИХ ОСТАТКОВ В WORD ----------

        private void ExportStockToWord()
        {
            if (_stockRows.Count == 0)
            {
                MessageBox.Show("Нет товаров для экспорта по выбранному фильтру.");
                return;
            }

            System.Type wordType = System.Type.GetTypeFromProgID("Word.Application");
            if (wordType == null)
            {
                MessageBox.Show("На компьютере не найден Microsoft Word.", "Ошибка экспорта",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var dlg = new SaveFileDialog
            {
                Filter = "Word (*.docx)|*.docx",
                FileName = $"Остатки_{DateTime.Now:yyyy-MM-dd}.docx"
            };
            if (dlg.ShowDialog(this) != true) return;

            dynamic app = null;
            dynamic doc = null;
            bool saved = false;
            string errorMessage = null;

            try
            {
                app = Activator.CreateInstance(wordType);
                app.Visible = false;
                doc = app.Documents.Add();
                dynamic sel = app.Selection;

                WriteLine(sel, "Складские остатки товаров", 16, true, 1);
                WriteLine(sel, $"По состоянию на {DateTime.Now:dd.MM.yyyy HH:mm} ({StockFilterLabel()})", 12, false, 1);
                WriteLine(sel, "", 12, false, 0);

                dynamic tbl = doc.Tables.Add(sel.Range, _stockRows.Count + 2, 5);
                tbl.Borders.Enable = 1;
                tbl.Range.Font.Size = 11;

                tbl.Cell(1, 1).Range.Text = "Код товара";
                tbl.Cell(1, 2).Range.Text = "Наименование товара";
                tbl.Cell(1, 3).Range.Text = "Цена, руб.";
                tbl.Cell(1, 4).Range.Text = "Скидка, %";
                tbl.Cell(1, 5).Range.Text = "В наличии, шт.";
                tbl.Rows[1].Range.Font.Bold = 1;

                for (int i = 0; i < _stockRows.Count; i++)
                {
                    tbl.Cell(i + 2, 1).Range.Text = _stockRows[i].ID.ToString();
                    tbl.Cell(i + 2, 2).Range.Text = _stockRows[i].Name;
                    tbl.Cell(i + 2, 3).Range.Text = _stockRows[i].Price.ToString("N0");
                    tbl.Cell(i + 2, 4).Range.Text = _stockRows[i].Discount.ToString();
                    tbl.Cell(i + 2, 5).Range.Text = _stockRows[i].Quantity.ToString();
                }

                int lastRow = _stockRows.Count + 2;
                tbl.Cell(lastRow, 1).Range.Text = "Итого";
                tbl.Cell(lastRow, 2).Range.Text = $"Позиций: {_stockRows.Count}";
                tbl.Cell(lastRow, 5).Range.Text = _stockRows.Sum(r => r.Quantity).ToString();
                tbl.Rows[lastRow].Range.Font.Bold = 1;

                sel.EndKey(6);
                WriteLine(sel, "", 12, false, 0);
                WriteLine(sel, $"Общая стоимость остатков (со скидкой): {_stockRows.Sum(r => r.TotalValue):N2} руб.", 12, true, 0);

                doc.Content.Font.Name = "Times New Roman";

                doc.SaveAs2(dlg.FileName, 12);
                saved = true;
            }
            catch (Exception ex)
            {
                errorMessage = ex.Message;
            }
            finally
            {
                if (doc != null) { try { doc.Close(false); } catch { } doc = null; }
                if (app != null) { try { app.Quit(false); } catch { } app = null; }
                GC.Collect();
                GC.WaitForPendingFinalizers();
            }

            FinishExport(saved, errorMessage, dlg.FileName, "Word");
        }

        // ---------- ВСПОМОГАТЕЛЬНЫЕ МЕТОДЫ ----------

        private static void WriteLine(dynamic sel, string text, int size, bool bold, int align)
        {
            sel.ParagraphFormat.Alignment = align;
            sel.Font.Size = size;
            sel.Font.Bold = bold ? 1 : 0;
            sel.TypeText(text);
            sel.TypeParagraph();
        }

        private void FinishExport(bool saved, string errorMessage, string path, string targetName)
        {
            if (errorMessage != null)
            {
                MessageBox.Show($"Ошибка экспорта в {targetName}: " + errorMessage, "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
            else if (saved)
            {
                if (MessageBox.Show("Файл сохранён. Открыть его?", "Экспорт", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
                {
                    Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
                }
            }
        }
    }
}