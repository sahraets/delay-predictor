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

        lifetime.StopApplication();
    }
}
