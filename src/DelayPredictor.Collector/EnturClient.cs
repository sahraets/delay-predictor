namespace DelayPredictor.Collector;

public class EnturClient(HttpClient http)
{
    // Same id on every call: Entur then only sends what changed since our last request.
    private readonly string requestorId = Guid.NewGuid().ToString();

    public async Task<string> GetEstimatedTimetableXmlAsync(CancellationToken ct)
    {
        return await http.GetStringAsync($"realtime/v1/rest/et?datasetId=SKY&requestorId={requestorId}", ct);
    }
}
