namespace DelayPredictor.Collector;

public class Worker(
    EnturClient entur,
    ILogger<Worker> logger,
    IHostApplicationLifetime lifetime) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("Fetching Skyss data from Entur...");
        var xml = await entur.GetEstimatedTimetableXmlAsync(stoppingToken);

        var folder = Path.Combine("data", "raw");
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, $"sky-{DateTime.Now:yyyyMMdd-HHmmss}.xml");
        await File.WriteAllTextAsync(path, xml, stoppingToken);

        logger.LogInformation("Saved {Length} characters to {Path}", xml.Length, Path.GetFullPath(path));

        var records = SiriEtParser.ParseRecordedCalls(xml);
        logger.LogInformation("Parsed {Count} delay records", records.Count);

        foreach (var r in records.Take(5))
            logger.LogInformation("{Line} stop {Order}: aimed {Aimed:HH:mm:ss}, actual {Actual:HH:mm:ss}, delay {Delay}s",
                r.LineRef, r.Order, r.AimedTime, r.ActualTime, r.DelaySeconds);

        lifetime.StopApplication();
    }
}
