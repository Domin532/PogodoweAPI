using System.Globalization;
using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Maui.Graphics;
using PogodoweAPI.Models;
using PogodoweAPI.Services;

namespace PogodoweAPI.ViewModels;

public partial class CoToZnaczyViewModel : ObservableObject
{
    private readonly PowietrzeSerwis _serwis;
    private readonly LokalizacjaSerwis _lokalizacjaSerwis;
    private readonly GiosSerwis _giosSerwis;

    public CoToZnaczyViewModel(PowietrzeSerwis serwis, LokalizacjaSerwis lokalizacjaSerwis, GiosSerwis giosSerwis)
    {
        _serwis = serwis;
        _lokalizacjaSerwis = lokalizacjaSerwis;
        _giosSerwis = giosSerwis;
        ZastosujOceny(null);
    }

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
    private bool _czyDaneOffline;

    [ObservableProperty]
    private string _informacjaOffline = string.Empty;

    [ObservableProperty]
    private string _czasPomiaru = "Brak pomiaru";

    [ObservableProperty]
    private string _komunikatBledu = string.Empty;

    [ObservableProperty]
    private bool _czyJestBlad;

    [ObservableProperty]
    private string _ogolnyPoziom = string.Empty;

    [ObservableProperty]
    private string _ogolnaRada = string.Empty;

    [ObservableProperty]
    private Color _ogolnyKolor = Color.FromArgb("#475569");

    [ObservableProperty]
    private Color _ogolneTlo = Color.FromArgb("#F1F5F9");

    [ObservableProperty]
    private string _pm10Wartosc = "—";

    [ObservableProperty]
    private string _pm10Poziom = string.Empty;

    [ObservableProperty]
    private string _pm10Rada = string.Empty;

    [ObservableProperty]
    private string _pm10Norma = string.Empty;

    [ObservableProperty]
    private Color _pm10Kolor = Color.FromArgb("#475569");

    [ObservableProperty]
    private Color _pm10Tlo = Color.FromArgb("#F1F5F9");

    [ObservableProperty]
    private string _pm25Wartosc = "—";

    [ObservableProperty]
    private string _pm25Poziom = string.Empty;

    [ObservableProperty]
    private string _pm25Rada = string.Empty;

    [ObservableProperty]
    private string _pm25Norma = string.Empty;

    [ObservableProperty]
    private Color _pm25Kolor = Color.FromArgb("#475569");

    [ObservableProperty]
    private Color _pm25Tlo = Color.FromArgb("#F1F5F9");

    [ObservableProperty]
    private string _uvWartosc = "—";

    [ObservableProperty]
    private string _uvPoziom = string.Empty;

    [ObservableProperty]
    private string _uvRada = string.Empty;

    [ObservableProperty]
    private string _uvNorma = string.Empty;

    [ObservableProperty]
    private Color _uvKolor = Color.FromArgb("#475569");

    [ObservableProperty]
    private Color _uvTlo = Color.FromArgb("#F1F5F9");

    [ObservableProperty]
    private string _eaqiWartosc = "—";

    [ObservableProperty]
    private string _eaqiPoziom = string.Empty;

    [ObservableProperty]
    private string _eaqiRada = string.Empty;

    [ObservableProperty]
    private string _eaqiNorma = string.Empty;

    [ObservableProperty]
    private Color _eaqiKolor = Color.FromArgb("#475569");

    [ObservableProperty]
    private Color _eaqiTlo = Color.FromArgb("#F1F5F9");

    private bool MoznaPobrac() => !IsBusy;

    public async Task ZaladujZSerwisuAsync()
    {
        if (_serwis.OstatnieDane?.Teraz is not null)
        {
            if (!string.IsNullOrWhiteSpace(_serwis.OstatniZapis?.EtykietaLokalizacji))
            {
                EtykietaLokalizacji = _serwis.OstatniZapis.EtykietaLokalizacji;
            }

            if (_serwis.CzyOstatnieDaneZCache && _serwis.OstatniZapis is not null)
            {
                UstawBanerOffline(_serwis.OstatniZapis.ZapisanoUtc);
            }
            else
            {
                CzyDaneOffline = false;
                InformacjaOffline = string.Empty;
                KomunikatBledu = string.Empty;
                CzyJestBlad = false;
            }

            ZastosujOceny(_serwis.OstatnieDane.Teraz);
            return;
        }

        await PobierzDaneCoreAsync();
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
            PokazBladIOpcjonalnyCache("Brak internetu. Nie można odświeżyć oceny jakości powietrza.");
            return;
        }

