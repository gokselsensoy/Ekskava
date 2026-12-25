using Application.Abstractions.QueryRepositories;
using Application.Abstractions.Services;
using Application.Features.CustomerPayments.DTOs;
using Application.Features.DriverPayments.DTOs;
using Application.Features.Reports.DTOs;
using Application.Features.Reports.Queries.GetCustomerBalances;
using Application.Features.Reports.Queries.GetDriverStatement;
using Application.Features.Reports.Queries.GetMachineReport;
using Application.Features.Reports.Queries.GetMachineStatement;
using Application.Features.Reports.Queries.GetOverview;
using Application.Features.Reports.Queries.GetPayrollSummary;
using Application.Features.Reports.Queries.GetSiteReport;
using Application.Features.Reports.Queries.GetSiteStatement;
using Application.Features.Reports.Services;
using Application.Shared.Security;
using MediatR;
using static Application.Abstractions.Services.ExcelFormat;
using L = Application.Features.Reports.Services.ReportLabels;

namespace Application.Features.Reports.Queries.GetReportExcel
{
    /// <summary>Ekrandaki raporların aynı sorgularını kullanır; dosyadaki rakamlar ekranla aynıdır.</summary>
    public class GetReportExcelQueryHandler : IRequestHandler<GetReportExcelQuery, ReportFile>
    {
        private readonly ISender _sender;
        private readonly IReportQueryRepository _repository;
        private readonly IExcelRenderer _renderer;
        private readonly ICurrentUserService _currentUser;

        public GetReportExcelQueryHandler(ISender sender, IReportQueryRepository repository, IExcelRenderer renderer, ICurrentUserService currentUser)
        {
            _sender = sender;
            _repository = repository;
            _renderer = renderer;
            _currentUser = currentUser;
        }

        public async Task<ReportFile> Handle(GetReportExcelQuery r, CancellationToken ct)
        {
            _currentUser.EnsureManager();
            var (name, sheets) = r.Kind switch
            {
                ReportExcelKind.Overview => await OverviewAsync(r, ct),
                ReportExcelKind.Payroll => await PayrollAsync(r, ct),
                ReportExcelKind.Driver => await DriverAsync(r, ct),
                ReportExcelKind.Machines => await MachinesAsync(r, ct),
                ReportExcelKind.Machine => await MachineAsync(r, ct),
                ReportExcelKind.Sites => await SitesAsync(r, ct),
                ReportExcelKind.Statement => await StatementAsync(r, ct),
                _ => await CustomersAsync(r, ct)
            };
            return new ReportFile($"{Slug(name)}_{r.From:yyyy-MM-dd}_{r.To:yyyy-MM-dd}.xlsx", _renderer.Render(sheets));
        }

        // --- Raporlar ---

