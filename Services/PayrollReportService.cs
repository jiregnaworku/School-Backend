using System.Globalization;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Xml.Linq;
using Microsoft.EntityFrameworkCore;
using SchoolBackend.Data;
using SchoolBackend.Dtos;
using SchoolBackend.Models;

namespace SchoolBackend.Services;

public sealed class PayrollReportService : IPayrollReportService
{
    private static readonly XNamespace SpreadsheetNamespace =
        "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private static readonly XNamespace OfficeRelationshipNamespace =
        "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    private static readonly XNamespace PackageRelationshipNamespace =
        "http://schemas.openxmlformats.org/package/2006/relationships";
    private static readonly XNamespace ContentTypeNamespace =
        "http://schemas.openxmlformats.org/package/2006/content-types";

    private readonly AppDbContext _db;
    private readonly IAccountNumberProtector _accountNumberProtector;

    public PayrollReportService(
        AppDbContext db,
        IAccountNumberProtector accountNumberProtector)
    {
        _db = db;
        _accountNumberProtector = accountNumberProtector;
    }

    public async Task<PayrollMonthlyReportResponse?> GetMonthlyReportAsync(
        int runId,
        CancellationToken cancellationToken)
    {
        var run = await GetRunAsync(runId, cancellationToken);
        if (run is null)
            return null;

        return new PayrollMonthlyReportResponse(
            run.Period,
            run.Status,
            run.CreatedAtUtc,
            run.ApprovedAtUtc,
            run.PaidAtUtc,
            run.TaxSettingsEffectiveAtUtc,
            run.PensionSettingsEffectiveAtUtc,
            run.Entries.Count,
            run.Entries.Sum(entry => entry.BaseSalary),
            SumRecorded(run.Entries.Select(entry => entry.GrossPay)),
            SumRecorded(run.Entries.Select(entry => entry.IncomeTax)),
            SumRecorded(run.Entries.Select(entry => entry.EmployeePension)),
            SumRecorded(run.Entries.Select(entry => entry.EmployerPension)),
            run.Entries.Sum(entry => entry.DeductionsAmount),
            run.Entries.Sum(entry =>
                entry.NetPay ?? entry.BaseSalary + entry.OvertimeAmount - entry.DeductionsAmount));
    }

    public async Task<PayrollTaxReportResponse?> GetTaxReportAsync(
        int runId,
        CancellationToken cancellationToken)
    {
        var run = await GetRunAsync(runId, cancellationToken);
        if (run is null)
            return null;

        return new PayrollTaxReportResponse(
            run.Period,
            run.Status,
            run.TaxSettingsEffectiveAtUtc,
            SumRecorded(run.Entries.Select(entry => entry.TaxableIncome)),
            SumRecorded(run.Entries.Select(entry => entry.IncomeTax)),
            run.Entries.Select(entry => new PayrollTaxReportEntryResponse(
                entry.StaffId,
                entry.EmployeeName,
                entry.TaxableIncome,
                entry.IncomeTax)).ToList());
    }

    public async Task<PayrollPensionReportResponse?> GetPensionReportAsync(
        int runId,
        CancellationToken cancellationToken)
    {
        var run = await GetRunAsync(runId, cancellationToken);
        if (run is null)
            return null;

        return new PayrollPensionReportResponse(
            run.Period,
            run.Status,
            run.PensionSettingsEffectiveAtUtc,
            run.EmployeePensionRatePercent,
            run.EmployerPensionRatePercent,
            SumRecorded(run.Entries.Select(entry => entry.EmployeePension)),
            SumRecorded(run.Entries.Select(entry => entry.EmployerPension)),
            run.Entries.Select(entry => new PayrollPensionReportEntryResponse(
                entry.StaffId,
                entry.EmployeeName,
                entry.IsPensionEligible,
                entry.BaseSalary,
                entry.EmployeePension,
                entry.EmployerPension)).ToList());
    }

