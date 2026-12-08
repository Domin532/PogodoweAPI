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
    private bool _czyPobranoPrzyStarcie;

    public MainViewModel(PowietrzeSerwis serwis)
    {
        _serwis = serwis;
        UstawDomyslneOceny();
    }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(OdswiezCommand))]
    private bool _isBusy;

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
    private string _ogolnaRada = "Pobieramy aktualne pomiary jakości powietrza dla Krakowa.";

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

    public async Task ZaladujPrzyWejsciuAsync()
    {
        if (!_czyPobranoPrzyStarcie)
        {
            _czyPobranoPrzyStarcie = true;
            await OdswiezAsync();
        }
        else if (_serwis.OstatnieDane?.Teraz is not null)
        {
            ZastosujDane(_serwis.OstatnieDane.Teraz);
        }
    }

    [RelayCommand(CanExecute = nameof(MoznaPobrac))]
    private async Task OdswiezAsync()
    {
        KomunikatBledu = string.Empty;
        CzyJestBlad = false;

        if (Connectivity.Current.NetworkAccess != NetworkAccess.Internet)
        {
            KomunikatBledu = "Brak internetu. Włącz Wi-Fi lub transmisję danych i kliknij „Odśwież”.";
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

            ZastosujDane(dane.Teraz);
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
            KomunikatBledu = "Nie udało się odczytać danych z API (nieprawidłowy format JSON).";
            CzyJestBlad = true;
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private static Task PrzejdzDoCoToZnaczyAsync() =>
        Shell.Current.GoToAsync("//CoToZnaczyPage");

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
