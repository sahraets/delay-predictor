using Microsoft.Data.Sqlite;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

var connectionString = builder.Configuration.GetConnectionString("Delays")!;

app.MapGet("/api/lines", () =>
{
    using var connection = new SqliteConnection(connectionString);
    connection.Open();

    using var command = connection.CreateCommand();
    command.CommandText = """
        SELECT line_ref, COUNT(*), AVG(delay_seconds)
        FROM delays
        GROUP BY line_ref
        ORDER BY COUNT(*) DESC;
        """;

    var lines = new List<LineSummary>();
    using var reader = command.ExecuteReader();
    while (reader.Read())
    {
        lines.Add(new LineSummary(
            Line: reader.GetString(0),
            Records: reader.GetInt32(1),
            AvgDelayMinutes: Math.Round(reader.GetDouble(2) / 60, 1)));
    }

    return lines;
});

app.Run();

record LineSummary(string Line, int Records, double AvgDelayMinutes);
