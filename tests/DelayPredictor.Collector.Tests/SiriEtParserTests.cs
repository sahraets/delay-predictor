namespace DelayPredictor.Collector.Tests;

public class SiriEtParserTests
{
    [Fact]
    public void Parses_line_trip_date_stop_and_order()
    {
        var xml = Siri(Journey(
            line: "SKY:Line:3",
            trip: "SKY:ServiceJourney:3-123",
            date: "2026-12-04",
            recordedCalls: """
                <RecordedCall>
                  <StopPointRef>NSR:Quay:52206</StopPointRef>
                  <Order>2</Order>
                  <AimedArrivalTime>2026-12-04T10:35:00+01:00</AimedArrivalTime>
                  <ActualArrivalTime>2026-12-04T10:38:49+01:00</ActualArrivalTime>
                </RecordedCall>
                """));

        var records = SiriEtParser.ParseRecordedCalls(xml);

        var r = Assert.Single(records);
        Assert.Equal("SKY:Line:3", r.LineRef);
        Assert.Equal("SKY:ServiceJourney:3-123", r.TripRef);
        Assert.Equal(new DateOnly(2026, 12, 4), r.OperatingDate);
        Assert.Equal("NSR:Quay:52206", r.StopRef);
        Assert.Equal(2, r.Order);
    }

    [Fact]
    public void Parses_direction_of_the_trip()
    {
        var xml = Siri(
            Journey(direction: "Outbound", trip: "trip-a") +
            Journey(direction: "Inbound", trip: "trip-b"));

        var records = SiriEtParser.ParseRecordedCalls(xml);

        Assert.Equal(["Outbound", "Inbound"], records.Select(r => r.DirectionRef));
    }

    [Fact]
    public void Delay_is_actual_minus_aimed_arrival()
    {
        var xml = Siri(Journey(recordedCalls: """
            <RecordedCall>
              <StopPointRef>NSR:Quay:1</StopPointRef>
              <Order>2</Order>
              <AimedArrivalTime>2026-12-04T10:35:00+01:00</AimedArrivalTime>
              <ActualArrivalTime>2026-12-04T10:38:49+01:00</ActualArrivalTime>
            </RecordedCall>
            """));

        var r = Assert.Single(SiriEtParser.ParseRecordedCalls(xml));

        Assert.Equal(229, r.DelaySeconds); // 3 min 49 s late
    }

    [Fact]
    public void Early_arrival_gives_negative_delay()
    {
        var xml = Siri(Journey(recordedCalls: """
            <RecordedCall>
              <StopPointRef>NSR:Quay:1</StopPointRef>
              <Order>2</Order>
              <AimedArrivalTime>2026-12-04T12:11:00+01:00</AimedArrivalTime>
              <ActualArrivalTime>2026-12-04T12:10:52+01:00</ActualArrivalTime>
            </RecordedCall>
            """));

        var r = Assert.Single(SiriEtParser.ParseRecordedCalls(xml));

        Assert.Equal(-8, r.DelaySeconds);
    }

    [Fact]
    public void First_stop_with_only_departure_times_uses_departure()
    {
        var xml = Siri(Journey(recordedCalls: """
            <RecordedCall>
              <StopPointRef>NSR:Quay:1</StopPointRef>
              <Order>1</Order>
              <AimedDepartureTime>2026-12-04T10:10:00+01:00</AimedDepartureTime>
              <ActualDepartureTime>2026-12-04T10:17:14+01:00</ActualDepartureTime>
            </RecordedCall>
            """));

        var r = Assert.Single(SiriEtParser.ParseRecordedCalls(xml));

        Assert.Equal(434, r.DelaySeconds); // 7 min 14 s late
    }

    [Fact]
    public void Prefers_arrival_over_departure_when_both_exist()
    {
        // Arrived 2 min late, but left 4 min late (e.g. waited at the stop).
        var xml = Siri(Journey(recordedCalls: """
            <RecordedCall>
              <StopPointRef>NSR:Quay:1</StopPointRef>
              <Order>3</Order>
              <AimedArrivalTime>2026-12-04T10:00:00+01:00</AimedArrivalTime>
              <ActualArrivalTime>2026-12-04T10:02:00+01:00</ActualArrivalTime>
              <AimedDepartureTime>2026-12-04T10:01:00+01:00</AimedDepartureTime>
              <ActualDepartureTime>2026-12-04T10:05:00+01:00</ActualDepartureTime>
            </RecordedCall>
            """));

        var r = Assert.Single(SiriEtParser.ParseRecordedCalls(xml));

        Assert.Equal(120, r.DelaySeconds);
    }

    [Fact]
    public void Never_mixes_aimed_arrival_with_actual_departure()
    {
        // Only aimed arrival and actual departure: no matching pair, so the stop is skipped.
        var xml = Siri(Journey(recordedCalls: """
            <RecordedCall>
              <StopPointRef>NSR:Quay:1</StopPointRef>
              <Order>3</Order>
              <AimedArrivalTime>2026-12-04T10:00:00+01:00</AimedArrivalTime>
              <ActualDepartureTime>2026-12-04T10:05:00+01:00</ActualDepartureTime>
            </RecordedCall>
            """));

        Assert.Empty(SiriEtParser.ParseRecordedCalls(xml));
    }