        private async Task<(string, List<ExcelSheet>)> OverviewAsync(GetReportExcelQuery r, CancellationToken ct)
        {
            var o = await _sender.Send(new GetOverviewQuery { From = r.From, To = r.To }, ct);
            var payroll = await _sender.Send(new GetPayrollSummaryQuery { From = r.From, To = r.To }, ct);
            var balances = await _sender.Send(new GetCustomerBalancesQuery { From = r.From, To = r.To }, ct);
            var info = Info(r);

            var costs = new List<ExcelSummaryLine>
            {
                new("Operatör: puantaj kazançları", o.DriverWork), new("Operatör: aylık maaşlar", o.DriverSalary),
                new("Operatör: prim", o.DriverBonus), new("Operatör: kesinti (-)", -o.DriverDeduction),
                new("Yakıt", o.FuelAmount, Note: $"{o.FuelLiters:0.##} litre")
            };
            costs.AddRange(o.ExpensesByCategory.Select(x => new ExcelSummaryLine("Masraf: " + L.Category(x.Key), x.Amount, Note: x.Count + " kayıt")));
            costs.Add(new("Makine bakımı", o.MaintenanceCost));
            costs.Add(new("Kiralık makine bedeli", o.RentalCost, Note: "çalışılan saat × kira"));
            costs.Add(new("TOPLAM GİDER", o.TotalCost, Strong: true));

            var summary = new ExcelSheet("Genel özet", "Şirket genel özeti", info,
            [
                new ExcelSummary("Ciro (yapılan işin müşteri tutarı)",
                [
                    new("Saatlik işler", o.HourlyBilling), new("Sefer işleri", o.TripBilling), new("m³ işleri", o.VolumeBilling), new("kg işleri", o.WeightBilling),
                    new("TOPLAM CİRO", o.Billing, Strong: true, Note: $"{o.WorkLogCount} puantaj")
                ]),
                new ExcelSummary("Giderler", costs),
                new ExcelSummary("Kâr", [new("NET KÂR (ciro - gider)", o.NetProfit, Strong: true)]),
                new ExcelSummary("Kasa: gerçekten giren ve çıkan para",
                [
                    new("Müşterilerden alınan ödeme", o.CustomerReceived - o.CustomerAdvance), new("Müşterilerden alınan peşinat", o.CustomerAdvance),
                    new("Operatörlere ödenen", -o.DriverPaid), new("Şirketin ödediği yakıt", -o.CompanyPaidFuel),
                    new("Şirketin ödediği masraf", -o.CompanyPaidExpense), new("Bakım", -o.MaintenanceCost), new("KASA FARKI", o.NetCash, Strong: true)
                ]),
                new ExcelSummary("Dönem sonunda alacak / borç",
                [
                    new("Müşterilerden alınacak", o.CustomerReceivable, Strong: true), new("Müşterilerin içerideki peşinatı", o.CustomerPrepaid, Note: "henüz işi yapılmamış para"),
                    new("Operatörlere ödenecek", o.DriverOwed, Strong: true)
                ]),
                new ExcelSummary("Kontrol edilmesi gerekenler",
                [
                    new("Müşteri fiyatı girilmemiş puantaj", o.UnpricedWorkLogs, Integer, Note: "ciroya 0 TL olarak girer"),
                    new("Müşterisi belli olmayan puantaj", o.WorkLogsWithoutCustomer, Integer), new("Onay bekleyen puantaj", o.PendingWorkLogs, Integer)
                ])
            ]);

            var fuel = await _repository.GetFuelLinesAsync(r.From, r.To, null, ct);
            var expenses = await _repository.GetExpenseLinesAsync(r.From, r.To, ct);
            var maintenance = await _repository.GetMaintenanceLinesAsync(r.From, r.To, null, ct);
            return ("Genel Özet",
            [
                summary,
                new("Müşteriler", "Müşteri alacakları", info, [BalanceTable(balances)]),
                new("Operatörler", "Operatör hesapları", info, [PayrollTable(payroll)]),
                new("Puantajlar", "Puantaj dökümü", info, [WorkTable(await LinesAsync(r, ct))]),
                new("Yakıt", "Yakıt alımları", info, [FuelTable(fuel)]),
                new("Masraflar", "Masraflar", info, [ExpenseTable(expenses)]),
                new("Bakım", "Makine bakımları", info, [MaintenanceTable(maintenance)]),
                new("Müşteri ödemeleri", "Müşterilerden alınan ödemeler", info, [CustomerPaymentTable(await _repository.GetCustomerPaymentLinesAsync(r.From, r.To, null, null, ct))]),
                new("Operatör ödemeleri", "Operatörlere yapılan ödemeler", info, [DriverPaymentTable(await _repository.GetPaymentLinesAsync(null, r.From, r.To, ct))])
            ]);
        }

