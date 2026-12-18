using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using PogodoweAPI.Models;

namespace PogodoweAPI.Services;

public class PogodaSerwis
{
    private const string KluczCache = "ostatnia_odpowiedz_pogoda_v1";

    private readonly HttpClient _http = new()
    {
        BaseAddress = new Uri("https://api.open-meteo.com/"),
        Timeout = TimeSpan.FromSeconds(10),
    };

    public PogodaSerwis()
    {
        OstatniZapis = WczytajZPreferences();
        OstatnieDane = OstatniZapis?.Odpowiedz;
    }

    public OdpowiedzPogoda? OstatnieDane { get; private set; }

    public ZapisanaPogoda? OstatniZapis { get; private set; }

    public bool CzyOstatnieDaneZCache { get; private set; }

    public async Task<OdpowiedzPogoda?> PobierzAsync(
        double szerokosc = LokalizacjaSerwis.DomyslnaSzerokosc,
        double dlugosc = LokalizacjaSerwis.DomyslnaDlugosc,
        string? etykietaLokalizacji = null,
        CancellationToken cancellationToken = default)
    {
        var sciezka = string.Format(
            CultureInfo.InvariantCulture,
            "v1/forecast?latitude={0:F4}&longitude={1:F4}&current=temperature_2m,apparent_temperature,wind_speed_10m,relative_humidity_2m,precipitation&hourly=temperature_2m,wind_speed_10m,precipitation_probability&forecast_days=1&timezone=auto",
            szerokosc,
            dlugosc);

        var odpowiedz = await _http.GetFromJsonAsync<OdpowiedzPogoda>(sciezka, cancellationToken);
        if (odpowiedz is not null)
        {
            var etykieta = string.IsNullOrWhiteSpace(etykietaLokalizacji)
                ? string.Format(CultureInfo.InvariantCulture, "{0:F2}°N, {1:F2}°E", szerokosc, dlugosc)
                : etykietaLokalizacji;

            OstatnieDane = odpowiedz;
            OstatniZapis = new ZapisanaPogoda(odpowiedz, etykieta, DateTime.UtcNow);
            CzyOstatnieDaneZCache = false;
            ZapiszDoPreferences(OstatniZapis);
        }

        return odpowiedz;
    }

    public ZapisanaPogoda? UzyjCacheOffline()
    {
        OstatniZapis ??= WczytajZPreferences();
        if (OstatniZapis is not null)
        {
            OstatnieDane = OstatniZapis.Odpowiedz;
            CzyOstatnieDaneZCache = true;
        }

        return OstatniZapis;
    }

    private static void ZapiszDoPreferences(ZapisanaPogoda zapis)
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

    private static ZapisanaPogoda? WczytajZPreferences()
    {
        try
        {
            var json = Preferences.Default.Get(KluczCache, string.Empty);
            if (string.IsNullOrWhiteSpace(json))
            {
                return null;
            }

            return JsonSerializer.Deserialize<ZapisanaPogoda>(json);
        }
        catch
        {
            return null;
        }
    }
}
