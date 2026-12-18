using System.Text.Json.Serialization;
using Microsoft.Maui.Graphics;

namespace PogodoweAPI.Models;

public record OdpowiedzPowietrze(
    [property: JsonPropertyName("current")] PowietrzeTeraz? Teraz,
    [property: JsonPropertyName("hourly")] PowietrzeGodzinowo? Godzinowo = null
);

public record PowietrzeTeraz(
    [property: JsonPropertyName("pm10")] double? Pm10,
    [property: JsonPropertyName("pm2_5")] double? Pm25,
    [property: JsonPropertyName("european_aqi")] double? EuropeanAqi,
    [property: JsonPropertyName("uv_index")] double? UvIndex,
    [property: JsonPropertyName("time")] string? Time
);

public record PowietrzeGodzinowo(
    [property: JsonPropertyName("time")] List<string>? Czasy,
    [property: JsonPropertyName("pm10")] List<double?>? Pm10,
    [property: JsonPropertyName("pm2_5")] List<double?>? Pm25,
    [property: JsonPropertyName("uv_index")] List<double?>? UvIndex,
    [property: JsonPropertyName("european_aqi")] List<double?>? EuropeanAqi
);

public record ZapisanaOdpowiedz(
    OdpowiedzPowietrze Odpowiedz,
    string EtykietaLokalizacji,
    DateTime ZapisanoUtc
);

public record WierszPrognozyGodzinowej(
    string Godzina,
    string Pm10Tekst,
    string Pm25Tekst,
    string UvTekst,
    string StatusTekst,
    Color KolorAkcentu,
    Color KolorTla
);
