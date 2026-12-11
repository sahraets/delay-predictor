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
                direction_ref  TEXT,
                stop_ref       TEXT    NOT NULL,
                aimed_time     TEXT    NOT NULL,
                actual_time    TEXT    NOT NULL,
                delay_seconds  INTEGER NOT NULL,
                PRIMARY KEY (operating_date, trip_ref, stop_order)
            );

            CREATE TABLE IF NOT EXISTS stops (
                stop_ref       TEXT PRIMARY KEY,
                name           TEXT NOT NULL,
                stop_place_ref TEXT,
                latitude       REAL NOT NULL,
                longitude      REAL NOT NULL
            );
            """;
        command.ExecuteNonQuery();
    }

    // Stop ids that appear in delays but have no name in the stops table yet.
    public List<string> GetStopRefsWithoutName()
    {
        using var connection = new SqliteConnection(connectionString);
        connection.Open();

        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT DISTINCT stop_ref FROM delays
            WHERE stop_ref NOT IN (SELECT stop_ref FROM stops);
            """;

        var stopRefs = new List<string>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
            stopRefs.Add(reader.GetString(0));

        return stopRefs;
    }

    public void SaveStops(IEnumerable<StopInfo> stops)
    {
        using var connection = new SqliteConnection(connectionString);
        connection.Open();
        using var transaction = connection.BeginTransaction();

        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT OR REPLACE INTO stops (stop_ref, name, stop_place_ref, latitude, longitude)
            VALUES ($ref, $name, $place, $lat, $lon);
            """;

        var stopRef = command.Parameters.Add("$ref", SqliteType.Text);
        var name = command.Parameters.Add("$name", SqliteType.Text);
        var place = command.Parameters.Add("$place", SqliteType.Text);
        var lat = command.Parameters.Add("$lat", SqliteType.Real);
        var lon = command.Parameters.Add("$lon", SqliteType.Real);

        foreach (var s in stops)
        {
            stopRef.Value = s.StopRef;
            name.Value = s.Name;
            place.Value = (object?)s.StopPlaceRef ?? DBNull.Value;
            lat.Value = s.Latitude;
            lon.Value = s.Longitude;
            command.ExecuteNonQuery();
        }

        transaction.Commit();
    }

    public int Save(IEnumerable<DelayRecord> records)
    {
        using var connection = new SqliteConnection(connectionString);
        connection.Open();
        using var transaction = connection.BeginTransaction();

        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT OR IGNORE INTO delays
                (operating_date, trip_ref, stop_order, line_ref, direction_ref, stop_ref, aimed_time, actual_time, delay_seconds)
            VALUES
                ($date, $trip, $order, $line, $direction, $stop, $aimed, $actual, $delay);
            """;

        var date = command.Parameters.Add("$date", SqliteType.Text);
        var trip = command.Parameters.Add("$trip", SqliteType.Text);
        var order = command.Parameters.Add("$order", SqliteType.Integer);
        var line = command.Parameters.Add("$line", SqliteType.Text);
        var direction = command.Parameters.Add("$direction", SqliteType.Text);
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
            direction.Value = (object?)r.DirectionRef ?? DBNull.Value;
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
