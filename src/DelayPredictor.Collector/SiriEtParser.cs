using System.Xml.Linq;

namespace DelayPredictor.Collector;

public static class SiriEtParser
{
    private static readonly XNamespace Siri = "http://www.siri.org.uk/siri";

    public static List<DelayRecord> ParseRecordedCalls(string xml)
    {
        var doc = XDocument.Parse(xml);
        var records = new List<DelayRecord>();

        foreach (var journey in doc.Descendants(Siri + "EstimatedVehicleJourney"))
        {
            var lineRef = journey.Element(Siri + "LineRef")?.Value;
            var directionRef = journey.Element(Siri + "DirectionRef")?.Value;
            var frame = journey.Element(Siri + "FramedVehicleJourneyRef");
            var tripRef = frame?.Element(Siri + "DatedVehicleJourneyRef")?.Value;
            var date = frame?.Element(Siri + "DataFrameRef")?.Value;

            if (lineRef is null || tripRef is null || date is null)
                continue;

            var calls = journey.Element(Siri + "RecordedCalls")?.Elements(Siri + "RecordedCall") ?? [];

            foreach (var call in calls)
            {
                var stopRef = call.Element(Siri + "StopPointRef")?.Value;
                var order = (int?)call.Element(Siri + "Order");
                var times = GetAimedAndActual(call);

                if (stopRef is null || order is null || times is null)
                    continue;

                records.Add(new DelayRecord(
                    lineRef,
                    directionRef,
                    tripRef,
                    DateOnly.Parse(date),
                    stopRef,
                    order.Value,
                    times.Value.Aimed,
                    times.Value.Actual));
            }
        }

        return records;
    }

    private static (DateTimeOffset Aimed, DateTimeOffset Actual)? GetAimedAndActual(XElement call)
    {
        var aimedArrival = (DateTimeOffset?)call.Element(Siri + "AimedArrivalTime");
        var actualArrival = (DateTimeOffset?)call.Element(Siri + "ActualArrivalTime");
        if (aimedArrival is not null && actualArrival is not null)
            return (aimedArrival.Value, actualArrival.Value);

        var aimedDeparture = (DateTimeOffset?)call.Element(Siri + "AimedDepartureTime");
        var actualDeparture = (DateTimeOffset?)call.Element(Siri + "ActualDepartureTime");
        if (aimedDeparture is not null && actualDeparture is not null)
            return (aimedDeparture.Value, actualDeparture.Value);

        return null;
    }
}
