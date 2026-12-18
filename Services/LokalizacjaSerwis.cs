using System.Globalization;
using PogodoweAPI.Models;

namespace PogodoweAPI.Services;

public record WynikLokalizacji(
    double Szerokosc,
    double Dlugosc,
    string Etykieta,
    bool CzyDomyslna,
    string? KomunikatLokalizacji
);

public class LokalizacjaSerwis
{
    public const double DomyslnaSzerokosc = 50.06;
    public const double DomyslnaDlugosc = 19.94;

    public Task<WynikLokalizacji> PobierzDlaWyboruAsync(
        WyborMiasta? wybor,
        CancellationToken cancellationToken = default)
    {
        if (wybor is null || wybor.CzyGps || !wybor.Szerokosc.HasValue || !wybor.Dlugosc.HasValue)
        {
            return PobierzLokalizacjeAsync(cancellationToken);
        }

        var wspolrzedne = string.Format(
            CultureInfo.InvariantCulture,
            "{0:F2}°N, {1:F2}°E",
            wybor.Szerokosc.Value,
            wybor.Dlugosc.Value);

        return Task.FromResult(new WynikLokalizacji(
            wybor.Szerokosc.Value,
            wybor.Dlugosc.Value,
            $"{wybor.Nazwa} ({wspolrzedne})",
            CzyDomyslna: false,
            KomunikatLokalizacji: null));
    }

    public async Task<WynikLokalizacji> PobierzLokalizacjeAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var status = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();
            if (status != PermissionStatus.Granted)
            {
                status = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();
            }

            if (status != PermissionStatus.Granted)
            {
                return DomyslnyKrakow(
                    "Brak zgody na udostępnienie lokalizacji — wyświetlamy dane dla domyślnego Krakowa (50.06°N, 19.94°E).");
            }

            var lokalizacja = await Geolocation.Default.GetLastKnownLocationAsync();
            if (lokalizacja is null || DateTimeOffset.UtcNow - lokalizacja.Timestamp > TimeSpan.FromMinutes(15))
            {
                var zapytanie = new GeolocationRequest(GeolocationAccuracy.Medium, TimeSpan.FromSeconds(8));
                lokalizacja = await Geolocation.Default.GetLocationAsync(zapytanie, cancellationToken);
            }

            if (lokalizacja is null)
            {
                return DomyslnyKrakow(
                    "Nie udało się ustalić pozycji GPS — wyświetlamy dane dla domyślnego Krakowa (50.06°N, 19.94°E).");
            }

            var nazwaMiejsca = await PobierzNazweMiejscaAsync(lokalizacja.Latitude, lokalizacja.Longitude);
            var wspolrzedne = string.Format(
                CultureInfo.InvariantCulture,
                "{0:F2}°N, {1:F2}°E",
                lokalizacja.Latitude,
                lokalizacja.Longitude);

            var etykieta = string.IsNullOrWhiteSpace(nazwaMiejsca)
                ? $"Twoja lokalizacja ({wspolrzedne})"
                : $"{nazwaMiejsca} ({wspolrzedne})";

            return new WynikLokalizacji(
                lokalizacja.Latitude,
                lokalizacja.Longitude,
                etykieta,
                CzyDomyslna: false,
                KomunikatLokalizacji: null);
        }
        catch (PermissionException)
        {
            return DomyslnyKrakow(
                "Brak zgody na udostępnienie lokalizacji — wyświetlamy dane dla domyślnego Krakowa (50.06°N, 19.94°E).");
        }
        catch (FeatureNotEnabledException)
        {
            return DomyslnyKrakow(
                "Usługi lokalizacji (GPS) są wyłączone — wyświetlamy dane dla domyślnego Krakowa (50.06°N, 19.94°E).");
        }
        catch (FeatureNotSupportedException)
        {
            return DomyslnyKrakow(
                "Urządzenie nie obsługuje geolokalizacji — wyświetlamy dane dla domyślnego Krakowa (50.06°N, 19.94°E).");
        }
        catch (OperationCanceledException)
        {
            return DomyslnyKrakow(
                "Przekroczono czas ustalania lokalizacji — wyświetlamy dane dla domyślnego Krakowa (50.06°N, 19.94°E).");
        }
        catch (Exception)
        {
            return DomyslnyKrakow(
                "Nie udało się odczytać lokalizacji — wyświetlamy dane dla domyślnego Krakowa (50.06°N, 19.94°E).");
        }
    }

    private static async Task<string?> PobierzNazweMiejscaAsync(double szerokosc, double dlugosc)
    {
        try
        {
            var miejsca = await Geocoding.Default.GetPlacemarksAsync(szerokosc, dlugosc);
            var pierwsze = miejsca?.FirstOrDefault();
            return pierwsze?.Locality ?? pierwsze?.SubAdminArea ?? pierwsze?.AdminArea;
        }
        catch
        {
            return null;
        }
    }

    private static WynikLokalizacji DomyslnyKrakow(string komunikat) =>
        new(
            DomyslnaSzerokosc,
            DomyslnaDlugosc,
            "Kraków (50.06°N, 19.94°E) — domyślnie",
            CzyDomyslna: true,
            KomunikatLokalizacji: komunikat);
}