    public async Task<byte[]?> ExportBankTransferListAsync(
        int runId,
        PayrollActor actor,
        CancellationToken cancellationToken)
    {
        var run = await GetRunAsync(runId, cancellationToken);
        if (run is null)
            return null;
        if (run.Status != "Approved" && run.Status != "Paid")
            throw new PayrollConflictException(
                "The bank transfer list is available only for approved or paid payroll runs.");

        var rows = run.Entries.Select(entry => new[]
        {
            entry.StaffId,
            entry.EmployeeName,
            entry.BankNameSnapshot ?? string.Empty,
            DecryptBankAccount(entry),
            (entry.NetPay ?? entry.BaseSalary + entry.OvertimeAmount - entry.DeductionsAmount)
                .ToString("0.00", CultureInfo.InvariantCulture)
        }).ToList();

        var workbook = CreateWorkbook(run.Period, rows);
        _db.PayrollAuditLogs.Add(new PayrollAuditLog
        {
            ActorUserId = actor.UserId,
            ActorStaffId = actor.StaffId,
            Action = "PayrollBankTransferListExported",
            EntityType = "PayrollRun",
            EntityId = run.Id.ToString(CultureInfo.InvariantCulture),
            OccurredAtUtc = DateTimeOffset.UtcNow,
            Details = System.Text.Json.JsonSerializer.Serialize(new
            {
                run.Period,
                EmployeeCount = rows.Count,
                AccountNumbersIncluded = rows.Count(row => row[3] != "Not recorded")
            })
        });
        await _db.SaveChangesAsync(cancellationToken);
        return workbook;
    }

    private async Task<PayrollRun?> GetRunAsync(int runId, CancellationToken cancellationToken) =>
        await _db.PayrollRuns
            .AsNoTracking()
            .Include(run => run.Entries)
            .FirstOrDefaultAsync(run => run.Id == runId, cancellationToken);

    private string DecryptBankAccount(PayrollEntry entry)
    {
        if (entry.BankAccountCiphertextSnapshot is null &&
            entry.BankAccountNonceSnapshot is null &&
            entry.BankAccountTagSnapshot is null)
        {
            return "Not recorded";
        }

        if (entry.BankAccountCiphertextSnapshot is null ||
            entry.BankAccountNonceSnapshot is null ||
            entry.BankAccountTagSnapshot is null)
        {
            throw new CryptographicException(
                $"Stored bank account encryption data is incomplete for staff ID '{entry.StaffId}'.");
        }

        return _accountNumberProtector.Unprotect(
            entry.BankAccountCiphertextSnapshot,
            entry.BankAccountNonceSnapshot,
            entry.BankAccountTagSnapshot);
    }

    private static decimal? SumRecorded(IEnumerable<decimal?> values)
    {
        var recordedValues = values.ToList();
        return recordedValues.Any(value => value is null)
            ? null
            : recordedValues.Sum(value => value!.Value);
    }