        private async Task<(string, List<ExcelSheet>)> PayrollAsync(GetReportExcelQuery r, CancellationToken ct)
        {
            var p = await _sender.Send(new GetPayrollSummaryQuery { From = r.From, To = r.To }, ct);
            var payments = await _repository.GetPaymentLinesAsync(null, r.From, r.To, ct);
            var info = Info(r);
            var lines = await LinesAsync(r, ct);
            var names = new SheetNames("Özet", "Puantajlar", "Ödemeler");
            var sheets = new List<ExcelSheet> { new("Özet", "Tüm operatörler: hakediş ve ödeme özeti", info, [PayrollTable(p), BalanceSummary(p.Total, "Genel toplam")]) };
            // Her operatöre, tek operatör dosyasındakiyle aynı döküm kendi sayfasında verilir.
            foreach (var d in p.Drivers)
            {
                var s = await _sender.Send(new GetDriverStatementQuery { From = r.From, To = r.To, DriverId = d.DriverId }, ct);
                if (s.Lines.Count == 0 && s.Reimbursements.Count == 0 && s.Payments.Count == 0 && s.Balance.OpeningBalance == 0 && s.Balance.ClosingBalance == 0) continue;
                sheets.Add(DriverSheet(names.Take(d.DriverName), r, s, lines.Where(x => x.DriverId == d.DriverId).ToList()));
            }
            sheets.Add(new("Puantajlar", "Operatör puantajları", info, [DriverWorkTable(lines.OrderBy(x => x.DriverName).ThenBy(x => x.Date).ToList(), withDriver: true)]));
            sheets.Add(new("Ödemeler", "Bu tarihler içinde yapılan ödemeler", info, [DriverPaymentTable(payments)]));
            return ("Operatör Hakedişleri", sheets);
        }

        private async Task<(string, List<ExcelSheet>)> DriverAsync(GetReportExcelQuery r, CancellationToken ct)
        {
            var s = await _sender.Send(new GetDriverStatementQuery { From = r.From, To = r.To, DriverId = r.DriverId }, ct);
            return (s.Balance.DriverName, [DriverSheet("Hesap", r, s, await LinesAsync(r, ct))]);
        }

        private static ExcelSheet DriverSheet(string sheetName, GetReportExcelQuery r, DriverStatementDto s, IReadOnlyList<WorkLineDto> lines)
        {
            var reimbursements = new ExcelTable("Cebinden ödedikleri (iade edilecek)",
                [new("Tarih", 12, Date), new("Tür", 24), new("Açıklama", 24), new("Tutar", 14, Money, true)],
                s.Reimbursements.Select(x => new object?[] { x.Date, x.Kind, x.Description, x.Amount }).ToList());
            return new(sheetName, $"{s.Balance.DriverName} - hesap dökümü", Info(r),
            [
                DriverWorkTable(lines, withDriver: false), reimbursements,
                DriverPaymentTable(s.Payments, "Bu tarihler içinde yapılan ödemeler", withDriver: false), BalanceSummary(s.Balance, "Genel toplam")
            ]);
        }

        private async Task<(string, List<ExcelSheet>)> MachinesAsync(GetReportExcelQuery r, CancellationToken ct)
        {
            var m = await _sender.Send(new GetMachineReportQuery { From = r.From, To = r.To }, ct);
            var info = Info(r);
            var lines = (await LinesAsync(r, ct)).OrderBy(x => x.MachineName).ThenBy(x => x.Date).ToList();
            return ("Makineler",
            [
                new("Özet", "Makine raporu", info, [MachineTable(m.Machines)]),
                new("Puantajlar", "Makine bazında çalışmalar", info, [WorkTable(lines)]),
                new("Yakıt", "Yakıt alımları", info, [FuelTable((await _repository.GetFuelLinesAsync(r.From, r.To, null, ct)).OrderBy(x => x.MachineName).ThenBy(x => x.Date).ToList())]),
                new("Bakım", "Bakımlar", info, [MaintenanceTable(await _repository.GetMaintenanceLinesAsync(r.From, r.To, null, ct))])
            ]);
        }

        private async Task<(string, List<ExcelSheet>)> MachineAsync(GetReportExcelQuery r, CancellationToken ct)
        {
            var m = await _sender.Send(new GetMachineStatementQuery { From = r.From, To = r.To, MachineId = r.MachineId!.Value }, ct);
            var s = m.Summary;
            var info = Info(r);
            return (s.MachineName,
            [
                new("Özet", s.MachineName, info,
                [
                    new ExcelSummary("Çalışma",
                    [
                        new("Çalışılan gün", s.WorkDays, Integer), new("Çalışma saati", s.WorkedHours, Number), new("Sefer", s.Trips, Integer),
                        new("m³", s.VolumeM3, Number), new("kg", s.WeightKg, Number), new("Yakıt (litre)", s.FuelLiters, Number)
                    ]),
                    new ExcelSummary("Gelir - gider",
                    [
                        new("Müşteri tutarı", s.BillingAmount), new("Operatör ücreti", -s.DriverCost), new("Yakıt", -s.FuelAmount), new("Bakım", -s.MaintenanceCost),
                        new("Masraf", -s.ExpenseAmount), new("Kira", -s.RentalCost), new("KALAN", s.Profit, Strong: true)
                    ])
                ]),
                new("Puantajlar", s.MachineName + " - çalışmalar", info, [WorkTable(m.Lines)]),
                new("Yakıt", s.MachineName + " - yakıt", info, [FuelTable(m.Fuel)]),
                new("Bakım", s.MachineName + " - bakım", info, [MaintenanceTable(m.Maintenance)])
            ]);
        }

