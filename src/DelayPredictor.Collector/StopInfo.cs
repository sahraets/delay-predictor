namespace DelayPredictor.Collector;

// One stop (a "quay" in Entur terms: a platform or bay at a stop place).
public record StopInfo(
    string StopRef,
    string Name,
    string? StopPlaceRef,
    double Latitude,
    double Longitude);
