using System.Net.Http.Json;

namespace DelayPredictor.Collector;

public class EnturClient(HttpClient http)
{
    // Same id on every call: Entur then only sends what changed since our last request.
    private readonly string requestorId = Guid.NewGuid().ToString();

    public async Task<string> GetEstimatedTimetableXmlAsync(CancellationToken ct)
    {
        return await http.GetStringAsync($"realtime/v1/rest/et?datasetId=SKY&requestorId={requestorId}", ct);
    }

    // Looks up names and positions for stop ids like "NSR:Quay:56748" (Entur Journey Planner, GraphQL).
    public async Task<List<StopInfo>> GetStopsAsync(IReadOnlyList<string> stopRefs, CancellationToken ct)
    {
        var request = new
        {
            query = """
                query ($ids: [String]) {
                  quays(ids: $ids) { id name latitude longitude stopPlace { id } }
                }
                """,
            variables = new { ids = stopRefs },
        };

        var response = await http.PostAsJsonAsync("journey-planner/v3/graphql", request, ct);
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<QuaysResponse>(ct);
        var quays = result?.Data?.Quays ?? [];

        return quays
            .Where(q => q is not null)
            .Select(q => new StopInfo(q!.Id, q.Name, q.StopPlace?.Id, q.Latitude, q.Longitude))
            .ToList();
    }

    // Shapes of the JSON that comes back: { "data": { "quays": [ { "id": ..., ... } ] } }
    private record QuaysResponse(QuaysData? Data);
    private record QuaysData(List<Quay?>? Quays);
    private record Quay(string Id, string Name, double Latitude, double Longitude, StopPlace? StopPlace);
    private record StopPlace(string Id);
}