        private async Task<(string, List<ExcelSheet>)> SitesAsync(GetReportExcelQuery r, CancellationToken ct)
        {
            var s = await _sender.Send(new GetSiteReportQuery { From = r.From, To = r.To }, ct);
            var table = new ExcelTable(null,
                [
                    new("Şantiye", 26), new("Müşteri", 24), new("Gün", 8, Integer, true), new("Saat", 10, Number, true), new("Sefer", 10, Integer, true), new("m³", 10, Number, true),
                    new("kg", 12, Number, true), new("Saatlik iş tutarı", 16, Money, true), new("Sefer/m³/kg iş tutarı", 18, Money, true), new("Toplam tutar", 16, Money, true),
                    new("Operatör", 14, Money, true), new("Yakıt", 14, Money, true), new("Masraf", 14, Money, true), new("Kalan", 16, Money, true)
                ],
                s.Sites.Select(x => new object?[]
                {
                    x.SiteName, x.CustomerName, x.WorkDays, x.Hours, x.Trips, x.VolumeM3, x.WeightKg, x.HourlyBilling, x.TripBilling, x.TotalBilling, x.DriverCost, x.FuelAmount, x.ExpenseAmount, x.Profit
                }).ToList());
            var info = Info(r);
            var lines = (await LinesAsync(r, ct)).OrderBy(x => x.SiteName).ThenBy(x => x.Date).ToList();
            return ("Şantiyeler", [new("Özet", "Şantiye raporu", info, [table]), new("Puantajlar", "Şantiye bazında çalışmalar", info, [WorkTable(lines)])]);
        }