    private static byte[] CreateWorkbook(string period, IReadOnlyList<string[]> rows)
    {
        using var buffer = new MemoryStream();
        using (var archive = new ZipArchive(buffer, ZipArchiveMode.Create, leaveOpen: true))
        {
            WriteDocument(archive, "[Content_Types].xml", new XDocument(
                new XDeclaration("1.0", "UTF-8", "yes"),
                new XElement(ContentTypeNamespace + "Types",
                    new XElement(ContentTypeNamespace + "Default",
                        new XAttribute("Extension", "rels"),
                        new XAttribute("ContentType", "application/vnd.openxmlformats-package.relationships+xml")),
                    new XElement(ContentTypeNamespace + "Default",
                        new XAttribute("Extension", "xml"),
                        new XAttribute("ContentType", "application/xml")),
                    new XElement(ContentTypeNamespace + "Override",
                        new XAttribute("PartName", "/xl/workbook.xml"),
                        new XAttribute("ContentType", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml")),
                    new XElement(ContentTypeNamespace + "Override",
                        new XAttribute("PartName", "/xl/worksheets/sheet1.xml"),
                        new XAttribute("ContentType", "application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml")))));

            WriteDocument(archive, "_rels/.rels", new XDocument(
                new XDeclaration("1.0", "UTF-8", "yes"),
                new XElement(PackageRelationshipNamespace + "Relationships",
                    new XElement(PackageRelationshipNamespace + "Relationship",
                        new XAttribute("Id", "rId1"),
                        new XAttribute("Type", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument"),
                        new XAttribute("Target", "xl/workbook.xml")))));

            WriteDocument(archive, "xl/workbook.xml", new XDocument(
                new XDeclaration("1.0", "UTF-8", "yes"),
                new XElement(SpreadsheetNamespace + "workbook",
                    new XAttribute(XNamespace.Xmlns + "r", OfficeRelationshipNamespace),
                    new XElement(SpreadsheetNamespace + "sheets",
                        new XElement(SpreadsheetNamespace + "sheet",
                            new XAttribute("name", "Payroll"),
                            new XAttribute("sheetId", "1"),
                            new XAttribute(OfficeRelationshipNamespace + "id", "rId1"))))));

            WriteDocument(archive, "xl/_rels/workbook.xml.rels", new XDocument(
                new XDeclaration("1.0", "UTF-8", "yes"),
                new XElement(PackageRelationshipNamespace + "Relationships",
                    new XElement(PackageRelationshipNamespace + "Relationship",
                        new XAttribute("Id", "rId1"),
                        new XAttribute("Type", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet"),
                        new XAttribute("Target", "worksheets/sheet1.xml")))));

            var sheetRows = new List<XElement>
            {
                new(SpreadsheetNamespace + "row",
                    new XAttribute("r", 1),
                    TextCell("A1", "Payroll period"),
                    TextCell("B1", period)),
                new(SpreadsheetNamespace + "row",
                    new XAttribute("r", 2),
                    TextCell("A2", "Staff ID"),
                    TextCell("B2", "Employee name"),
                    TextCell("C2", "Bank name"),
                    TextCell("D2", "Account number"),
                    TextCell("E2", "Net pay (ETB)"))
            };

            for (var index = 0; index < rows.Count; index++)
            {
                var rowNumber = index + 3;
                var values = rows[index];
                sheetRows.Add(new XElement(SpreadsheetNamespace + "row",
                    new XAttribute("r", rowNumber),
                    TextCell($"A{rowNumber}", values[0]),
                    TextCell($"B{rowNumber}", values[1]),
                    TextCell($"C{rowNumber}", values[2]),
                    TextCell($"D{rowNumber}", values[3]),
                    new XElement(SpreadsheetNamespace + "c",
                        new XAttribute("r", $"E{rowNumber}"),
                        new XElement(SpreadsheetNamespace + "v", values[4]))));
            }

            WriteDocument(archive, "xl/worksheets/sheet1.xml", new XDocument(
                new XDeclaration("1.0", "UTF-8", "yes"),
                new XElement(SpreadsheetNamespace + "worksheet",
                    new XElement(SpreadsheetNamespace + "sheetData", sheetRows))));
        }

        return buffer.ToArray();
    }

    private static XElement TextCell(string address, string value) =>
        new(SpreadsheetNamespace + "c",
            new XAttribute("r", address),
            new XAttribute("t", "inlineStr"),
            new XElement(SpreadsheetNamespace + "is",
                new XElement(SpreadsheetNamespace + "t",
                    new XAttribute(XNamespace.Xml + "space", "preserve"),
                    value)));

    private static void WriteDocument(ZipArchive archive, string path, XDocument document)
    {
        var entry = archive.CreateEntry(path, CompressionLevel.Optimal);
        using var stream = entry.Open();
        document.Save(stream);
    }
}
