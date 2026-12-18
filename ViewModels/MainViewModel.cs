using System.Collections.ObjectModel;
using System.Globalization;
using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Maui.Graphics;
using PogodoweAPI.Models;
using PogodoweAPI.Services;

namespace PogodoweAPI.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly PowietrzeSerwis _serwis;
    private readonly LokalizacjaSerwis _lokalizacjaSerwis;
    private readonly GiosSerwis _giosSerwis;
    private bool _czyPobranoPrzyStarcie;
    private bool _czyInicjalizacja = true;

    public MainViewModel(PowietrzeSerwis serwis, LokalizacjaSerwis lokalizacjaSerwis, GiosSerwis giosSerwis)
    {
        _serwis = serwis;
        _lokalizacjaSerwis = lokalizacjaSerwis;
        _giosSerwis = giosSerwis;
        _wybraneMiasto = _giosSerwis.WybraneMiasto;
        _czyInicjalizacja = false;
        UstawDomyslneOceny();
    }

    public IReadOnlyList<WyborMiasta> DostepneMiasta => GiosSerwis.DostepneMiasta;

    public ObservableCollection<WierszPrognozyGodzinowej> PrognozaGodzinowa { get; } = [];

    [ObservableProperty]
    private WyborMiasta _wybraneMiasto;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(OdswiezCommand))]
    [NotifyPropertyChangedFor(nameof(CzyPokazacKoloLadowania))]
    private bool _isBusy;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CzyPokazacKoloLadowania))]
    private bool _isRefreshing;

    public bool CzyPokazacKoloLadowania => IsBusy && !IsRefreshing;

    [ObservableProperty]
    private string _etykietaLokalizacji = "Kraków (50.06°N, 19.94°E)";

    [ObservableProperty]
    private string _komunikatLokalizacji = string.Empty;

    [ObservableProperty]
    private bool _czyPokazacKomunikatLokalizacji;

    [ObservableProperty]
    private bool _czyPokazacStacjeGios;

    [ObservableProperty]
    private string _nazwaStacjiGios = string.Empty;

    [ObservableProperty]
    private string _szczegolyStacjiGios = string.Empty;

    [ObservableProperty]
    private string _indeksGiosKategoria = "Brak indeksu";

    [ObservableProperty]
    private string _indeksGiosSkladniki = string.Empty;

    [ObservableProperty]
    private Color _indeksGiosKolor = Color.FromArgb("#475569");

    [ObservableProperty]
    private Color _indeksGiosTlo = Color.FromArgb("#F1F5F9");

    [ObservableProperty]
    private bool _czyDaneOffline;

    [ObservableProperty]
    private string _informacjaOffline = string.Empty;

    [ObservableProperty]
    private double? _pm10;

    [ObservableProperty]
    private double? _pm25;

    [ObservableProperty]
    private double? _uvIndex;

    [ObservableProperty]
    private double? _europeanAqi;

    [ObservableProperty]
    private string _pm10Tekst = "—";

    [ObservableProperty]
    private string _pm25Tekst = "—";

    [ObservableProperty]
    private string _uvTekst = "—";

    [ObservableProperty]
    private string _eaqiTekst = "—";

    [ObservableProperty]
    private string _czasPomiaru = "Oczekiwanie na pomiar...";

    [ObservableProperty]
    private string _komunikatBledu = string.Empty;

    [ObservableProperty]
    private bool _czyJestBlad;

    [ObservableProperty]
    private string _ogolnyStatus = "Oczekiwanie na dane";

    [ObservableProperty]
    private string _ogolnaRada = "Pobieramy aktualne pomiary jakości powietrza dla Twojej lokalizacji.";

    [ObservableProperty]
    private Color _ogolnyKolor = Color.FromArgb("#475569");

    [ObservableProperty]
    private Color _ogolneTlo = Color.FromArgb("#F1F5F9");

    [ObservableProperty]
    private string _pm10Status = "Brak danych";

    [ObservableProperty]
    private Color _pm10Kolor = Color.FromArgb("#475569");

    [ObservableProperty]
    private Color _pm10Tlo = Color.FromArgb("#F1F5F9");

    [ObservableProperty]
    private string _pm25Status = "Brak danych";

    [ObservableProperty]
    private Color _pm25Kolor = Color.FromArgb("#475569");

    [ObservableProperty]
    private Color _pm25Tlo = Color.FromArgb("#F1F5F9");

    [ObservableProperty]
    private string _uvStatus = "Brak danych";

    [ObservableProperty]
    private Color _uvKolor = Color.FromArgb("#475569");

    [ObservableProperty]
    private Color _uvTlo = Color.FromArgb("#F1F5F9");

    [ObservableProperty]
    private string _eaqiStatus = "Brak danych";

    [ObservableProperty]
    private Color _eaqiKolor = Color.FromArgb("#475569");

    [ObservableProperty]
    private Color _eaqiTlo = Color.FromArgb("#F1F5F9");

    private bool MoznaPobrac() => !IsBusy;

    partial void OnWybraneMiastoChanged(WyborMiasta value)
    {
        if (_czyInicjalizacja || value is null)
        {
            return;
        }

        _giosSerwis.WybraneMiasto = value;
        if (_czyPobranoPrzyStarcie && !IsBusy)
        {
            _ = PobierzDaneCoreAsync();
        }
    }

    public async Task ZaladujPrzyWejsciuAsync()
    {
        if (!_czyPobranoPrzyStarcie)
        {
            _czyPobranoPrzyStarcie = true;
            await PobierzDaneCoreAsync();
        }
        else if (_serwis.OstatnieDane?.Teraz is not null)
        {
            ZastosujOdpowiedz(_serwis.OstatnieDane, _serwis.OstatniZapis?.EtykietaLokalizacji);
            ZastosujStacjeGios(_giosSerwis.OstatniaStacja);
            ZsynchronizujStatusCacheILokalizacji();
            if (!_serwis.CzyOstatnieDaneZCache)
            {
                KomunikatBledu = string.Empty;
                CzyJestBlad = false;
            }
        }
    }

    [RelayCommand(CanExecute = nameof(MoznaPobrac))]
    private Task OdswiezAsync() => PobierzDaneCoreAsync();

    [RelayCommand]
    private async Task PociagnijOdswiezAsync()
    {
        if (IsBusy)
        {
            IsRefreshing = false;
            return;
        }

        try
        {
            await PobierzDaneCoreAsync();
        }
        finally
        {
            IsRefreshing = false;
        }
    }

    private async Task PobierzDaneCoreAsync()
    {
        KomunikatBledu = string.Empty;
        CzyJestBlad = false;

        if (Connectivity.Current.NetworkAccess != NetworkAccess.Internet)
        {
            PokazBladIOpcjonalnyCache("Brak internetu. Włącz Wi-Fi lub transmisję danych i pociągnij w dół albo kliknij „Odśwież”.");
            return;
        }

        IsBusy = true;
        try
        {
            var lokalizacja = await _lokalizacjaSerwis.PobierzDlaWyboruAsync(_giosSerwis.WybraneMiasto);
            _serwis.OstatniKomunikatLokalizacji = lokalizacja.KomunikatLokalizacji;
            UstawKomunikatLokalizacji(lokalizacja.KomunikatLokalizacji);

            var stacja = await _giosSerwis.ZnajdzNajblizszaStacjeIPobierzIndeksAsync(
                lokalizacja.Szerokosc,
                lokalizacja.Dlugosc);

            ZastosujStacjeGios(stacja);

            var szerokoscDocelowa = stacja?.Szerokosc ?? lokalizacja.Szerokosc;
            var dlugoscDocelowa = stacja?.Dlugosc ?? lokalizacja.Dlugosc;
            var etykietaDocelowa = stacja is not null
                ? $"Stacja GIOŚ: {stacja.Nazwa}"
                : lokalizacja.Etykieta;

            EtykietaLokalizacji = etykietaDocelowa;

            var dane = await _serwis.PobierzAsync(
                szerokoscDocelowa,
                dlugoscDocelowa,
                etykietaDocelowa);

            if (dane?.Teraz is null)
            {
                PokazBladIOpcjonalnyCache("Serwer Open-Meteo zwrócił pustą odpowiedź.");
                return;
            }

            CzyDaneOffline = false;
            InformacjaOffline = string.Empty;
            ZastosujOdpowiedz(dane, etykietaDocelowa);
        }
        catch (HttpRequestException)
        {
            PokazBladIOpcjonalnyCache("Błąd połączenia lub serwera Open-Meteo. Spróbuj ponownie za chwilę.");
        }
        catch (TaskCanceledException)
        {
            PokazBladIOpcjonalnyCache("Przekroczono czas oczekiwania na odpowiedź serwera (Timeout 10 s).");
        }
        catch (JsonException)
        {
            PokazBladIOpcjonalnyCache("Nie udało się odczytać danych z API (nieprawidłowy format JSON).");
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void PokazBladIOpcjonalnyCache(string komunikatBledu)
    {
        KomunikatBledu = komunikatBledu;
        CzyJestBlad = true;

        ZastosujStacjeGios(_giosSerwis.UzyjCacheStacjiOffline());

        var cache = _serwis.UzyjCacheOffline();
        if (cache?.Odpowiedz.Teraz is not null)
        {
            ZastosujOdpowiedz(cache.Odpowiedz, cache.EtykietaLokalizacji);
            UstawBanerOffline(cache.ZapisanoUtc);
        }
    }

    private void ZastosujStacjeGios(DopasowanaStacjaGios? stacja)
    {
        if (stacja is null)
        {
            CzyPokazacStacjeGios = false;
            return;
        }

        var pl = CultureInfo.GetCultureInfo("pl-PL");
        CzyPokazacStacjeGios = true;
        NazwaStacjiGios = stacja.Nazwa;

        var dystansTekst = $"{stacja.OdlegloscKm.ToString("0.0", pl)} km";
        var adres = string.IsNullOrWhiteSpace(stacja.Ulica)
            ? stacja.Miasto
            : $"{stacja.Miasto}, {stacja.Ulica}";
        SzczegolyStacjiGios = $"{adres} • {dystansTekst} od wybranego punktu (ID: {stacja.Id})";

        var ocenaGios = NormyPowietrza.OcenIndeksGios(
            stacja.Indeks?.WartoscIndeksu,
            stacja.Indeks?.NazwaKategorii);

        IndeksGiosKategoria = $"GIOŚ: {ocenaGios.Poziom}";
        IndeksGiosKolor = ocenaGios.KolorAkcentu;
        IndeksGiosTlo = ocenaGios.KolorTlaKarty;

        var czesci = new List<string>();
        if (!string.IsNullOrWhiteSpace(stacja.Indeks?.KategoriaPm10))
        {
            czesci.Add($"PM10: {stacja.Indeks.KategoriaPm10}");
        }

        if (!string.IsNullOrWhiteSpace(stacja.Indeks?.KategoriaPm25))
        {
            czesci.Add($"PM2.5: {stacja.Indeks.KategoriaPm25}");
        }

        if (!string.IsNullOrWhiteSpace(stacja.Indeks?.KategoriaNo2))
        {
            czesci.Add($"NO2: {stacja.Indeks.KategoriaNo2}");
        }

        IndeksGiosSkladniki = czesci.Count > 0
            ? string.Join(" • ", czesci)
            : "Pomiary PM10, PM2.5, UV i prognoza poniżej pobrane dokładnie dla współrzędnych tej stacji.";
    }

    private void ZsynchronizujStatusCacheILokalizacji()
    {
        UstawKomunikatLokalizacji(_serwis.OstatniKomunikatLokalizacji);

        if (_serwis.CzyOstatnieDaneZCache && _serwis.OstatniZapis is not null)
        {
            UstawBanerOffline(_serwis.OstatniZapis.ZapisanoUtc);
        }
        else
        {
            CzyDaneOffline = false;
            InformacjaOffline = string.Empty;
        }
    }

    private void UstawBanerOffline(DateTime zapisanoUtc)
    {
        var pl = CultureInfo.GetCultureInfo("pl-PL");
        var czasLokalny = zapisanoUtc.ToLocalTime().ToString("dd.MM.yyyy, HH:mm", pl);
        CzyDaneOffline = true;
        InformacjaOffline = $"Tryb offline — wyświetlane dane są nieaktualne (ostatni zapis: {czasLokalny}).";
    }

    private void UstawKomunikatLokalizacji(string? komunikat)
    {
        KomunikatLokalizacji = komunikat ?? string.Empty;
        CzyPokazacKomunikatLokalizacji = !string.IsNullOrWhiteSpace(komunikat);
    }

    [RelayCommand]
    private static Task PrzejdzDoCoToZnaczyAsync() =>
        Shell.Current.GoToAsync("//CoToZnaczyPage");

    private void ZastosujOdpowiedz(OdpowiedzPowietrze odpowiedz, string? etykietaLokalizacji)
    {
        if (!string.IsNullOrWhiteSpace(etykietaLokalizacji))
        {
            EtykietaLokalizacji = etykietaLokalizacji;
        }

        if (odpowiedz.Teraz is not null)
        {
            ZastosujDane(odpowiedz.Teraz);
        }

        ZbudujPrognozeGodzinowa(odpowiedz.Godzinowo, odpowiedz.Teraz?.Time);
    }

    private void ZastosujDane(PowietrzeTeraz teraz)
    {
        var pl = CultureInfo.GetCultureInfo("pl-PL");

        Pm10 = teraz.Pm10;
        Pm25 = teraz.Pm25;
        UvIndex = teraz.UvIndex;
        EuropeanAqi = teraz.EuropeanAqi;

        Pm10Tekst = teraz.Pm10.HasValue ? $"{teraz.Pm10.Value.ToString("0.0", pl)} µg/m³" : "Brak";
        Pm25Tekst = teraz.Pm25.HasValue ? $"{teraz.Pm25.Value.ToString("0.0", pl)} µg/m³" : "Brak";
        UvTekst = teraz.UvIndex.HasValue ? teraz.UvIndex.Value.ToString("0.0", pl) : "Brak";
        EaqiTekst = teraz.EuropeanAqi.HasValue ? teraz.EuropeanAqi.Value.ToString("0", pl) : "Brak";

        CzasPomiaru = FormatujCzas(teraz.Time);

        var ocenaOgolna = NormyPowietrza.OcenOgolnie(teraz);
        OgolnyStatus = ocenaOgolna.Poziom;
        OgolnaRada = ocenaOgolna.Rada;
        OgolnyKolor = ocenaOgolna.KolorAkcentu;
        OgolneTlo = ocenaOgolna.KolorTlaKarty;

        var ocenaPm10 = NormyPowietrza.OcenPm10(teraz.Pm10);
        Pm10Status = ocenaPm10.Poziom;
        Pm10Kolor = ocenaPm10.KolorAkcentu;
        Pm10Tlo = ocenaPm10.KolorTlaKarty;

        var ocenaPm25 = NormyPowietrza.OcenPm25(teraz.Pm25);
        Pm25Status = ocenaPm25.Poziom;
        Pm25Kolor = ocenaPm25.KolorAkcentu;
        Pm25Tlo = ocenaPm25.KolorTlaKarty;

        var ocenaUv = NormyPowietrza.OcenUv(teraz.UvIndex);
        UvStatus = ocenaUv.Poziom;
        UvKolor = ocenaUv.KolorAkcentu;
        UvTlo = ocenaUv.KolorTlaKarty;

        var ocenaEaqi = NormyPowietrza.OcenEaqi(teraz.EuropeanAqi);
        EaqiStatus = ocenaEaqi.Poziom;
        EaqiKolor = ocenaEaqi.KolorAkcentu;
        EaqiTlo = ocenaEaqi.KolorTlaKarty;
    }

    private void ZbudujPrognozeGodzinowa(PowietrzeGodzinowo? godzinowo, string? czasTeraz)
    {
        PrognozaGodzinowa.Clear();

        var czasy = godzinowo?.Czasy;
        if (czasy is null || czasy.Count == 0)
        {
            return;
        }

        var pl = CultureInfo.GetCultureInfo("pl-PL");
        var indeksStart = WyznaczIndeksStartowy(czasy, czasTeraz);
        const int maksGodzin = 12;

        for (var i = indeksStart; i < czasy.Count && PrognozaGodzinowa.Count < maksGodzin; i++)
        {
            var pm10 = PobierzElement(godzinowo?.Pm10, i);
            var pm25 = PobierzElement(godzinowo?.Pm25, i);
            var uv = PobierzElement(godzinowo?.UvIndex, i);

            var ocena = NormyPowietrza.OcenPm10(pm10);
            var krotkiStatus = SkrocStatus(pm10);

            PrognozaGodzinowa.Add(new WierszPrognozyGodzinowej(
                Godzina: FormatujGodzine(czasy[i]),
                Pm10Tekst: pm10.HasValue ? $"PM10: {pm10.Value.ToString("0.0", pl)}" : "PM10: —",
                Pm25Tekst: pm25.HasValue ? $"PM2.5: {pm25.Value.ToString("0.0", pl)}" : "PM2.5: —",
                UvTekst: uv.HasValue ? $"UV: {uv.Value.ToString("0.0", pl)}" : "UV: —",
                StatusTekst: krotkiStatus,
                KolorAkcentu: ocena.KolorAkcentu,
                KolorTla: ocena.KolorTlaKarty));
        }
    }

    private static int WyznaczIndeksStartowy(List<string> czasy, string? czasTeraz)
    {
        if (DateTime.TryParse(czasTeraz, CultureInfo.InvariantCulture, DateTimeStyles.None, out var teraz))
        {
            var terazPelnaGodzina = new DateTime(teraz.Year, teraz.Month, teraz.Day, teraz.Hour, 0, 0);
            for (var i = 0; i < czasy.Count; i++)
            {
                if (DateTime.TryParse(czasy[i], CultureInfo.InvariantCulture, DateTimeStyles.None, out var godzina)
                    && godzina >= terazPelnaGodzina)
                {
                    return i;
                }
            }
        }

        return 0;
    }

    private static double? PobierzElement(List<double?>? lista, int indeks) =>
        lista is not null && indeks < lista.Count ? lista[indeks] : null;

    private static string SkrocStatus(double? pm10)
    {
        if (!pm10.HasValue)
        {
            return "Brak";
        }

        if (pm10.Value <= NormyPowietrza.ProgPm10Dobry)
        {
            return "Dobry";
        }

        if (pm10.Value <= NormyPowietrza.ProgPm10NormaDobowa)
        {
            return "Umiark.";
        }

        return "Alarm";
    }

    private static string FormatujGodzine(string? surowyCzas)
    {
        if (DateTime.TryParse(surowyCzas, CultureInfo.InvariantCulture, DateTimeStyles.None, out var data))
        {
            return data.ToString("HH:mm", CultureInfo.GetCultureInfo("pl-PL"));
        }

        return surowyCzas ?? "—";
    }

    private void UstawDomyslneOceny()
    {
        var puste = NormyPowietrza.OcenOgolnie(null);
        OgolnyStatus = puste.Poziom;
        OgolnaRada = puste.Rada;
        OgolnyKolor = puste.KolorAkcentu;
        OgolneTlo = puste.KolorTlaKarty;
    }

    internal static string FormatujCzas(string? surowyCzas)
    {
        if (string.IsNullOrWhiteSpace(surowyCzas))
        {
            return "Brak znacznika czasu";
        }

        if (DateTime.TryParse(
                surowyCzas,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var data))
        {
            return data.ToString("dd.MM.yyyy, HH:mm", CultureInfo.GetCultureInfo("pl-PL"));
        }

        return surowyCzas;
    }
}