        /// <summary>Müşteriye verilen dosya: operatör ücreti, maliyet, kâr ve özel tutarın normali yazılmaz.</summary>
        private async Task<(string, List<ExcelSheet>)> StatementAsync(GetReportExcelQuery r, CancellationToken ct)
        {
            var s = await _sender.Send(new GetSiteStatementQuery { From = r.From, To = r.To, CustomerId = r.CustomerId, SiteId = r.SiteId, OnlyApproved = r.OnlyApproved }, ct);
            var single = s.SiteId.HasValue;
            var name = single ? s.SiteName! : s.CustomerName!;
            var info = Info(r);
            if (s.CustomerName is not null) info.Insert(0, "Müşteri: " + s.CustomerName);
            info.Add(single ? "Şantiye: " + s.SiteName : "Tüm şantiyeler");

            var columns = new List<ExcelColumn>
            {
                new("Tarih", 12, Date), new("Şantiye", 24), new("Makine", 24), new("Operatör", 20), new("Başlangıç", 10), new("Bitiş", 10), new("Saat", 9, Number, true),
                new("Sefer", 9, Integer, true), new("m³", 10, Number, true), new("kg", 12, Number, true), new("Birim", 9), new("Miktar", 10, Number),
                new("Birim fiyat", 14, UnitPrice), new("Tutar", 16, Money, true, Bold: true), new("Özel tutar", 13, Flag), new("O günkü mazot (₺/lt)", 14, UnitPrice)
            };
            var rows = s.Lines.Select(x => new object?[]
            {
                x.Date, x.SiteName, x.MachineName, x.DriverName, Time(x.StartTime), Time(x.EndTime), x.Hours, x.TripCount, x.VolumeM3, x.WeightKg, L.Of(x.BillingUnit), x.Quantity,
                x.BillingHourlyRate, x.BillingAmount, x.IsCustomAmount ? "Özel tutar" : null, x.DieselPrice
            }).ToList();
            if (r.HideDriverNames)
            {
                columns.RemoveAt(3);
                rows = rows.Select(x => x.Where((_, i) => i != 3).ToArray()).ToList();
            }

            var totals = new List<ExcelSummaryLine>
            {
                new("Önceki dönemden devreden", s.OpeningBalance, Note: s.OpeningBalance < 0 ? "müşterinin alacağı" : null), new("Bu dönemde yapılan iş", s.TotalBilling),
                new("Alınan peşinat (-)", -s.AdvanceReceived), new("Alınan ödeme (-)", -s.PaymentReceived),
                new(s.ClosingBalance < 0 ? "KALAN (müşterinin alacağı)" : "KALAN BORÇ", Math.Abs(s.ClosingBalance), Strong: true)
            };
            if (s.UnassignedPayments != 0) totals.Add(new("Şantiye belirtilmeden alınan ödemeler", s.UnassignedPayments, Note: "yukarıdaki hesaba dahil değildir"));

            var blocks = new List<object> { new ExcelTable("Yapılan işler", columns, rows) };
            if (!single)
                blocks.Add(new ExcelTable("Şantiye toplamları", [new("Şantiye", 12), new("Saat", 12, Number, true), new("Sefer", 12, Integer, true), new("m³", 12, Number, true), new("kg", 12, Number, true), new("Tutar", 12, Money, true)],
                    s.SiteTotals.Select(x => new object?[] { x.SiteName, x.Hours, x.Trips, x.VolumeM3, x.WeightKg, x.BillingAmount }).ToList()));
            blocks.Add(CustomerPaymentTable(s.Payments, "Bu tarihler içinde alınan ödemeler", withCustomer: false));
            blocks.Add(new ExcelSummary("Hesap özeti", totals));
            return ("Hakediş " + name, [new("Hakediş", "Hakediş dökümü", info, blocks)]);
        }

        private async Task<(string, List<ExcelSheet>)> CustomersAsync(GetReportExcelQuery r, CancellationToken ct)
        {
            var b = await _sender.Send(new GetCustomerBalancesQuery { From = r.From, To = r.To }, ct);
            var info = Info(r);
            return ("Müşteri Alacakları",
            [
                new("Özet", "Müşteri alacakları", info,
                [
                    BalanceTable(b), new ExcelSummary("Dönem sonu", [new("Müşterilerden alınacak", b.Receivable, Strong: true), new("Müşterilerin içerideki peşinatı", b.Prepaid)])
                ]),
                new("İşler", "Müşteri bazında işler", info, [WorkTable((await LinesAsync(r, ct)).OrderBy(x => x.CustomerName).ThenBy(x => x.SiteName).ThenBy(x => x.Date).ToList())]),
                new("Ödemeler", "Alınan ödemeler", info, [CustomerPaymentTable(await _repository.GetCustomerPaymentLinesAsync(r.From, r.To, null, null, ct))])
            ]);
        }

        // --- Ortak tablolar ---

        private Task<List<WorkLineDto>> LinesAsync(GetReportExcelQuery r, CancellationToken ct) =>
            _repository.GetWorkLinesAsync(new WorkLineFilter { From = r.From, To = r.To, DriverId = r.Kind == ReportExcelKind.Driver ? r.DriverId : null }, ct);

        private static ExcelTable WorkTable(IReadOnlyList<WorkLineDto> lines) => new(null,
            [
                new("Tarih", 12, Date), new("Makine", 24), new("Operatör", 20), new("Müşteri", 22), new("Şantiye", 22), new("Saat", 9, Number, true), new("Sefer", 9, Integer, true),
                new("m³", 10, Number, true), new("kg", 12, Number, true), new("Birim", 9), new("Miktar", 10, Number), new("Birim fiyat", 14, UnitPrice), new("Müşteri tutarı", 16, Money, true), new("Müşteri özel tutar", 24, Flag),
                new("Operatör ücreti", 15, Money, true, Bold: true), new("Operatör özel tutar", 24, Flag), new("Operatöre ödenen", 15, Money, true), new("Operatöre kalan", 15, Money, true), new("Ödeme durumu", 15),
                new("Mazot (₺/lt)", 12, UnitPrice), new("Onay", 14), new("Not", 30)
            ],
            lines.Select(x => new object?[]
            {
                x.Date, x.MachineName, x.DriverName, x.CustomerName, x.SiteName, x.Hours, x.TripCount, x.VolumeM3, x.WeightKg, L.Of(x.BillingUnit), x.Quantity, x.UnitPrice, x.BillingAmount, L.CustomAmount(x.NormalBillingAmount),
                x.Cost, L.CustomAmount(x.NormalCost), x.PaidAmount, x.Cost - x.PaidAmount, L.PaidStatus(x.Cost, x.PaidAmount), x.DieselPrice, L.Of(x.Status), x.Notes
            }).ToList());

