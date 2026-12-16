using ClosedXML.Excel;
using CoffeeShop.Business.ViewModels;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace CoffeeShop.Business.Services;

public static class StatisticsReportExporter
{
    public const string ExcelContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
    public const string PdfContentType = "application/pdf";

    public static byte[] ExportExcel(CrmStatisticsViewModel model)
    {
        using var workbook = new XLWorkbook();
        var tables = CreateTables(model);

        foreach (var table in tables)
        {
            var sheetName = table.Name.Length > 28 ? table.Name.Substring(0, 28) : table.Name;
            var worksheet = workbook.Worksheets.Add(sheetName);
            worksheet.ShowGridLines = true;

            var colCount = Math.Max(table.Headers.Count, 4);

            // 1. Header công ty chuẩn báo cáo tài chính doanh nghiệp
            worksheet.Cell(1, 1).Value = "CÔNG TY CỔ PHẦN CÀ PHÊ KATINAT (KATINAT SAIGON KAFÉ)";
            worksheet.Cell(1, 1).Style.Font.Bold = true;
            worksheet.Cell(1, 1).Style.Font.FontSize = 11;
            worksheet.Cell(1, 1).Style.Font.FontColor = XLColor.FromHtml("#6F4E37");

            worksheet.Cell(2, 1).Value = "Địa chỉ: 91 Đồng Khởi, P. Bến Nghé, Quận 1, TP. Hồ Chí Minh · MST: 0316278899";
            worksheet.Cell(2, 1).Style.Font.FontSize = 9;
            worksheet.Cell(2, 1).Style.Font.Italic = true;

            worksheet.Cell(3, 1).Value = "Hotline: 1900 636 586 · Website: www.katinat.vn";
            worksheet.Cell(3, 1).Style.Font.FontSize = 9;
            worksheet.Cell(3, 1).Style.Font.Italic = true;

            // 2. Tiêu đề báo cáo
            worksheet.Range(5, 1, 5, colCount).Merge();
            worksheet.Cell(5, 1).Value = table.Title.ToUpper();
            worksheet.Cell(5, 1).Style.Font.Bold = true;
            worksheet.Cell(5, 1).Style.Font.FontSize = 14;
            worksheet.Cell(5, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            worksheet.Cell(5, 1).Style.Font.FontColor = XLColor.FromHtml("#28251F");

            worksheet.Range(6, 1, 6, colCount).Merge();
            worksheet.Cell(6, 1).Value = $"Kỳ báo cáo: {GetFilterDescription(model)}";
            worksheet.Cell(6, 1).Style.Font.Italic = true;
            worksheet.Cell(6, 1).Style.Font.FontSize = 10;
            worksheet.Cell(6, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            worksheet.Range(7, 1, 7, colCount).Merge();
            worksheet.Cell(7, 1).Value = $"Mã báo cáo: {model.ReportCode} | Người lập: {model.ReportGeneratedBy} | Thời điểm xuất: {model.ReportGeneratedAt:dd/MM/yyyy HH:mm}";
            worksheet.Cell(7, 1).Style.Font.FontSize = 9;
            worksheet.Cell(7, 1).Style.Font.FontColor = XLColor.FromHtml("#555555");
            worksheet.Cell(7, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            worksheet.Range(8, 1, 8, colCount).Merge();
            worksheet.Cell(8, 1).Value = "Đơn vị tính: Đồng Việt Nam (VNĐ)";
            worksheet.Cell(8, 1).Style.Font.Italic = true;
            worksheet.Cell(8, 1).Style.Font.FontSize = 9;
            worksheet.Cell(8, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;

            // 3. Tiêu đề bảng (Header)
            const int startHeaderRow = 10;
            for (var column = 0; column < table.Headers.Count; column++)
            {
                var cell = worksheet.Cell(startHeaderRow, column + 1);
                cell.Value = table.Headers[column];
                cell.Style.Font.Bold = true;
                cell.Style.Font.FontSize = 10;
                cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#6F4E37");
                cell.Style.Font.FontColor = XLColor.White;
                cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                cell.Style.Border.OutsideBorderColor = XLColor.FromHtml("#555555");
            }
            worksheet.Row(startHeaderRow).Height = 24;

            // 4. Dữ liệu bảng
            var currentRow = startHeaderRow + 1;
            for (var row = 0; row < table.Rows.Count; row++)
            {
                var isTotalRow = false;
                var firstColValue = table.Rows[row].Length > 0 ? table.Rows[row][0]?.ToString() ?? "" : "";
                if (firstColValue.StartsWith("Tổng", StringComparison.OrdinalIgnoreCase) ||
                    firstColValue.StartsWith("TỔNG", StringComparison.OrdinalIgnoreCase))
                {
                    isTotalRow = true;
                }

                for (var column = 0; column < table.Rows[row].Length; column++)
                {
                    var cell = worksheet.Cell(currentRow, column + 1);
                    var val = table.Rows[row][column];

                    if (val is decimal decVal)
                    {
                        cell.Value = decVal;
                        cell.Style.NumberFormat.Format = table.IsCurrencyValues ? "#,##0 \"đ\"" : "#,##0";
                        cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
                    }
                    else if (val is double dblVal)
                    {
                        cell.Value = dblVal;
                        cell.Style.NumberFormat.Format = "#,##0.0";
                        cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
                    }
                    else if (val is int intVal)
                    {
                        cell.Value = intVal;
                        cell.Style.NumberFormat.Format = "#,##0";
                        cell.Style.Alignment.Horizontal = (table.Headers[column].Contains("STT") || table.Headers[column].Contains("Mã"))
                            ? XLAlignmentHorizontalValues.Center
                            : XLAlignmentHorizontalValues.Right;
                    }
                    else
                    {
                        cell.Value = XLCellValue.FromObject(val);
                        if (table.Headers[column].Contains("Ngày") || table.Headers[column].Contains("SĐT") || table.Headers[column].Contains("Trạng thái") || table.Headers[column].Contains("PTTT"))
                            cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    }

                    cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                    cell.Style.Border.OutsideBorderColor = XLColor.FromHtml("#CCCCCC");

                    if (isTotalRow)
                    {
                        cell.Style.Font.Bold = true;
                        cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#F5EEE8");
                        cell.Style.Border.TopBorder = XLBorderStyleValues.Thin;
                        cell.Style.Border.BottomBorder = XLBorderStyleValues.Double;
                    }
                }
                worksheet.Row(currentRow).Height = 20;
                currentRow++;
            }

            // 5. Phần Chữ ký xác nhận chuẩn văn bản kế toán
            var sigDateRow = currentRow + 2;
            worksheet.Cell(sigDateRow, colCount - 1).Value = $"TP. Hồ Chí Minh, ngày {DateTime.Now:dd} tháng {DateTime.Now:MM} năm {DateTime.Now:yyyy}";
            worksheet.Cell(sigDateRow, colCount - 1).Style.Font.Italic = true;
            worksheet.Cell(sigDateRow, colCount - 1).Style.Font.FontSize = 9;
            worksheet.Cell(sigDateRow, colCount - 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            var sigTitleRow = sigDateRow + 2;
            var col1 = 1;
            var col2 = Math.Max(2, colCount / 2);
            var col3 = colCount;

            worksheet.Cell(sigTitleRow, col1).Value = "NGƯỜI LẬP BIỂU";
            worksheet.Cell(sigTitleRow, col1).Style.Font.Bold = true;
            worksheet.Cell(sigTitleRow, col1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            worksheet.Cell(sigTitleRow, col2).Value = "KẾ TOÁN TRƯỞNG";
            worksheet.Cell(sigTitleRow, col2).Style.Font.Bold = true;
            worksheet.Cell(sigTitleRow, col2).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            worksheet.Cell(sigTitleRow, col3).Value = "GIÁM ĐỐC ĐIỀU HÀNH";
            worksheet.Cell(sigTitleRow, col3).Style.Font.Bold = true;
            worksheet.Cell(sigTitleRow, col3).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            worksheet.Cell(sigTitleRow + 1, col1).Value = "(Ký, ghi rõ họ tên)";
            worksheet.Cell(sigTitleRow + 1, col1).Style.Font.Italic = true;
            worksheet.Cell(sigTitleRow + 1, col1).Style.Font.FontSize = 8;
            worksheet.Cell(sigTitleRow + 1, col1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            worksheet.Cell(sigTitleRow + 1, col2).Value = "(Ký, ghi rõ họ tên)";
            worksheet.Cell(sigTitleRow + 1, col2).Style.Font.Italic = true;
            worksheet.Cell(sigTitleRow + 1, col2).Style.Font.FontSize = 8;
            worksheet.Cell(sigTitleRow + 1, col2).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            worksheet.Cell(sigTitleRow + 1, col3).Value = "(Ký, đóng dấu)";
            worksheet.Cell(sigTitleRow + 1, col3).Style.Font.Italic = true;
            worksheet.Cell(sigTitleRow + 1, col3).Style.Font.FontSize = 8;
            worksheet.Cell(sigTitleRow + 1, col3).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            worksheet.Cell(sigTitleRow + 5, col1).Value = model.ReportGeneratedBy;
            worksheet.Cell(sigTitleRow + 5, col1).Style.Font.Bold = true;
            worksheet.Cell(sigTitleRow + 5, col1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            worksheet.Cell(sigTitleRow + 5, col2).Value = "................................";
            worksheet.Cell(sigTitleRow + 5, col2).Style.Font.FontColor = XLColor.FromHtml("#888888");
            worksheet.Cell(sigTitleRow + 5, col2).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            worksheet.Cell(sigTitleRow + 5, col3).Value = "................................";
            worksheet.Cell(sigTitleRow + 5, col3).Style.Font.FontColor = XLColor.FromHtml("#888888");
            worksheet.Cell(sigTitleRow + 5, col3).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            worksheet.Columns().AdjustToContents();
        }

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    public static byte[] ExportPdf(CrmStatisticsViewModel model)
    {
        QuestPDF.Settings.License = LicenseType.Community;
        var tables = CreateTables(model);

        return Document.Create(document =>
        {
            document.Page(page =>
            {
                page.Size(model.Tab == "finance" && model.FinancePeriod == "month"
                    ? PageSizes.A3.Landscape()
                    : PageSizes.A4.Landscape());
                page.Margin(28);
                page.DefaultTextStyle(style => style.FontSize(8));

                page.Header().Column(header =>
                {
                    header.Item().Row(row =>
                    {
                        row.RelativeItem().Column(col =>
                        {
                            col.Item().Text("KATINAT SAIGON KAFÉ").Bold().FontSize(13).FontColor("#6F4E37");
                            col.Item().Text("CÔNG TY CỔ PHẦN CÀ PHÊ KATINAT · MST: 0316278899").FontSize(7.5f).FontColor("#666666");
                            col.Item().Text("Địa chỉ: 91 Đồng Khởi, P. Bến Nghé, Quận 1, TP.HCM · Hotline: 1900 636 586").FontSize(7.5f).FontColor("#666666");
                        });
                        row.ConstantItem(180).AlignRight().Column(col =>
                        {
                            col.Item().Text($"Mã báo cáo: {model.ReportCode}").Bold().FontSize(8.5f);
                            col.Item().Text($"Thời điểm xuất: {model.ReportGeneratedAt:dd/MM/yyyy HH:mm}").FontSize(7.5f);
                            col.Item().Text($"Người lập: {model.ReportGeneratedBy}").FontSize(7.5f);
                        });
                    });
                    header.Item().PaddingTop(5).LineHorizontal(1).LineColor("#6F4E37");
                    header.Item().PaddingTop(5).AlignCenter().Text(GetReportTitle(model).ToUpper()).Bold().FontSize(12).FontColor("#28251F");
                    header.Item().AlignCenter().Text(GetFilterDescription(model)).FontSize(8.5f).FontColor("#555555");
                });

                page.Content().PaddingTop(12).Column(content =>
                {
                    content.Spacing(14);
                    foreach (var table in tables)
                    {
                        content.Item().Column(section =>
                        {
                            section.Item().PaddingBottom(5).Text(table.Title).SemiBold().FontSize(10.5f);
                            section.Item().Table(pdfTable =>
                            {
                                pdfTable.ColumnsDefinition(columns =>
                                {
                                    foreach (var _ in table.Headers)
                                        columns.RelativeColumn();
                                });

                                pdfTable.Header(headerRow =>
                                {
                                    foreach (var title in table.Headers)
                                    {
                                        headerRow.Cell()
                                            .Background("#F5EEE8")
                                            .Padding(4)
                                            .Text(title)
                                            .SemiBold();
                                    }
                                });

                                foreach (var row in table.Rows)
                                {
                                    foreach (var value in row)
                                    {
                                        pdfTable.Cell()
                                            .BorderBottom(0.5f)
                                            .BorderColor("#E5DED7")
                                            .Padding(4)
                                            .Text(FormatCell(value, table.IsCurrencyValues));
                                    }
                                }
                            });
                        });
                    }

                    // Chữ ký xác nhận cuối trang
                    content.Item().PaddingTop(20).Row(row =>
                    {
                        row.RelativeItem().AlignCenter().Column(col =>
                        {
                            col.Item().Text("Người lập biểu").SemiBold().FontSize(9);
                            col.Item().PaddingTop(2).Text("(Ký, ghi rõ họ tên)").FontSize(7).FontColor("#777777");
                            col.Item().PaddingTop(30).Text(model.ReportGeneratedBy).FontSize(8);
                        });
                        row.RelativeItem().AlignCenter().Column(col =>
                        {
                            col.Item().Text("Kế toán trưởng").SemiBold().FontSize(9);
                            col.Item().PaddingTop(2).Text("(Ký, ghi rõ họ tên)").FontSize(7).FontColor("#777777");
                            col.Item().PaddingTop(30).Text("................................").FontSize(8).FontColor("#999999");
                        });
                        row.RelativeItem().AlignCenter().Column(col =>
                        {
                            col.Item().Text("Giám đốc phê duyệt").SemiBold().FontSize(9);
                            col.Item().PaddingTop(2).Text("(Ký, đóng dấu)").FontSize(7).FontColor("#777777");
                            col.Item().PaddingTop(30).Text("................................").FontSize(8).FontColor("#999999");
                        });
                    });
                });

                page.Footer()
                    .AlignCenter()
                    .Text(text =>
                    {
                        text.Span("Trang ");
                        text.CurrentPageNumber();
                        text.Span(" / ");
                        text.TotalPages();
                    });
            });
        }).GeneratePdf();
    }

    public static string GetFileName(CrmStatisticsViewModel model, string extension)
    {
        var period = model.Tab == "finance"
            ? model.Period == "custom"
                ? $"{model.FromDate:yyyyMMdd}-{model.ToDate:yyyyMMdd}"
                : $"{model.FinanceYear}-{model.FinancePeriod}"
            : $"{model.FromDate:yyyyMMdd}-{model.ToDate:yyyyMMdd}";
        var section = model.Tab == "finance" ? $"-{model.FinanceSection}" : string.Empty;
        return $"thong-ke-{model.Tab}{section}-{period}.{extension}";
    }

    public static List<ReportTable> CreateTables(CrmStatisticsViewModel model) => model.Tab switch
    {
        "finance" => CreateFinanceTables(model),
        "satisfaction" => CreateSatisfactionTables(model),
        "surveys" => CreateSurveyTables(model),
        _ => CreateCustomerTables(model)
    };

    private static List<ReportTable> CreateFinanceTables(CrmStatisticsViewModel model)
    {
        var periods = model.FinancialPeriods;
        var financeHeaders = new[] { "Chỉ tiêu" }
            .Concat(periods.Select(period => period.Label))
            .Append(model.FinanceTotalLabel)
            .ToArray();
        var financeRows = new[]
        {
            new object?[] { "Doanh thu" }
                .Concat(periods.Select(period => (object?)period.Revenue))
                .Append((object?)periods.Sum(period => period.Revenue))
                .ToArray(),
            new object?[] { "Chi phí nhập hàng" }
                .Concat(periods.Select(period => (object?)period.Purchases))
                .Append((object?)periods.Sum(period => period.Purchases))
                .ToArray(),
            new object?[] { "Chênh lệch thu - chi" }
                .Concat(periods.Select(period => (object?)period.Difference))
                .Append((object?)periods.Sum(period => period.Difference))
                .ToArray()
        };
        var staffHeaders = new[] { "Nhân viên" }
            .Concat(model.StaffReportYears.Select(year => year == 0 ? "Khoảng ngày" : year.ToString()))
            .Append("Số đơn")
            .Append("Tổng doanh thu")
            .ToArray();
        var assignedStaff = model.StaffRevenue.Where(staff => staff.Name != "Chưa gán").ToList();
        var staffRows = assignedStaff.Select(staff =>
            new object?[] { staff.Name }
                .Concat(model.StaffReportYears.Select(year => (object?)staff.RevenueByYear.GetValueOrDefault(year)))
            .Append(staff.TotalOrders)
                .Append(staff.Total)
                .ToArray()).ToList();
        staffRows.Add(new object?[] { "Tổng nhân viên" }
            .Concat(model.StaffReportYears.Select(year =>
                (object?)assignedStaff.Sum(staff => staff.RevenueByYear.GetValueOrDefault(year))))
            .Append(assignedStaff.Sum(staff => staff.TotalOrders))
            .Append(assignedStaff.Sum(staff => staff.Total))
            .ToArray());
        var unassignedStaff = model.StaffRevenue.FirstOrDefault(staff => staff.Name == "Chưa gán");
        if (unassignedStaff != null)
        {
            staffRows.Add(new object?[] { "Chưa gán nhân viên" }
                .Concat(model.StaffReportYears.Select(year => (object?)unassignedStaff.RevenueByYear.GetValueOrDefault(year)))
                .Append(unassignedStaff.TotalOrders)
                .Append(unassignedStaff.Total)
                .ToArray());
        }

        var productPivot = StatisticsTableBuilder.Pivot(
            model.StatisticsRows,
            model.StatisticsRows.Select(row => row.Column).Distinct());
        var productHeaders = new[] { "Sản phẩm" }
            .Concat(productPivot.Columns)
            .Append("Tổng")
            .ToArray();
        var productRows = productPivot.Rows.Select(product =>
            new object?[] { product.Key }
                .Concat(productPivot.Columns.Select(column => (object?)product.Value.GetValueOrDefault(column)))
                .Append((object?)product.Value.Values.Sum())
                .ToArray()).ToList();
        if (productRows.Count > 0)
        {
            productRows.Add(new object?[] { "Tổng sản phẩm" }
                .Concat(productPivot.Columns.Select(column =>
                    (object?)productPivot.Rows.Values.Sum(row => row.GetValueOrDefault(column))))
                .Append((object?)productPivot.Rows.Values.Sum(row => row.Values.Sum()))
                .ToArray());
        }

        var tables = new List<ReportTable>
        {
            new("Thống kê thu chi tổng tiền hóa đơn theo tháng", financeHeaders, financeRows),
            new("Thống kê theo nhân viên", staffHeaders, staffRows),
            new("Tổng tiền hóa đơn theo sản phẩm và quý", productHeaders, productRows, model.ProductValueMode != "quantity")
        };

        var invoiceHeaders = new[] { "Mã HĐ", "Ngày lập", "Tháng / Quý", "Khách hàng", "Nhân viên", "Tổng tiền", "Trạng thái" };
        var invoiceRows = model.InvoicesInRange.Select(inv => new object?[]
        {
            inv.MaHD,
            inv.NgayTao.ToString("dd/MM/yyyy HH:mm"),
            $"T{inv.NgayTao.Month} / Q{((inv.NgayTao.Month - 1) / 3) + 1}",
            inv.CustomerName,
            inv.StaffName,
            inv.TongTien,
            inv.TrangThai
        }).ToList();
        if (invoiceRows.Count == 0)
            invoiceRows.Add(new object?[] { "Không có hóa đơn phù hợp", "", "", "", "", 0m, "" });
        invoiceRows.Add(new object?[]
        {
            "TỔNG CỘNG",
            $"{model.RangeInvoiceCount} hóa đơn",
            $"{model.InvoiceFromDate:dd/MM/yyyy} – {model.InvoiceToDate:dd/MM/yyyy}",
            "",
            "",
            model.RangeTotalRevenue,
            ""
        });
        tables.Add(new("Thống kê theo hóa đơn", invoiceHeaders, invoiceRows));

        var sectionTables = new Dictionary<string, ReportTable>(StringComparer.Ordinal)
        {
            ["profit"] = tables[0],
            ["staff"] = tables[1],
            ["product"] = tables[2],
            ["invoice"] = tables[3]
        };
        IEnumerable<string> requestedSections = model.SelectedReportSections.Count == 0
            ? new[] { "profit", "product", "staff", "invoice" }
            : model.SelectedReportSections;
        return requestedSections
            .Where(sectionTables.ContainsKey)
            .Select(section => sectionTables[section])
            .ToList();
    }

    private static List<ReportTable> CreateCustomerTables(CrmStatisticsViewModel model) =>
    [
        new("Tổng quan", ["Chỉ tiêu", "Giá trị"],
        [
            ["Tổng khách hàng", model.TotalCustomers],
            ["Khách hàng mới trong kỳ", model.NewCustomers],
            ["Từ ngày", model.FromDate.ToString("dd/MM/yyyy")],
            ["Đến ngày", model.ToDate.ToString("dd/MM/yyyy")]
        ]),
        new("Hạng thành viên", ["Hạng", "Số khách", "Tỷ lệ (%)"],
            model.LoyaltyTiers.Select(item => new object?[] { item.Label, item.Count, item.Percentage }).ToList()),
        new("Độ tuổi", ["Nhóm tuổi", "Số khách", "Tỷ lệ (%)"],
            model.AgeGroups.Select(item => new object?[] { item.Label, item.Count, item.Percentage }).ToList()),
        new("Sở thích", ["Danh mục", "Số khách", "Tỷ lệ (%)"],
            model.Interests.Select(item => new object?[] { item.Label, item.Count, item.Percentage }).ToList())
    ];

    private static List<ReportTable> CreateSatisfactionTables(CrmStatisticsViewModel model) =>
    [
        new("Tổng quan", ["Chỉ tiêu", "Giá trị"],
        [
            ["Điểm hài lòng trung bình", model.AverageSatisfaction],
            ["Tổng đánh giá", model.TotalFeedbackCount],
            ["Đánh giá có chấm điểm", model.RatedFeedbackCount],
            ["Khách đã phản hồi", model.RespondedCustomerCount],
            ["Tổng khách hàng", model.TotalCustomers],
            ["Từ ngày", model.FromDate.ToString("dd/MM/yyyy")],
            ["Đến ngày", model.ToDate.ToString("dd/MM/yyyy")]
        ]),
        new("Phân bố đánh giá", ["Số sao", "Số lượt", "Tỷ lệ (%)"],
            model.Ratings.Select(item => new object?[] { item.Rating, item.Count, item.Percentage }).ToList()),
        new("Xu hướng theo tháng", ["Tháng", "Số lượt", "Điểm trung bình"],
            model.MonthlyRatings.Select(item => new object?[] { item.Month, item.Count, item.Average }).ToList()),
        new("Sản phẩm được đánh giá cao", ["Sản phẩm", "Số lượt", "Điểm trung bình"],
            model.TopProducts.Select(item => new object?[] { item.Name, item.Count, item.Average }).ToList()),
        new("Sản phẩm cần cải thiện", ["Sản phẩm", "Số lượt", "Điểm trung bình"],
            model.LowestProducts.Select(item => new object?[] { item.Name, item.Count, item.Average }).ToList())
    ];

    private static List<ReportTable> CreateSurveyTables(CrmStatisticsViewModel model) =>
    [
        new("Đợt khảo sát", ["Tên khảo sát", "Đối tượng (khách)", "Lượt trả lời", "Tỷ lệ tham gia (%)"],
            model.Surveys.Select(item => new object?[]
            {
                item.Title,
                item.TargetCount,
                item.ResponseCount,
                item.Percentage
            }).ToList())
    ];

    private static string GetFilterDescription(CrmStatisticsViewModel model)
    {
        if (model.Tab == "finance" && model.Period == "custom")
            return $"Báo cáo doanh thu từ {model.FromDate:dd/MM/yyyy} đến {model.ToDate:dd/MM/yyyy}";

        if (model.Tab == "finance")
        {
            var period = model.FinancePeriod switch
            {
                "month" => $"tháng {model.InvoiceMonth} năm {model.FinanceYear}",
                "quarter" => model.InvoiceQuarter == 0
                    ? $"tất cả các quý năm {model.FinanceYear}"
                    : $"quý {model.InvoiceQuarter} năm {model.FinanceYear}",
                "year" => $"năm {model.FinanceYear}",
                _ => $"từ {model.FromDate:dd/MM/yyyy} đến {model.ToDate:dd/MM/yyyy}"
            };
            return model.FinanceSection == "invoices"
                ? $"Hóa đơn {period}; trạng thái: {model.InvoiceStatus switch
                {
                    "completed" => "Hoàn thành",
                    "cancelled" => "Đã hủy",
                    _ => "Hoàn thành & Đã hủy"
                }}"
                : $"Báo cáo doanh thu {period}";
        }

        return $"Báo cáo {model.FromDate:dd/MM/yyyy} - {model.ToDate:dd/MM/yyyy}";
    }

    private static string GetReportTitle(CrmStatisticsViewModel model) => model.Tab switch
    {
        "finance" when model.SelectedReportSections.Count == 1 && model.SelectedReportSections[0] == "staff" => "Thống kê theo nhân viên",
        "finance" when model.SelectedReportSections.Count == 1 && model.SelectedReportSections[0] == "product" => "Tổng tiền hóa đơn theo sản phẩm và quý",
        "finance" when model.SelectedReportSections.Count == 1 && model.SelectedReportSections[0] == "invoice" => "Thống kê theo hóa đơn",
        "finance" when model.SelectedReportSections.Count == 1 => "Thống kê thu chi tổng tiền hóa đơn theo tháng",
        "finance" => "Thống kê báo cáo tổng hợp",
        "satisfaction" => "Báo cáo mức độ hài lòng",
        "surveys" => "Báo cáo khảo sát",
        _ => "Báo cáo khách hàng"
    };

    private static string FormatCell(object? value, bool isCurrency) => value switch
    {
        null => "—",
        double number => number.ToString("0.##"),
        decimal amount => isCurrency ? $"{amount:N0} đ" : amount.ToString("N0"),
        _ => Convert.ToString(value, System.Globalization.CultureInfo.CurrentCulture) ?? string.Empty
    };

    public sealed record ReportTable(string Name, IReadOnlyList<string> Headers, IReadOnlyList<object?[]> Rows, bool IsCurrencyValues = true)
    {
        public string Title => Name.Replace('-', ' ');
    }
}
