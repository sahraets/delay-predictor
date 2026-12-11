namespace DelayPredictor.Collector;

public record DelayRecord(
    string LineRef,
    string? DirectionRef,
    string TripRef,
    DateOnly OperatingDate,
    string StopRef,
    int Order,
    DateTimeOffset AimedTime,
    DateTimeOffset ActualTime)
{
    public int DelaySeconds => (int)(ActualTime - AimedTime).TotalSeconds;
}