        private static ExcelTable DriverWorkTable(IReadOnlyList<WorkLineDto> lines, bool withDriver)
        {
            var columns = new List<ExcelColumn>
            {
                new("Tarih", 12, Date), new("Operatör", 22), new("Makine", 24), new("Şantiye", 24), new("Başlangıç", 14), new("Bitiş", 14), new("Saat", 14, Number, true), new("Fazla mesai", 12, Number, true),
                new("Sefer", 9, Integer, true), new("m³", 10, Number, true), new("kg", 12, Number, true), new("Ücret türü", 16), new("Ücret", 13, Money), new("Kazanç", 14, Money, true, Bold: true), new("Özel tutar", 24, Flag),
                new("Ödenen", 14, Money, true, Bold: true), new("Kalan", 14, Money, true, Bold: true), new("Durum", 15), new("Not", 30)
            };
            var rows = lines.Select(x => new object?[]
            {
                x.Date, x.DriverName, x.MachineName, x.SiteName, Time(x.StartTime), Time(x.EndTime), x.Hours, x.OvertimeHours, x.TripCount, x.VolumeM3, x.WeightKg, L.Of(x.PayType), x.PayRate,
                x.Cost, L.CustomAmount(x.NormalCost), x.PaidAmount, x.Cost - x.PaidAmount, L.PaidStatus(x.Cost, x.PaidAmount), x.Notes
            }).ToList();
            if (!withDriver)
            {
                columns.RemoveAt(1);
                rows = rows.Select(x => x.Where((_, i) => i != 1).ToArray()).ToList();
            }
            return new ExcelTable("Puantajlar", columns, rows);
        }

        private static ExcelTable DriverPaymentTable(IReadOnlyList<DriverPaymentDto> payments, string? title = null, bool withDriver = true)
        {
            var columns = new List<ExcelColumn>
            {
                new("Tarih", 12, Date), new("Operatör", 22), new("Tür", 22), new("Ödeme şekli", 20), new("Tutar", 14, Money, Bold: true), new("Puantaja sayılan", 14, Money), new("Ödenen puantajlar", 40), new("Açıklama", 30)
            };
            // Kesinti ve prim para çıkışı değildir; yanlış toplam çıkmasın diye tür bazında alt toplam özet bölümünde verilir.
            var rows = payments.Select(x => new object?[]
            {
                x.Date, x.DriverName, L.DriverPayment(x.Type), L.Method(x.Method), x.Amount, x.Allocations.Count == 0 ? null : x.Allocations.Sum(a => a.Amount),
                x.Allocations.Count == 0 ? (x.IsSettlementEntry || x.SettlementId is not null ? "Hesap kapatma" : null)
                    : string.Join(", ", x.Allocations.Select(a => $"{a.Date:dd.MM.yyyy} {a.MachineName}".Trim())),
                x.Description
            }).ToList();
            if (!withDriver)
            {
                columns.RemoveAt(1);
                rows = rows.Select(x => x.Where((_, i) => i != 1).ToArray()).ToList();
            }
            return new ExcelTable(title, columns, rows);
        }

