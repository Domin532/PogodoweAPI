using System.Collections.ObjectModel;
using System.Globalization;
using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Maui.Graphics;
using PogodoweAPI.Models;
using PogodoweAPI.Services;

namespace PogodoweAPI.ViewModels;

public partial class PogodaViewModel : ObservableObject
{
    private readonly PogodaSerwis _serwis;
    private readonly LokalizacjaSerwis _lokalizacjaSerwis;
    private readonly GiosSerwis _giosSerwis;
    private bool _czyPobranoPrzyStarcie;
    private string? _ostatnieZaladowaneMiasto;
    private OdpowiedzPogoda? _biezacaOdpowiedz;

    public PogodaViewModel(PogodaSerwis serwis, LokalizacjaSerwis lokalizacjaSerwis, GiosSerwis giosSerwis)
    {
        _serwis = serwis;
        _lokalizacjaSerwis = lokalizacjaSerwis;
        _giosSerwis = giosSerwis;
        ZastosujDomyslneOceny();
    }

    public ObservableCollection<WierszPogodyGodzinowej> PrognozaGodzinowa { get; } = [];

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(OdswiezCommand))]
    [NotifyPropertyChangedFor(nameof(CzyPokazacKoloLadowania))]
    private bool _isBusy;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CzyPokazacKoloLadowania))]
    private bool _isRefreshing;

    public bool CzyPokazacKoloLadowania => IsBusy && !IsRefreshing;

    [ObservableProperty]
    private bool _czyFahrenheit;

    [ObservableProperty]
    private string _tekstPrzyciskuJednostek = "Przełącz na °F";

    [ObservableProperty]
    private string _etykietaLokalizacji = "Kraków (50.06°N, 19.94°E)";

    [ObservableProperty]
    private string _komunikatLokalizacji = string.Empty;

    [ObservableProperty]
    private bool _czyPokazacKomunikatLokalizacji;

    [ObservableProperty]
    private bool _czyDaneOffline;

    [ObservableProperty]
    private string _informacjaOffline = string.Empty;

    [ObservableProperty]
    private string _czasPomiaru = "Oczekiwanie na pomiar...";

    [ObservableProperty]
    private string _komunikatBledu = string.Empty;

    [ObservableProperty]
    private bool _czyJestBlad;

    [ObservableProperty]
    private string _temperaturaTekst = "—";

    [ObservableProperty]
    private string _odczuwalnaTekst = "—";

    [ObservableProperty]
    private string _wiatrTekst = "—";

    [ObservableProperty]
    private string _wilgotnoscTekst = "—";

    [ObservableProperty]
    private string _opadyTekst = "—";

    [ObservableProperty]
    private string _tempPoziom = "Brak danych";

    [ObservableProperty]
    private string _tempRada = string.Empty;

    [ObservableProperty]
    private Color _tempKolor = Color.FromArgb("#475569");

    [ObservableProperty]
    private Color _tempTlo = Color.FromArgb("#F1F5F9");

    [ObservableProperty]
    private string _wiatrPoziom = "Brak danych";

    [ObservableProperty]
    private string _wiatrRada = string.Empty;

    [ObservableProperty]
    private Color _wiatrKolor = Color.FromArgb("#475569");

    [ObservableProperty]
    private Color _wiatrTlo = Color.FromArgb("#F1F5F9");

    [ObservableProperty]
    private string _opadyPoziom = "Brak danych";

    [ObservableProperty]
    private string _opadyRada = string.Empty;

    [ObservableProperty]
    private Color _opadyKolor = Color.FromArgb("#475569");

    [ObservableProperty]
    private Color _opadyTlo = Color.FromArgb("#F1F5F9");

    private bool MoznaPobrac() => !IsBusy;

    public async Task ZaladujPrzyWejsciuAsync()
    {
        var biezaceMiasto = _giosSerwis.WybraneMiasto.Nazwa;
        if (!_czyPobranoPrzyStarcie || _ostatnieZaladowaneMiasto != biezaceMiasto)
        {
            _czyPobranoPrzyStarcie = true;
            _ostatnieZaladowaneMiasto = biezaceMiasto;
            await PobierzDaneCoreAsync();
        }
        else if (_serwis.OstatnieDane?.Teraz is not null)
        {
            ZastosujOdpowiedz(_serwis.OstatnieDane, _serwis.OstatniZapis?.EtykietaLokalizacji);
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

    [RelayCommand]
    private void PrzelaczJednostki()
    {
        CzyFahrenheit = !CzyFahrenheit;
        TekstPrzyciskuJednostek = CzyFahrenheit ? "Przełącz na °C" : "Przełącz na °F";

        if (_biezacaOdpowiedz is not null)
        {
            ZastosujOdpowiedz(_biezacaOdpowiedz, null);
        }
    }

    private async Task PobierzDaneCoreAsync()
    {
        KomunikatBledu = string.Empty;
        CzyJestBlad = false;

        if (Connectivity.Current.NetworkAccess != NetworkAccess.Internet)
        {
            PokazBladIOpcjonalnyCache("Brak internetu. Włącz Wi-Fi lub transmisję danych i odśwież pogodę.");
            return;
        }

        IsBusy = true;
        try
        {
            var lokalizacja = await _lokalizacjaSerwis.PobierzDlaWyboruAsync(_giosSerwis.WybraneMiasto);
            KomunikatLokalizacji = lokalizacja.KomunikatLokalizacji ?? string.Empty;
            CzyPokazacKomunikatLokalizacji = !string.IsNullOrWhiteSpace(lokalizacja.KomunikatLokalizacji);

            var stacja = await _giosSerwis.ZnajdzNajblizszaStacjeIPobierzIndeksAsync(
                lokalizacja.Szerokosc,
                lokalizacja.Dlugosc);

            var szerokoscDocelowa = stacja?.Szerokosc ?? lokalizacja.Szerokosc;
            var dlugoscDocelowa = stacja?.Dlugosc ?? lokalizacja.Dlugosc;
            var etykietaDocelowa = stacja is not null
                ? $"Okolica stacji: {stacja.Nazwa}"
                : lokalizacja.Etykieta;

            EtykietaLokalizacji = etykietaDocelowa;
            _ostatnieZaladowaneMiasto = _giosSerwis.WybraneMiasto.Nazwa;

            var dane = await _serwis.PobierzAsync(
                szerokoscDocelowa,
                dlugoscDocelowa,
                etykietaDocelowa);

            if (dane?.Teraz is null)
            {
                PokazBladIOpcjonalnyCache("Serwer Open-Meteo (pogoda) zwrócił pustą odpowiedź.");
                return;
            }

            CzyDaneOffline = false;
            InformacjaOffline = string.Empty;
            ZastosujOdpowiedz(dane, lokalizacja.Etykieta);
        }
        catch (HttpRequestException)
        {
            PokazBladIOpcjonalnyCache("Błąd połączenia z Open-Meteo (pogoda). Spróbuj ponownie za chwilę.");
        }
        catch (TaskCanceledException)
        {
            PokazBladIOpcjonalnyCache("Przekroczono czas oczekiwania na dane pogodowe (Timeout 10 s).");
        }
        catch (JsonException)
        {
            PokazBladIOpcjonalnyCache("Nie udało się odczytać danych pogodowych (błąd JSON).");
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void PokazBladIOpcjonalnyCache(string komunikat)
    {
        KomunikatBledu = komunikat;
        CzyJestBlad = true;

        var cache = _serwis.UzyjCacheOffline();
        if (cache?.Odpowiedz.Teraz is not null)
        {
            ZastosujOdpowiedz(cache.Odpowiedz, cache.EtykietaLokalizacji);
            var pl = CultureInfo.GetCultureInfo("pl-PL");
            var czasLokalny = cache.ZapisanoUtc.ToLocalTime().ToString("dd.MM.yyyy, HH:mm", pl);
            CzyDaneOffline = true;
            InformacjaOffline = $"Tryb offline — wyświetlana pogoda jest nieaktualna (ostatni zapis: {czasLokalny}).";
        }
    }

    private void ZastosujOdpowiedz(OdpowiedzPogoda odpowiedz, string? etykietaLokalizacji)
    {
        _biezacaOdpowiedz = odpowiedz;

        if (!string.IsNullOrWhiteSpace(etykietaLokalizacji))
        {
            EtykietaLokalizacji = etykietaLokalizacji;
        }

        if (odpowiedz.Teraz is not null)
        {
            ZastosujDaneBiezace(odpowiedz.Teraz);
        }

        ZbudujPrognozeGodzinowa(odpowiedz.Godzinowo, odpowiedz.Teraz?.Time);
    }

    private void ZastosujDaneBiezace(PogodaTeraz teraz)
    {
        var pl = CultureInfo.GetCultureInfo("pl-PL");

        CzasPomiaru = MainViewModel.FormatujCzas(teraz.Time);
        TemperaturaTekst = FormatujTemperature(teraz.Temperatura, pl);
        OdczuwalnaTekst = FormatujTemperature(teraz.TemperaturaOdczuwalna, pl);
        WiatrTekst = teraz.PredkoscWiatru.HasValue
            ? $"{teraz.PredkoscWiatru.Value.ToString("0.0", pl)} km/h"
            : "Brak";
        WilgotnoscTekst = teraz.Wilgotnosc.HasValue
            ? $"{teraz.Wilgotnosc.Value.ToString("0", pl)} %"
            : "Brak";
        OpadyTekst = teraz.Opady.HasValue
            ? $"{teraz.Opady.Value.ToString("0.0", pl)} mm"
            : "Brak";

        var ocenaTemp = NormyPogody.OcenTemperature(teraz.Temperatura);
        TempPoziom = ocenaTemp.Poziom;
        TempRada = ocenaTemp.Rada;
        TempKolor = ocenaTemp.KolorAkcentu;
        TempTlo = ocenaTemp.KolorTlaKarty;

        var ocenaWiatru = NormyPogody.OcenPrzewietrzanie(teraz.PredkoscWiatru);
        WiatrPoziom = ocenaWiatru.Poziom;
        WiatrRada = ocenaWiatru.Rada;
        WiatrKolor = ocenaWiatru.KolorAkcentu;
        WiatrTlo = ocenaWiatru.KolorTlaKarty;

        var ocenaOpadow = NormyPogody.OcenOpady(teraz.Opady, teraz.Wilgotnosc);
        OpadyPoziom = ocenaOpadow.Poziom;
        OpadyRada = ocenaOpadow.Rada;
        OpadyKolor = ocenaOpadow.KolorAkcentu;
        OpadyTlo = ocenaOpadow.KolorTlaKarty;
    }

    private void ZbudujPrognozeGodzinowa(PogodaGodzinowo? godzinowo, string? czasTeraz)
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
            var tempC = PobierzElement(godzinowo?.Temperatury, i);
            var wiatr = PobierzElement(godzinowo?.Wiatr, i);
            var szansaOpadow = PobierzElement(godzinowo?.SzansaOpadow, i);

            var ocena = NormyPogody.OcenTemperature(tempC);

            PrognozaGodzinowa.Add(new WierszPogodyGodzinowej(
                Godzina: FormatujGodzine(czasy[i]),
                TemperaturaTekst: FormatujTemperature(tempC, pl),
                WiatrTekst: wiatr.HasValue ? $"Wiatr: {wiatr.Value.ToString("0.0", pl)} km/h" : "Wiatr: —",
                OpadyTekst: szansaOpadow.HasValue ? $"Opady: {szansaOpadow.Value.ToString("0", pl)}%" : "Opady: —",
                StatusTekst: NormyPogody.SkrocStatusTemperatury(tempC),
                KolorAkcentu: ocena.KolorAkcentu,
                KolorTla: ocena.KolorTlaKarty));
        }
    }

    private string FormatujTemperature(double? tempC, CultureInfo kultura)
    {
        if (!tempC.HasValue)
        {
            return "Brak";
        }

        if (CzyFahrenheit)
        {
            var tempF = tempC.Value * 9.0 / 5.0 + 32.0;
            return $"{tempF.ToString("0.0", kultura)} °F";
        }

        return $"{tempC.Value.ToString("0.0", kultura)} °C";
    }

    private static int WyznaczIndeksStartowy(List<string> czasy, string? czasTeraz)
    {
        if (DateTime.TryParse(czasTeraz, CultureInfo.InvariantCulture, DateTimeStyles.None, out var teraz))
        {
            var pelnaGodzina = new DateTime(teraz.Year, teraz.Month, teraz.Day, teraz.Hour, 0, 0);
            for (var i = 0; i < czasy.Count; i++)
            {
                if (DateTime.TryParse(czasy[i], CultureInfo.InvariantCulture, DateTimeStyles.None, out var godzina)
                    && godzina >= pelnaGodzina)
                {
                    return i;
                }
            }
        }

        return 0;
    }

    private static double? PobierzElement(List<double?>? lista, int indeks) =>
        lista is not null && indeks < lista.Count ? lista[indeks] : null;

    private static string FormatujGodzine(string? surowyCzas)
    {
        if (DateTime.TryParse(surowyCzas, CultureInfo.InvariantCulture, DateTimeStyles.None, out var data))
        {
            return data.ToString("HH:mm", CultureInfo.GetCultureInfo("pl-PL"));
        }

        return surowyCzas ?? "—";
    }

    private void ZastosujDomyslneOceny()
    {
        var temp = NormyPogody.OcenTemperature(null);
        TempPoziom = temp.Poziom;
        TempRada = temp.Rada;
        TempKolor = temp.KolorAkcentu;
        TempTlo = temp.KolorTlaKarty;

        var wiatr = NormyPogody.OcenPrzewietrzanie(null);
        WiatrPoziom = wiatr.Poziom;
        WiatrRada = wiatr.Rada;
        WiatrKolor = wiatr.KolorAkcentu;
        WiatrTlo = wiatr.KolorTlaKarty;

        var opady = NormyPogody.OcenOpady(null, null);
        OpadyPoziom = opady.Poziom;
        OpadyRada = opady.Rada;
        OpadyKolor = opady.KolorAkcentu;
        OpadyTlo = opady.KolorTlaKarty;
    }
}
