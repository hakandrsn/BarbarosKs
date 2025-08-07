using System.Diagnostics.Metrics;

namespace BarbarosKs.WebAPI.Metrics;

public static class ConnectionMetrics
{
    // Metriklerinizi tanımlamak için bir "Meter" oluşturun.
    // İsim, OpenTelemetry yapılandırmasındaki AddMeter ile eşleşmelidir.
    private static readonly Meter Meter = new("BarbarosKs.WebAPI.Metrics");

    public static readonly Histogram<double> ConnectionRequestDuration =
        Meter.CreateHistogram<double>(
            name: "bks.connection.request.duration.seconds",
            unit: "s",
            description: "The duration of connection requests from start to finish.");

    /// <summary>
    /// Tracks the current number of active player connections on the server.
    /// This value increases on a successful connection and decreases on disconnect.
    /// </summary>
    public static readonly UpDownCounter<int> ActiveConnections =
        Meter.CreateUpDownCounter<int>(
            name: "bks.connection.active.count",
            unit: "{connections}",
            description: "The current number of active player connections.");

    /// <summary>
    /// Counts the total number of failed connection requests.
    /// This helps in identifying systemic issues or potential attacks.
    /// </summary>
    public static readonly Counter<long> ConnectionErrors =
        Meter.CreateCounter<long>(
            name: "bks.connection.errors.total",
            unit: "{errors}",
            description: "The total number of failed connection requests.");
}