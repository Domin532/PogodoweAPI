using System.Net.Http.Json;
using PogodoweAPI.Models;

namespace PogodoweAPI.Services;

public class PowietrzeSerwis
{
    private const string SciezkaKrakow =
        "v1/air-quality?latitude=50.06&longitude=19.94&current=pm10,pm2_5,european_aqi,uv_index&timezone=Europe/Warsaw";

    private readonly HttpClient _http = new()
    {
        BaseAddress = new Uri("https://air-quality-api.open-meteo.com/"),
        Timeout = TimeSpan.FromSeconds(10),
    };

    public OdpowiedzPowietrze? OstatnieDane { get; private set; }

    public async Task<OdpowiedzPowietrze?> PobierzAsync(CancellationToken cancellationToken = default)
    {
        var odpowiedz = await _http.GetFromJsonAsync<OdpowiedzPowietrze>(SciezkaKrakow, cancellationToken);
        if (odpowiedz is not null)
        {
            OstatnieDane = odpowiedz;
        }

        return odpowiedz;
    }
}
