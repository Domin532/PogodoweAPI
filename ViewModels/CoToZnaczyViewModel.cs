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

    public CoToZnaczyViewModel(PowietrzeSerwis serwis)
    {
        _serwis = serwis;
        ZastosujOceny(null);
    }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(OdswiezCommand))]
    private bool _isBusy;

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
            KomunikatBledu = string.Empty;
            CzyJestBlad = false;
            ZastosujOceny(_serwis.OstatnieDane.Teraz);
            return;
        }

        await OdswiezAsync();
    }

    [RelayCommand(CanExecute = nameof(MoznaPobrac))]
    private async Task OdswiezAsync()
    {
        KomunikatBledu = string.Empty;
        CzyJestBlad = false;

        if (Connectivity.Current.NetworkAccess != NetworkAccess.Internet)
        {
            KomunikatBledu = "Brak internetu. Nie można odświeżyć oceny jakości powietrza.";
            CzyJestBlad = true;
            return;
        }

        IsBusy = true;
        try
        {
            var dane = await _serwis.PobierzAsync();
            if (dane?.Teraz is null)
            {
                KomunikatBledu = "Serwer Open-Meteo zwrócił pustą odpowiedź.";
                CzyJestBlad = true;
                return;
            }

            ZastosujOceny(dane.Teraz);
        }
        catch (HttpRequestException)
        {
            KomunikatBledu = "Błąd połączenia lub serwera Open-Meteo. Spróbuj ponownie za chwilę.";
            CzyJestBlad = true;
        }
        catch (TaskCanceledException)
        {
            KomunikatBledu = "Przekroczono czas oczekiwania na odpowiedź serwera (Timeout 10 s).";
            CzyJestBlad = true;
        }
        catch (JsonException)
        {
            KomunikatBledu = "Nie udało się odczytać danych z API (błąd formatu JSON).";
            CzyJestBlad = true;
        }
        finally
        {
            IsBusy = false;
        }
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
