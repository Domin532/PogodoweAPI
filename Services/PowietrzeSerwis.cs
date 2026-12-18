using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using PogodoweAPI.Models;

namespace PogodoweAPI.Services;

public class PowietrzeSerwis
{
    private const string KluczCache = "ostatnia_odpowiedz_powietrze_v1";

    private readonly HttpClient _http = new()
    {
        BaseAddress = new Uri("https://air-quality-api.open-meteo.com/"),
        Timeout = TimeSpan.FromSeconds(10),
    };

    public PowietrzeSerwis()
    {
        OstatniZapis = WczytajZPreferences();
        OstatnieDane = OstatniZapis?.Odpowiedz;
    }

    public OdpowiedzPowietrze? OstatnieDane { get; private set; }

    public ZapisanaOdpowiedz? OstatniZapis { get; private set; }

    public bool CzyOstatnieDaneZCache { get; private set; }

    public string? OstatniKomunikatLokalizacji { get; set; }

    public async Task<OdpowiedzPowietrze?> PobierzAsync(
        double szerokosc = LokalizacjaSerwis.DomyslnaSzerokosc,
        double dlugosc = LokalizacjaSerwis.DomyslnaDlugosc,
        string? etykietaLokalizacji = null,
        CancellationToken cancellationToken = default)
    {
        var sciezka = string.Format(
            CultureInfo.InvariantCulture,
            "v1/air-quality?latitude={0:F4}&longitude={1:F4}&current=pm10,pm2_5,european_aqi,uv_index&hourly=pm10,pm2_5,uv_index,european_aqi&forecast_days=1&timezone=auto",
            szerokosc,
            dlugosc);

        var odpowiedz = await _http.GetFromJsonAsync<OdpowiedzPowietrze>(sciezka, cancellationToken);
        if (odpowiedz is not null)
        {
            var etykieta = string.IsNullOrWhiteSpace(etykietaLokalizacji)
                ? string.Format(CultureInfo.InvariantCulture, "{0:F2}°N, {1:F2}°E", szerokosc, dlugosc)
                : etykietaLokalizacji;

            OstatnieDane = odpowiedz;
            OstatniZapis = new ZapisanaOdpowiedz(odpowiedz, etykieta, DateTime.UtcNow);
            CzyOstatnieDaneZCache = false;
            ZapiszDoPreferences(OstatniZapis);
        }

        return odpowiedz;
    }

    public ZapisanaOdpowiedz? UzyjCacheOffline()
    {
        OstatniZapis ??= WczytajZPreferences();
        if (OstatniZapis is not null)
        {
            OstatnieDane = OstatniZapis.Odpowiedz;
            CzyOstatnieDaneZCache = true;
        }

        return OstatniZapis;
    }

    private static void ZapiszDoPreferences(ZapisanaOdpowiedz zapis)
    {
        try
        {
            var json = JsonSerializer.Serialize(zapis);
            Preferences.Default.Set(KluczCache, json);
        }
        catch
        {
        }
    }

    private static ZapisanaOdpowiedz? WczytajZPreferences()
    {
        try
        {
            var json = Preferences.Default.Get(KluczCache, string.Empty);
            if (string.IsNullOrWhiteSpace(json))
            {
                return null;
            }

            return JsonSerializer.Deserialize<ZapisanaOdpowiedz>(json);
        }
        catch
        {
            return null;
        }
    }
}
