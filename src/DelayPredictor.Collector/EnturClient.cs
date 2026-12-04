namespace DelayPredictor.Collector;

public class EnturClient(HttpClient http)
{
    public async Task<string> GetEstimatedTimetableXmlAsync(CancellationToken ct)
    {
        return await http.GetStringAsync("realtime/v1/rest/et?datasetId=SKY", ct);
    }
}