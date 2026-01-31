using System.Diagnostics.Metrics;

namespace BarbarosKs.WebAPI.Metrics;

public static class MmoMetrics
{
    // Metriklerinizi tanımlamak için bir "Meter" oluşturun.
    // İsim, OpenTelemetry yapılandırmasındaki AddMeter ile eşleşmelidir.
    private static readonly Meter MyMeter = new("BarbarosKs.WebAPI.Metrics");

    // Artan/azalan bir sayaç (Örn: anlık online oyuncu sayısı)
    public static readonly UpDownCounter<int> OnlinePlayers =
        MyMeter.CreateUpDownCounter<int>(
            name: "mmo.players.online.count",
            unit: "{players}",
            description: "Sunucudaki anlık online oyuncu sayısı");

    // Sadece artan bir sayaç (Örn: toplam başarılı giriş sayısı)
    public static readonly Counter<long> SuccessfulLogins =
        MyMeter.CreateCounter<long>(
            name: "mmo.logins.successful.total",
            unit: "{logins}",
            description: "Toplam başarılı oyuncu girişi sayısı");

    // Bir işlemin süresini ölçmek için Histogram
    public static readonly Histogram<double> LoginDuration =
        MyMeter.CreateHistogram<double>(
            name: "mmo.login.duration.seconds",
            unit: "s",
            description: "Oyuncu giriş işleminin tamamlanma süresi");


}