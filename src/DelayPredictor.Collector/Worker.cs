namespace DelayPredictor.Collector;

public class Worker(
    EnturClient entur,
    DelayStore store,
    IConfiguration config,
    IHostApplicationLifetime lifetime,
    ILogger<Worker> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);
    private const int StopBatchSize = 500;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        store.EnsureCreated();

        // Give names to stops already in the database (e.g. from earlier runs).
        await FillMissingStopNamesAsync(stoppingToken);

        var runFor = TimeSpan.FromHours(config.GetValue("Collector:RunForHours", 3.0));
        var stopAt = DateTimeOffset.Now + runFor;
        logger.LogInformation("Collecting until {StopAt:HH:mm} (Ctrl+C to stop earlier)", stopAt);

        while (DateTimeOffset.Now < stopAt && !stoppingToken.IsCancellationRequested)
        {
            try
            {
                var xml = await entur.GetEstimatedTimetableXmlAsync(stoppingToken);
                var records = SiriEtParser.ParseRecordedCalls(xml);
                var inserted = store.Save(records);

                logger.LogInformation("Fetched {Size} MB, parsed {Parsed} records, {Inserted} new",
                    xml.Length / 1_000_000, records.Count, inserted);

                await FillMissingStopNamesAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Collection failed, will retry in {Interval}", Interval);
            }

            await Task.Delay(Interval, stoppingToken);
        }

        logger.LogInformation("Run time of {Hours} hours reached, stopping", runFor.TotalHours);
        lifetime.StopApplication();
    }

    private async Task FillMissingStopNamesAsync(CancellationToken ct)
    {
        var missing = store.GetStopRefsWithoutName();
        if (missing.Count == 0)
            return;

        var found = 0;
        foreach (var batch in missing.Chunk(StopBatchSize))
        {
            var stops = await entur.GetStopsAsync(batch, ct);
            store.SaveStops(stops);
            found += stops.Count;
        }

        logger.LogInformation("Looked up {Missing} new stops, found names for {Found}", missing.Count, found);
    }
}