        private static ExcelTable PayrollTable(PayrollSummaryDto p) => new(null,
            [
                new("Operatör", 26), new("Çalışma şekli", 14), new("Gün", 8, Integer, true), new("Saat", 10, Number, true), new("Fazla mesai", 10, Number, true), new("Sefer", 9, Integer, true),
                new("Devreden", 14, Money, true), new("Puantaj kazancı", 15, Money, true), new("Aylık maaş", 14, Money, true), new("Cebinden ödediği", 15, Money, true), new("Prim", 12, Money, true),
                new("Avans", 14, Money, true), new("Maaş/hakediş ödemesi", 16, Money, true), new("Masraf iadesi", 14, Money, true), new("Kesinti", 12, Money, true), new("KALAN", 16, Money, true, Bold: true)
            ],
            p.Drivers.Select(d => new object?[]
            {
                d.DriverName, L.Of(d.EmploymentType), d.DaysWorked, d.Hours, d.OvertimeHours, d.Trips, d.OpeningBalance, d.WorkEarnings, d.SalaryAccrual, d.Reimbursable, d.Bonus,
                d.Advance, d.SalaryPaid, d.ReimbursementPaid, d.Deduction, d.ClosingBalance
            }).ToList(), "GENEL TOPLAM");

        private static ExcelSummary BalanceSummary(DriverBalanceDto b, string title) => new(title,
            [
                new("Çalışılan gün", b.DaysWorked, Integer), new("Çalışma saati", b.Hours, Number), new("Önceki dönemden devreden", b.OpeningBalance),
                new("Puantaj kazancı", b.WorkEarnings), new("Aylık maaş", b.SalaryAccrual), new("Cebinden ödediği yakıt/masraf", b.Reimbursable), new("Prim", b.Bonus), new("Kesinti (-)", -b.Deduction),
                new("Bu tarihler içinde verilen avans (-)", -b.Advance), new("Bu tarihler içinde maaş/hakediş ödemesi (-)", -b.SalaryPaid), new("Bu tarihler içinde masraf iadesi (-)", -b.ReimbursementPaid),
                new("BU TARİHLER İÇİNDE TOPLAM ÖDENEN", b.Advance + b.SalaryPaid + b.ReimbursementPaid, Strong: true),
                new(b.ClosingBalance < 0 ? "FAZLA ÖDENEN" : "ÖDENMESİ GEREKEN KALAN", Math.Abs(b.ClosingBalance), Strong: true)
            ]);

        private static ExcelTable BalanceTable(CustomerBalancesDto b) => new(null,
            [
                new("Müşteri", 34), new("Devreden", 16, Money, true), new("Yapılan iş", 16, Money, true), new("Alınan peşinat", 16, Money, true), new("Alınan ödeme", 16, Money, true), new("KALAN", 16, Money, true)
            ],
            b.Customers.Select(x => new object?[] { x.CustomerName, x.OpeningBalance, x.Billed, x.AdvanceReceived, x.PaymentReceived, x.ClosingBalance }).ToList());

        private static ExcelTable CustomerPaymentTable(IReadOnlyList<CustomerPaymentDto> payments, string? title = null, bool withCustomer = true)
        {
            var columns = new List<ExcelColumn> { new("Tarih", 12, Date), new("Müşteri", 26), new("Şantiye", 24), new("Tür", 14), new("Ödeme şekli", 20), new("Tutar", 16, Money, true), new("Açıklama", 30) };
            var rows = payments.Select(x => new object?[] { x.Date, x.CustomerName, x.SiteName ?? "Genel", L.CustomerPayment(x.Type), L.Method(x.Method), x.Amount, x.Description }).ToList();
            if (!withCustomer)
            {
                columns.RemoveAt(1);
                rows = rows.Select(x => x.Where((_, i) => i != 1).ToArray()).ToList();
            }
            return new ExcelTable(title, columns, rows);
        }

        private static ExcelTable MachineTable(IReadOnlyList<MachineReportItemDto> machines) => new(null,
            [
                new("Makine", 26), new("Gün", 8, Integer, true), new("Saat", 10, Number, true), new("Sefer", 9, Integer, true), new("m³", 10, Number, true), new("kg", 12, Number, true),
                new("Yakıt (lt)", 11, Number, true), new("lt/saat", 10, Number), new("Müşteri tutarı", 16, Money, true), new("Operatör", 14, Money, true), new("Yakıt", 14, Money, true),
                new("Bakım", 14, Money, true), new("Masraf", 14, Money, true), new("Kira", 14, Money, true), new("Kalan", 16, Money, true)
            ],
            machines.Select(x => new object?[]
            {
                x.MachineName, x.WorkDays, x.WorkedHours, x.Trips, x.VolumeM3, x.WeightKg, x.FuelLiters, x.LitersPerHour, x.BillingAmount, x.DriverCost, x.FuelAmount, x.MaintenanceCost, x.ExpenseAmount, x.RentalCost, x.Profit
            }).ToList());

