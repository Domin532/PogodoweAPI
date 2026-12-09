using System.Text.Json.Serialization;

namespace PogodoweAPI.Models;

public record OdpowiedzPowietrze(
    [property: JsonPropertyName("current")] PowietrzeTeraz? Teraz
);

public record PowietrzeTeraz(
    [property: JsonPropertyName("pm10")] double? Pm10,
    [property: JsonPropertyName("pm2_5")] double? Pm25,
    [property: JsonPropertyName("european_aqi")] double? EuropeanAqi,
    [property: JsonPropertyName("uv_index")] double? UvIndex,
    [property: JsonPropertyName("time")] string? Time
);
