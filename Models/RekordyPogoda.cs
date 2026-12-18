using System.Text.Json.Serialization;
using Microsoft.Maui.Graphics;

namespace PogodoweAPI.Models;

public record OdpowiedzPogoda(
    [property: JsonPropertyName("current")] PogodaTeraz? Teraz,
    [property: JsonPropertyName("hourly")] PogodaGodzinowo? Godzinowo = null
);

public record PogodaTeraz(
    [property: JsonPropertyName("time")] string? Time,
    [property: JsonPropertyName("temperature_2m")] double? Temperatura,
    [property: JsonPropertyName("apparent_temperature")] double? TemperaturaOdczuwalna,
    [property: JsonPropertyName("wind_speed_10m")] double? PredkoscWiatru,
    [property: JsonPropertyName("relative_humidity_2m")] double? Wilgotnosc,
    [property: JsonPropertyName("precipitation")] double? Opady
);

public record PogodaGodzinowo(
    [property: JsonPropertyName("time")] List<string>? Czasy,
    [property: JsonPropertyName("temperature_2m")] List<double?>? Temperatury,
    [property: JsonPropertyName("wind_speed_10m")] List<double?>? Wiatr,
    [property: JsonPropertyName("precipitation_probability")] List<double?>? SzansaOpadow
);

public record ZapisanaPogoda(
    OdpowiedzPogoda Odpowiedz,
    string EtykietaLokalizacji,
    DateTime ZapisanoUtc
);

public record WierszPogodyGodzinowej(
    string Godzina,
    string TemperaturaTekst,
    string WiatrTekst,
    string OpadyTekst,
    string StatusTekst,
    Color KolorAkcentu,
    Color KolorTla
);