    [Fact]
    public void Skips_stop_without_actual_time()
    {
        var xml = Siri(Journey(recordedCalls: """
            <RecordedCall>
              <StopPointRef>NSR:Quay:1</StopPointRef>
              <Order>1</Order>
              <AimedDepartureTime>2026-12-04T10:10:00+01:00</AimedDepartureTime>
            </RecordedCall>
            <RecordedCall>
              <StopPointRef>NSR:Quay:2</StopPointRef>
              <Order>2</Order>
              <AimedArrivalTime>2026-12-04T10:12:00+01:00</AimedArrivalTime>
              <ActualArrivalTime>2026-12-04T10:13:00+01:00</ActualArrivalTime>
            </RecordedCall>
            """));

        var r = Assert.Single(SiriEtParser.ParseRecordedCalls(xml));

        Assert.Equal("NSR:Quay:2", r.StopRef);
    }

    [Fact]
    public void Trip_that_has_not_started_gives_no_records()
    {
        // Only future stops (EstimatedCalls), no RecordedCalls yet.
        var xml = Siri("""
            <EstimatedVehicleJourney>
              <LineRef>SKY:Line:3</LineRef>
              <FramedVehicleJourneyRef>
                <DataFrameRef>2026-12-04</DataFrameRef>
                <DatedVehicleJourneyRef>SKY:ServiceJourney:3-123</DatedVehicleJourneyRef>
              </FramedVehicleJourneyRef>
              <EstimatedCalls>
                <EstimatedCall>
                  <StopPointRef>NSR:Quay:1</StopPointRef>
                  <Order>1</Order>
                  <AimedDepartureTime>2026-12-04T13:50:00+01:00</AimedDepartureTime>
                  <ExpectedDepartureTime>2026-12-04T13:50:00+01:00</ExpectedDepartureTime>
                </EstimatedCall>
              </EstimatedCalls>
            </EstimatedVehicleJourney>
            """);

        Assert.Empty(SiriEtParser.ParseRecordedCalls(xml));
    }

    [Fact]
    public void Parses_stops_from_several_trips()
    {
        var call = """
            <RecordedCall>
              <StopPointRef>NSR:Quay:1</StopPointRef>
              <Order>1</Order>
              <AimedDepartureTime>2026-12-04T10:00:00+01:00</AimedDepartureTime>
              <ActualDepartureTime>2026-12-04T10:01:00+01:00</ActualDepartureTime>
            </RecordedCall>
            """;
        var xml = Siri(
            Journey(line: "SKY:Line:3", trip: "trip-a", recordedCalls: call) +
            Journey(line: "SKY:Line:4", trip: "trip-b", recordedCalls: call));

        var records = SiriEtParser.ParseRecordedCalls(xml);

        Assert.Equal(["SKY:Line:3", "SKY:Line:4"], records.Select(r => r.LineRef));
    }

    [Fact]
    public void Xml_without_siri_namespace_gives_no_records()
    {
        // Documents a gotcha: elements must be in the SIRI namespace, or the parser finds nothing.
        var xml = $"""
            <Siri>
              <ServiceDelivery>
                <EstimatedTimetableDelivery>
                  <EstimatedJourneyVersionFrame>
                    {Journey()}
                  </EstimatedJourneyVersionFrame>
                </EstimatedTimetableDelivery>
              </ServiceDelivery>
            </Siri>
            """;

        Assert.Empty(SiriEtParser.ParseRecordedCalls(xml));
    }

    // --- Helpers: build small SIRI ET documents so each test only shows what matters ---

    private static string Siri(string journeys) => $"""
        <Siri xmlns="http://www.siri.org.uk/siri" version="2.0">
          <ServiceDelivery>
            <EstimatedTimetableDelivery version="2.0">
              <EstimatedJourneyVersionFrame>
                {journeys}
              </EstimatedJourneyVersionFrame>
            </EstimatedTimetableDelivery>
          </ServiceDelivery>
        </Siri>
        """;

    private const string DefaultRecordedCall = """
        <RecordedCall>
          <StopPointRef>NSR:Quay:1</StopPointRef>
          <Order>1</Order>
          <AimedDepartureTime>2026-12-04T10:00:00+01:00</AimedDepartureTime>
          <ActualDepartureTime>2026-12-04T10:01:00+01:00</ActualDepartureTime>
        </RecordedCall>
        """;

    private static string Journey(
        string line = "SKY:Line:3",
        string direction = "Inbound",
        string trip = "SKY:ServiceJourney:3-123",
        string date = "2026-12-04",
        string recordedCalls = DefaultRecordedCall) => $"""
        <EstimatedVehicleJourney>
          <LineRef>{line}</LineRef>
          <DirectionRef>{direction}</DirectionRef>
          <FramedVehicleJourneyRef>
            <DataFrameRef>{date}</DataFrameRef>
            <DatedVehicleJourneyRef>{trip}</DatedVehicleJourneyRef>
          </FramedVehicleJourneyRef>
          <RecordedCalls>
            {recordedCalls}
          </RecordedCalls>
        </EstimatedVehicleJourney>
        """;
}