        private static ExcelTable FuelTable(IReadOnlyList<FuelLineDto> fuel) => new(null,
            [
                new("Tarih", 12, Date), new("Makine", 24), new("Operatör", 20), new("Şantiye", 22), new("Yakıt", 12), new("Litre", 10, Number, true), new("Litre fiyatı", 13, UnitPrice), new("Tutar", 15, Money, true),
                new("Kim ödedi", 24), new("İstasyon", 22), new("Onay", 14)
            ],
            fuel.Select(x => new object?[] { x.Date, x.MachineName, x.DriverName, x.SiteName, L.Of(x.FuelType), x.Liters, x.UnitPrice, x.Amount, L.Method(x.PaymentMethod), x.Station, L.Of(x.Status) }).ToList());

        private static ExcelTable ExpenseTable(IReadOnlyList<ExpenseLineDto> expenses) => new(null,
            [
                new("Tarih", 12, Date), new("Kategori", 22), new("Operatör", 20), new("Makine", 24), new("Şantiye", 22), new("Tutar", 15, Money, true), new("Kim ödedi", 24), new("Açıklama", 30), new("Onay", 14)
            ],
            expenses.Select(x => new object?[] { x.Date, L.Category(x.Category), x.DriverName, x.MachineName, x.SiteName, x.Amount, L.Method(x.PaymentMethod), x.Description, L.Of(x.Status) }).ToList());

        private static ExcelTable MaintenanceTable(IReadOnlyList<MaintenanceLineDto> rows) => new(null,
            [new("Tarih", 12, Date), new("Makine", 24), new("Bakım", 20), new("Tutar", 15, Money, true), new("Yapan", 22), new("Açıklama", 30)],
            rows.Select(x => new object?[] { x.Date, x.MachineName, L.Maintenance(x.Type), x.Cost, x.PerformedBy, x.Description }).ToList());

        private static List<string> Info(GetReportExcelQuery r) => [$"Dönem: {r.From:dd.MM.yyyy} - {r.To:dd.MM.yyyy}"];
        private static string? Time(TimeOnly? t) => t?.ToString("HH:mm");

        /// <summary>Excel sayfa adları: en çok 31 karakter, bazı işaretler yasak ve dosyada tekrar edemez.</summary>
        private sealed class SheetNames(params string[] reserved)
        {
            private readonly HashSet<string> _used = new(reserved, StringComparer.OrdinalIgnoreCase);

            public string Take(string name)
            {
                var clean = new string(name.Where(c => !char.IsControl(c) && !@"[]:*?/\'".Contains(c)).ToArray()).Trim();
                if (clean.Length == 0 || clean.Equals("History", StringComparison.OrdinalIgnoreCase)) clean = "Operatör";
                for (var i = 1; ; i++)
                {
                    var suffix = i == 1 ? "" : $" ({i})";
                    var candidate = clean[..Math.Min(clean.Length, 31 - suffix.Length)].TrimEnd() + suffix;
                    if (_used.Add(candidate)) return candidate;
                }
            }
        }

        /// <summary>Dosya adı: Türkçe harfler sadeleştirilir, diğer her şey tireye çevrilir.</summary>
        private static string Slug(string name)
        {
            const string from = "çğıöşüÇĞİÖŞÜ", to = "cgiosuCGIOSU";
            var chars = name.Select(c => from.IndexOf(c) is >= 0 and var i ? to[i] : c).Select(c => char.IsAsciiLetterOrDigit(c) ? c : '-').ToArray();
            var slug = string.Join('-', new string(chars).Split('-', StringSplitOptions.RemoveEmptyEntries));
            return slug.Length == 0 ? "Rapor" : slug[..Math.Min(slug.Length, 60)];
        }
    }
}
