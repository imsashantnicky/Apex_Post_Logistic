using System.Globalization;
using System.Text;
using ApexPost.Branch.Models;
using ApexPost.Client;

namespace ApexPost.Branch.Services;

/// <summary>Reads shipments from a CSV text and checks every row with the rules of the API.</summary>
public static class ShipmentCsv
{
    /// <summary>The most rows one file may have, without the header.</summary>
    public const int MaximumRows = 200;

    private const string Header = "trackingNumber,name,phone,address,city,weightKg";
    private const int ColumnCount = 6;
    private const char Quote = '"';

    /// <summary>Reads the rows.</summary>
    /// <param name="text">The content of the file.</param>
    /// <returns>One item per row, valid or not.</returns>
    /// <exception cref="FormatException">The file as a whole can't be used; the message says why.</exception>
    public static IReadOnlyList<CsvRow> Read(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        // Taking one row too many is enough to know that the file is too long.
        var lines = Split(text).Take(MaximumRows + 2).ToList();
        if (lines.Count == 0 || !string.Equals(string.Join(',', lines[0]), Header, StringComparison.OrdinalIgnoreCase))
        {
            throw new FormatException($"The first row must be: {Header}");
        }

        if (lines.Count > MaximumRows + 1)
        {
            throw new FormatException($"The file has more than {MaximumRows} rows. Split it into smaller files.");
        }

        var rows = lines.Skip(1).Select((fields, index) => RowOf(index + 2, fields)).ToList();
        MarkRepeated(rows);
        return rows;
    }

    // The first row with a number stays as it is; every later one is invalid, because a number exists only once.
    private static void MarkRepeated(List<CsvRow> rows)
    {
        var firstRows = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var row in rows)
        {
            var number = row.Request.TrackingNumber;
            if (string.IsNullOrEmpty(number) || firstRows.TryAdd(number, row.Number))
            {
                continue;
            }

            row.State = CsvRowState.Invalid;
            row.Reason = $"{row.Reason} {number} is already in row {firstRows[number]} of this file.".TrimStart();
        }
    }

    private static CsvRow RowOf(int number, List<string> fields)
    {
        if (fields.Count != ColumnCount)
        {
            var incomplete = new CreateShipmentRequest
            {
                TrackingNumber = fields[0],
                Recipient = new RecipientRequest(),
            };
            return new CsvRow(number, incomplete, $"The row has {fields.Count} columns instead of {ColumnCount}.");
        }

        // A file has a point in its weights, whatever the language of the device.
        var hasWeight = double.TryParse(fields[5], NumberStyles.Float, CultureInfo.InvariantCulture, out var weightKg);
        var request = new CreateShipmentRequest
        {
            TrackingNumber = fields[0],
            Recipient = new RecipientRequest
            {
                Name = fields[1],
                Phone = fields[2],
                Address = fields[3],
                City = fields[4],
            },
            WeightKg = hasWeight ? weightKg : null,
        };
        return new CsvRow(number, request, ProblemOf(request));
    }

    private static string ProblemOf(CreateShipmentRequest request)
    {
        try
        {
            ShipmentValidation.Check(request);
            return string.Empty;
        }
        catch (ApexApiException exception)
        {
            return exception.Error.Details;
        }
    }

    // A field in quotes may contain commas and line breaks, and "" stands for one quote. Empty lines are left out.
    private static IEnumerable<List<string>> Split(string text)
    {
        var fields = new List<string>();
        var field = new StringBuilder();
        var isQuoted = false;
        for (var i = 0; i < text.Length; i++)
        {
            var character = text[i];
            if (isQuoted)
            {
                if (character != Quote)
                {
                    field.Append(character);
                }
                else if (i + 1 < text.Length && text[i + 1] == Quote)
                {
                    field.Append(Quote);
                    i++;
                }
                else
                {
                    isQuoted = false;
                }
            }
            else if (character == Quote)
            {
                isQuoted = true;
            }
            else if (character is ',' or '\n')
            {
                EndField(fields, field);
                if (character == '\n')
                {
                    if (!IsEmpty(fields))
                    {
                        yield return fields;
                    }

                    fields = [];
                }
            }
            else
            {
                field.Append(character);
            }
        }

        EndField(fields, field);
        if (!IsEmpty(fields))
        {
            yield return fields;
        }
    }

    // Trimming also removes the \r of a Windows line end.
    private static void EndField(List<string> fields, StringBuilder field)
    {
        fields.Add(field.ToString().Trim());
        field.Clear();
    }

    private static bool IsEmpty(List<string> fields) => fields.All(field => field.Length == 0);
}
