using System.Globalization;
using System.Text;
using System.Text.Json;
using GhaylShield.Modules.Shield.Contracts.v1;
using GhaylShield.Modules.Shield.Data;

namespace GhaylShield.Modules.Shield.Features.v1;

internal static class Report
{
    internal static string Cell(string? value)
    {
        var text = value ?? string.Empty;
        // Do not move a pasted repository URL or its query parameters into a portable report.
        if (text.Contains("www.", StringComparison.OrdinalIgnoreCase) ||
            text.Contains("//", StringComparison.Ordinal) || text.Contains(@"\\", StringComparison.Ordinal))
            return "\"[redacted]\"";
        if (text.TrimStart() is [('=' or '+' or '-' or '@'), ..]) text = "'" + text;
        return "\"" + text.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";
    }

    private static string? Date(DateOnly? date) => date?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    internal static byte[] Render(IEnumerable<Entry> rows)
    {
        var csv = new StringBuilder("\uFEFFUnit,Risk ID,Risk,Control ID,Control,Owner,Reviewer,Review,Due,Applicable,Reason,Action,Action due,Accepted until,Return revision,Return due,Return reason\r\n");
        foreach (var row in rows)
        {
            var data = JsonSerializer.Deserialize<Document>(row.Payload, JsonSerializerOptions.Web) ?? throw new InvalidDataException();
            string?[] fields = [row.UnitId.ToString(), row.RiskCode, data.Risk, row.Code, data.Control,
                data.Owner.ToString(), data.Reviewer.ToString(), data.Status, Date(data.Due), data.Applicable?.ToString(),
                data.ApplicabilityReason, data.Task, Date(data.TaskDue), Date(row.Risk.AcceptedUntil),
                data.ReturnRevision?.ToString(CultureInfo.InvariantCulture), Date(data.ReturnDue), data.ReturnReason];
            csv.AppendJoin(',', fields.Select(Cell)).Append("\r\n");
        }
        return Encoding.UTF8.GetBytes(csv.ToString());
    }
}