        IsBusy = true;
        try
        {
            var lokalizacja = await _lokalizacjaSerwis.PobierzDlaWyboruAsync(_giosSerwis.WybraneMiasto);
            _serwis.OstatniKomunikatLokalizacji = lokalizacja.KomunikatLokalizacji;

            var stacja = await _giosSerwis.ZnajdzNajblizszaStacjeIPobierzIndeksAsync(
                lokalizacja.Szerokosc,
                lokalizacja.Dlugosc);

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
            ZastosujOceny(dane.Teraz);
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
            PokazBladIOpcjonalnyCache("Nie udało się odczytać danych z API (błąd formatu JSON).");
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

        var cache = _serwis.UzyjCacheOffline();
        if (cache?.Odpowiedz.Teraz is not null)
        {
            EtykietaLokalizacji = cache.EtykietaLokalizacji;
            UstawBanerOffline(cache.ZapisanoUtc);
            ZastosujOceny(cache.Odpowiedz.Teraz);
        }
    }

    private void UstawBanerOffline(DateTime zapisanoUtc)
    {
        var pl = CultureInfo.GetCultureInfo("pl-PL");
        var czasLokalny = zapisanoUtc.ToLocalTime().ToString("dd.MM.yyyy, HH:mm", pl);
        CzyDaneOffline = true;
        InformacjaOffline = $"Tryb offline — wyświetlane dane są nieaktualne (ostatni zapis: {czasLokalny}).";
    }

    private void ZastosujOceny(PowietrzeTeraz? teraz)
    {
        var pl = CultureInfo.GetCultureInfo("pl-PL");

        CzasPomiaru = teraz is null ? "Brak pobranych pomiarów" : MainViewModel.FormatujCzas(teraz.Time);

        var ogolna = NormyPowietrza.OcenOgolnie(teraz);
        OgolnyPoziom = ogolna.Poziom;
        OgolnaRada = ogolna.Rada;
        OgolnyKolor = ogolna.KolorAkcentu;
        OgolneTlo = ogolna.KolorTlaKarty;

        Pm10Wartosc = teraz?.Pm10.HasValue == true
            ? $"{teraz.Pm10.Value.ToString("0.0", pl)} µg/m³"
            : "—";
        var ocenaPm10 = NormyPowietrza.OcenPm10(teraz?.Pm10);
        Pm10Poziom = ocenaPm10.Poziom;
        Pm10Rada = ocenaPm10.Rada;
        Pm10Norma = ocenaPm10.ZrodloNormy;
        Pm10Kolor = ocenaPm10.KolorAkcentu;
        Pm10Tlo = ocenaPm10.KolorTlaKarty;

        Pm25Wartosc = teraz?.Pm25.HasValue == true
            ? $"{teraz.Pm25.Value.ToString("0.0", pl)} µg/m³"
            : "—";
        var ocenaPm25 = NormyPowietrza.OcenPm25(teraz?.Pm25);
        Pm25Poziom = ocenaPm25.Poziom;
        Pm25Rada = ocenaPm25.Rada;
        Pm25Norma = ocenaPm25.ZrodloNormy;
        Pm25Kolor = ocenaPm25.KolorAkcentu;
        Pm25Tlo = ocenaPm25.KolorTlaKarty;

        UvWartosc = teraz?.UvIndex.HasValue == true
            ? teraz.UvIndex.Value.ToString("0.0", pl)
            : "—";
        var ocenaUv = NormyPowietrza.OcenUv(teraz?.UvIndex);
        UvPoziom = ocenaUv.Poziom;
        UvRada = ocenaUv.Rada;
        UvNorma = ocenaUv.ZrodloNormy;
        UvKolor = ocenaUv.KolorAkcentu;
        UvTlo = ocenaUv.KolorTlaKarty;

        EaqiWartosc = teraz?.EuropeanAqi.HasValue == true
            ? teraz.EuropeanAqi.Value.ToString("0", pl)
            : "—";
        var ocenaEaqi = NormyPowietrza.OcenEaqi(teraz?.EuropeanAqi);
        EaqiPoziom = ocenaEaqi.Poziom;
        EaqiRada = ocenaEaqi.Rada;
        EaqiNorma = ocenaEaqi.ZrodloNormy;
        EaqiKolor = ocenaEaqi.KolorAkcentu;
        EaqiTlo = ocenaEaqi.KolorTlaKarty;
    }
}
