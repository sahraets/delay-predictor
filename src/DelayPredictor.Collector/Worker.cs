namespace DelayPredictor.Collector;

public class Worker(
    EnturClient entur,
    DelayStore store,
    IConfiguration config,
    IHostApplicationLifetime lifetime,
    ILogger<Worker> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        store.EnsureCreated();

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
}
