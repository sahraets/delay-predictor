using Microsoft.Data.Sqlite;

namespace DelayPredictor.Collector;

public class DelayStore(string connectionString)
{
    public void EnsureCreated()
    {
        // SQLite creates the .db file, but not the folder it lives in.
        var dbPath = new SqliteConnectionStringBuilder(connectionString).DataSource;
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(dbPath))!);

        using var connection = new SqliteConnection(connectionString);
        connection.Open();

        using var command = connection.CreateCommand();
        command.CommandText = """
            CREATE TABLE IF NOT EXISTS delays (
                operating_date TEXT    NOT NULL,
                trip_ref       TEXT    NOT NULL,
                stop_order     INTEGER NOT NULL,
                line_ref       TEXT    NOT NULL,
                stop_ref       TEXT    NOT NULL,
                aimed_time     TEXT    NOT NULL,
                actual_time    TEXT    NOT NULL,
                delay_seconds  INTEGER NOT NULL,
                PRIMARY KEY (operating_date, trip_ref, stop_order)
            );
            """;
        command.ExecuteNonQuery();
    }

    public int Save(IEnumerable<DelayRecord> records)
    {
        using var connection = new SqliteConnection(connectionString);
        connection.Open();
        using var transaction = connection.BeginTransaction();

        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT OR IGNORE INTO delays
                (operating_date, trip_ref, stop_order, line_ref, stop_ref, aimed_time, actual_time, delay_seconds)
            VALUES
                ($date, $trip, $order, $line, $stop, $aimed, $actual, $delay);
            """;

        var date = command.Parameters.Add("$date", SqliteType.Text);
        var trip = command.Parameters.Add("$trip", SqliteType.Text);
        var order = command.Parameters.Add("$order", SqliteType.Integer);
        var line = command.Parameters.Add("$line", SqliteType.Text);
        var stop = command.Parameters.Add("$stop", SqliteType.Text);
        var aimed = command.Parameters.Add("$aimed", SqliteType.Text);
        var actual = command.Parameters.Add("$actual", SqliteType.Text);
        var delay = command.Parameters.Add("$delay", SqliteType.Integer);

        var inserted = 0;
        foreach (var r in records)
        {
            date.Value = r.OperatingDate.ToString("yyyy-MM-dd");
            trip.Value = r.TripRef;
            order.Value = r.Order;
            line.Value = r.LineRef;
            stop.Value = r.StopRef;
            aimed.Value = r.AimedTime.ToString("o");
            actual.Value = r.ActualTime.ToString("o");
            delay.Value = r.DelaySeconds;

            inserted += command.ExecuteNonQuery();
        }

        transaction.Commit();
        return inserted;
    }
}
