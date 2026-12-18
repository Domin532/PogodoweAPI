using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using PogodoweAPI.Models;

namespace PogodoweAPI.Services;

public class GiosSerwis
{
    private const string KluczWybraneMiasto = "wybrane_miasto_v1";
    private const string KluczListaStacji = "lista_stacji_gios_v1";
    private const string KluczOstatniaStacja = "ostatnia_stacja_gios_v1";

    private readonly HttpClient _http = new()
    {
        BaseAddress = new Uri("https://api.gios.gov.pl/"),
        Timeout = TimeSpan.FromSeconds(10),
    };

    private List<StacjaGios>? _cacheStacji;

    public static IReadOnlyList<WyborMiasta> DostepneMiasta { get; } =
    [
        new("Moja lokalizacja (GPS)", null, null, CzyGps: true),
        new("Kraków", 50.0647, 19.9450),
        new("Warszawa", 52.2297, 21.0122),
        new("Gdańsk", 54.3520, 18.6466),
        new("Gdynia", 54.5189, 18.5305),
        new("Wrocław", 51.1079, 17.0385),
        new("Poznań", 52.4064, 16.9252),
        new("Katowice", 50.2649, 19.0238),
        new("Łódź", 51.7592, 19.4560),
        new("Szczecin", 53.4285, 14.5528),
        new("Lublin", 51.2465, 22.5684),
        new("Białystok", 53.1325, 23.1688),
        new("Rzeszów", 50.0412, 21.9991),
        new("Zakopane", 49.2992, 19.9496),
        new("Bydgoszcz", 53.1235, 18.0084),
        new("Toruń", 53.0138, 18.5984),
        new("Olsztyn", 53.7784, 20.4801),
        new("Kielce", 50.8661, 20.6286),
        new("Opole", 50.6751, 17.9213),
        new("Zielona Góra", 51.9356, 15.5062),
    ];

    public GiosSerwis()
    {
        var zapisanaNazwa = Preferences.Default.Get(KluczWybraneMiasto, string.Empty);
        _wybraneMiasto = DostepneMiasta.FirstOrDefault(m => m.Nazwa == zapisanaNazwa) ?? DostepneMiasta[0];
        OstatniaStacja = WczytajZPreferences<DopasowanaStacjaGios>(KluczOstatniaStacja);
        _cacheStacji = WczytajZPreferences<List<StacjaGios>>(KluczListaStacji);
    }

    private WyborMiasta _wybraneMiasto;

    public WyborMiasta WybraneMiasto
    {
        get => _wybraneMiasto;
        set
        {
            if (value is null || _wybraneMiasto == value)
            {
                return;
            }

            _wybraneMiasto = value;
            try
            {
                Preferences.Default.Set(KluczWybraneMiasto, value.Nazwa);
            }
            catch
            {
            }
        }
    }

    public DopasowanaStacjaGios? OstatniaStacja { get; private set; }

    public async Task<DopasowanaStacjaGios?> ZnajdzNajblizszaStacjeIPobierzIndeksAsync(
        double szerokosc,
        double dlugosc,
        CancellationToken cancellationToken = default)
    {
        var stacje = await PobierzListeStacjiAsync(cancellationToken);
        if (stacje.Count == 0)
        {
            return null;
        }

        StacjaGios? najblizsza = null;
        double najblizszaLat = 0;
        double najblizszaLon = 0;
        var minOdleglosc = double.MaxValue;

        foreach (var stacja in stacje)
        {
            if (!double.TryParse(stacja.SzerokoscTekst, NumberStyles.Float, CultureInfo.InvariantCulture, out var sLat)
                || !double.TryParse(stacja.DlugoscTekst, NumberStyles.Float, CultureInfo.InvariantCulture, out var sLon))
            {
                continue;
            }

            var dystans = ObliczOdlegloscKm(szerokosc, dlugosc, sLat, sLon);
            if (dystans < minOdleglosc)
            {
                minOdleglosc = dystans;
                najblizsza = stacja;
                najblizszaLat = sLat;
                najblizszaLon = sLon;
            }
        }

        if (najblizsza is null)
        {
            return null;
        }

        var indeks = await PobierzIndeksStacjiAsync(najblizsza.Id, cancellationToken);

        var wynik = new DopasowanaStacjaGios(
            Id: najblizsza.Id,
            Nazwa: string.IsNullOrWhiteSpace(najblizsza.Nazwa) ? $"Stacja #{najblizsza.Id}" : najblizsza.Nazwa,
            Miasto: najblizsza.Miasto ?? string.Empty,
            Ulica: najblizsza.Ulica,
            Szerokosc: najblizszaLat,
            Dlugosc: najblizszaLon,
            OdlegloscKm: minOdleglosc,
            Indeks: indeks);

        OstatniaStacja = wynik;
        ZapiszDoPreferences(KluczOstatniaStacja, wynik);
        return wynik;
    }

    public DopasowanaStacjaGios? UzyjCacheStacjiOffline()
    {
        OstatniaStacja ??= WczytajZPreferences<DopasowanaStacjaGios>(KluczOstatniaStacja);
        return OstatniaStacja;
    }

    private async Task<List<StacjaGios>> PobierzListeStacjiAsync(CancellationToken cancellationToken)
    {
        if (_cacheStacji is { Count: > 0 })
        {
            return _cacheStacji;
        }

        try
        {
            var odpowiedz = await _http.GetFromJsonAsync<OdpowiedzStacjeGios>(
                "pjp-api/v1/rest/station/findAll?size=500",
                cancellationToken);

            if (odpowiedz?.Stacje is { Count: > 0 })
            {
                _cacheStacji = odpowiedz.Stacje;
                ZapiszDoPreferences(KluczListaStacji, _cacheStacji);
                return _cacheStacji;
            }
        }
        catch
        {
        }

        _cacheStacji = WczytajZPreferences<List<StacjaGios>>(KluczListaStacji) ?? [];
        return _cacheStacji;
    }

    private async Task<IndeksGiosSzczegoly?> PobierzIndeksStacjiAsync(int idStacji, CancellationToken cancellationToken)
    {
        try
        {
            var odpowiedz = await _http.GetFromJsonAsync<OdpowiedzIndeksGios>(
                $"pjp-api/v1/rest/aqindex/getIndex/{idStacji}",
                cancellationToken);

            return odpowiedz?.Indeks;
        }
        catch
        {
            return null;
        }
    }

    public static double ObliczOdlegloscKm(double lat1, double lon1, double lat2, double lon2)
    {
        const double promienZiemiKm = 6371.0;
        var dLat = StopnieNaRadiany(lat2 - lat1);
        var dLon = StopnieNaRadiany(lon2 - lon1);
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2)
                + Math.Cos(StopnieNaRadiany(lat1)) * Math.Cos(StopnieNaRadiany(lat2))
                * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return promienZiemiKm * c;
    }

    private static double StopnieNaRadiany(double stopnie) => stopnie * Math.PI / 180.0;

    private static void ZapiszDoPreferences<T>(string klucz, T wartosc)
    {
        try
        {
            var json = JsonSerializer.Serialize(wartosc);
            Preferences.Default.Set(klucz, json);
        }
        catch
        {
        }
    }

    private static T? WczytajZPreferences<T>(string klucz)
    {
        try
        {
            var json = Preferences.Default.Get(klucz, string.Empty);
            if (string.IsNullOrWhiteSpace(json))
            {
                return default;
            }

            return JsonSerializer.Deserialize<T>(json);
        }
        catch
        {
            return default;
        }
    }
}
