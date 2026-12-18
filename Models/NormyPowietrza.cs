using Microsoft.Maui.Graphics;

namespace PogodoweAPI.Models;

public record OcenaParametru(
    string Poziom,
    string Rada,
    string ZrodloNormy,
    Color KolorAkcentu,
    Color KolorTlaKarty
);

public static class NormyPowietrza
{
    public const double ProgPm10Dobry = 20.0;
    public const double ProgPm10NormaDobowa = 50.0;

    public const double ProgPm25Who = 15.0;
    public const double ProgPm25Norma = 25.0;

    public const double ProgUvUmiarkowany = 3.0;
    public const double ProgUvWysoki = 6.0;

    public const double ProgEaqiDobry = 40.0;
    public const double ProgEaqiUmiarkowany = 60.0;

    private static readonly Color ZielonyAkcent = Color.FromArgb("#1B5E20");
    private static readonly Color ZielonyTlo = Color.FromArgb("#E8F5E9");

    private static readonly Color ZoltyAkcent = Color.FromArgb("#B45309");
    private static readonly Color ZoltyTlo = Color.FromArgb("#FEF3C7");

    private static readonly Color CzerwonyAkcent = Color.FromArgb("#B91C1C");
    private static readonly Color CzerwonyTlo = Color.FromArgb("#FEE2E2");

    private static readonly Color NeutralnyAkcent = Color.FromArgb("#475569");
    private static readonly Color NeutralnyTlo = Color.FromArgb("#F1F5F9");

    public static OcenaParametru OcenPm10(double? wartosc)
    {
        const string zrodlo = "Norma dobowa GIOŚ/UE: 50 µg/m³ (WHO 2021: 45 µg/m³)";

        if (!wartosc.HasValue)
        {
            return new OcenaParametru(
                "Brak danych",
                "Odśwież pomiary, aby sprawdzić aktualne stężenie pyłu PM10.",
                zrodlo,
                NeutralnyAkcent,
                NeutralnyTlo);
        }

        if (wartosc.Value <= ProgPm10Dobry)
        {
            return new OcenaParametru(
                "Bardzo dobry (≤ 20 µg/m³)",
                "Powietrze jest bardzo czyste. Świetne warunki na spacery, sport na zewnątrz i wietrzenie mieszkania.",
                zrodlo,
                ZielonyAkcent,
                ZielonyTlo);
        }

        if (wartosc.Value <= ProgPm10NormaDobowa)
        {
            return new OcenaParametru(
                "Umiarkowany (20–50 µg/m³)",
                "Stężenie mieści się w normie dobowej GIOŚ. Osoby wrażliwe (alergicy, astmatycy) powinny unikać długiego wysiłku przy ruchliwych ulicach.",
                zrodlo,
                ZoltyAkcent,
                ZoltyTlo);
        }

        return new OcenaParametru(
            "Przekroczenie normy (> 50 µg/m³)",
            "Ogranicz spacery, zrezygnuj z intensywnego wysiłku na zewnątrz i nie wietrz mieszkania. Rozważ założenie maski antysmogowej.",
            zrodlo,
            CzerwonyAkcent,
            CzerwonyTlo);
    }

    public static OcenaParametru OcenPm25(double? wartosc)
    {
        const string zrodlo = "Próg GIOŚ/UE: 25 µg/m³, wytyczne dobowe WHO 2021: 15 µg/m³";

        if (!wartosc.HasValue)
        {
            return new OcenaParametru(
                "Brak danych",
                "Odśwież pomiary, aby sprawdzić aktualne stężenie pyłu PM2.5.",
                zrodlo,
                NeutralnyAkcent,
                NeutralnyTlo);
        }

        if (wartosc.Value <= ProgPm25Who)
        {
            return new OcenaParametru(
                "Dobry (≤ 15 µg/m³)",
                "Pył drobny PM2.5 mieści się w rygorystycznej normie WHO. Aktywność na świeżym powietrzu jest bezpieczna.",
                zrodlo,
                ZielonyAkcent,
                ZielonyTlo);
        }

        if (wartosc.Value <= ProgPm25Norma)
        {
            return new OcenaParametru(
                "Umiarkowany (15–25 µg/m³)",
                "Poziom powyżej zaleceń WHO (15 µg/m³), ale poniżej progu 25 µg/m³. Dzieci, seniorzy i osoby z astmą powinny ograniczyć wysiłek na zewnątrz.",
                zrodlo,
                ZoltyAkcent,
                ZoltyTlo);
        }

        return new OcenaParametru(
            "Wysoki — przekroczenie (> 25 µg/m³)",
            "Przekroczony próg 25 µg/m³! Unikaj przebywania na zewnątrz, zamknij okna i włącz oczyszczacz powietrza.",
            zrodlo,
            CzerwonyAkcent,
            CzerwonyTlo);
    }

    public static OcenaParametru OcenUv(double? wartosc)
    {
        const string zrodlo = "WHO Global Solar UV Index (0–2 niski, 3–5 umiarkowany, 6+ wysoki)";

        if (!wartosc.HasValue)
        {
            return new OcenaParametru(
                "Brak danych",
                "Odśwież pomiary, aby sprawdzić aktualny indeks UV.",
                zrodlo,
                NeutralnyAkcent,
                NeutralnyTlo);
        }

        if (wartosc.Value < ProgUvUmiarkowany)
        {
            return new OcenaParametru(
                "Niski (< 3)",
                "Niskie promieniowanie UV. Nie wymaga specjalnej ochrony; w słoneczny dzień wystarczą okulary przeciwsłoneczne.",
                zrodlo,
                ZielonyAkcent,
                ZielonyTlo);
        }

        if (wartosc.Value < ProgUvWysoki)
        {
            return new OcenaParametru(
                "Umiarkowany (3–5,9)",
                "Załóż okulary przeciwsłoneczne z filtrem UV, nakrycie głowy i użyj kremu z filtrem SPF 30+.",
                zrodlo,
                ZoltyAkcent,
                ZoltyTlo);
        }

        return new OcenaParametru(
            "Wysoki (≥ 6)",
            "Silne promieniowanie UV! Unikaj pełnego słońca w godz. 11:00–15:00, nałóż krem SPF 50+, noś okulary UV i nakrycie głowy.",
            zrodlo,
            CzerwonyAkcent,
            CzerwonyTlo);
    }

    public static OcenaParametru OcenEaqi(double? wartosc)
    {
        const string zrodlo = "Europejski Indeks Jakości Powietrza (EEA): 0–40 dobry, 41–60 umiarkowany, >60 zły";

        if (!wartosc.HasValue)
        {
            return new OcenaParametru(
                "Brak danych",
                "Brak aktualnego odczytu europejskiego indeksu jakości powietrza (EAQI).",
                zrodlo,
                NeutralnyAkcent,
                NeutralnyTlo);
        }

        if (wartosc.Value <= ProgEaqiDobry)
        {
            return new OcenaParametru(
                "Dobry (≤ 40)",
                "Ogólna jakość powietrza w Twojej okolicy według indeksu europejskiego jest dobra.",
                zrodlo,
                ZielonyAkcent,
                ZielonyTlo);
        }

        if (wartosc.Value <= ProgEaqiUmiarkowany)
        {
            return new OcenaParametru(
                "Umiarkowany (41–60)",
                "Umiarkowana jakość powietrza według EAQI. Zachowaj ostrożność przy dłuższym wysiłku na zewnątrz.",
                zrodlo,
                ZoltyAkcent,
                ZoltyTlo);
        }

        return new OcenaParametru(
            "Zły (> 60)",
            "Zła jakość powietrza według EAQI. Ogranicz przebywanie na zewnątrz i nie wietrz mieszkania.",
            zrodlo,
            CzerwonyAkcent,
            CzerwonyTlo);
    }

    public static OcenaParametru OcenOgolnie(PowietrzeTeraz? dane)
    {
        const string zrodlo = "Podsumowanie na podstawie progów GIOŚ, WHO oraz EEA";

        if (dane is null || (!dane.Pm10.HasValue && !dane.Pm25.HasValue && !dane.UvIndex.HasValue))
        {
            return new OcenaParametru(
                "Oczekiwanie na dane",
                "Pobierz aktualne dane z Open-Meteo, aby uzyskać rekomendacje dla Twojej lokalizacji.",
                zrodlo,
                NeutralnyAkcent,
                NeutralnyTlo);
        }

        bool alarmSmogowy = (dane.Pm10 ?? 0) > ProgPm10NormaDobowa
                            || (dane.Pm25 ?? 0) > ProgPm25Norma
                            || (dane.EuropeanAqi ?? 0) > ProgEaqiUmiarkowany;

        bool wysokieUv = (dane.UvIndex ?? 0) >= ProgUvWysoki;

        if (alarmSmogowy)
        {
            return new OcenaParametru(
                "Uwaga: podwyższony smog",
                "Przynajmniej jeden z wskaźników pyłowych przekroczył normę. Ogranicz spacery, nie wietrz mieszkania i rozważ maskę antysmogową.",
                zrodlo,
                CzerwonyAkcent,
                CzerwonyTlo);
        }

        if (wysokieUv)
        {
            return new OcenaParametru(
                "Uwaga: wysokie promieniowanie UV",
                "Jakość powietrza jest w normie, ale indeks UV jest wysoki. Chroń skórę kremem SPF 50+ i unikaj pełnego słońca.",
                zrodlo,
                CzerwonyAkcent,
                CzerwonyTlo);
        }

        bool umiarkowane = (dane.Pm10 ?? 0) > ProgPm10Dobry
                           || (dane.Pm25 ?? 0) > ProgPm25Who
                           || (dane.UvIndex ?? 0) >= ProgUvUmiarkowany
                           || (dane.EuropeanAqi ?? 0) > ProgEaqiDobry;

        if (umiarkowane)
        {
            return new OcenaParametru(
                "Warunki umiarkowane",
                "Możesz wyjść na zewnątrz, ale zwróć uwagę na zalecenia dla poszczególnych wskaźników poniżej.",
                zrodlo,
                ZoltyAkcent,
                ZoltyTlo);
        }

        return new OcenaParametru(
            "Warunki bardzo dobre",
            "Powietrze w Twojej okolicy jest czyste, a indeks UV niski. Idealny moment na spacer lub rower!",
            zrodlo,
            ZielonyAkcent,
            ZielonyTlo);
    }

    public static OcenaParametru OcenIndeksGios(int? wartoscIndeksu, string? nazwaKategorii)
    {
        const string zrodlo = "Polski Indeks Jakości Powietrza GIOŚ (0 Bardzo dobry – 5 Bardzo zły)";

        if (!wartoscIndeksu.HasValue || wartoscIndeksu.Value < 0)
        {
            return new OcenaParametru(
                string.IsNullOrWhiteSpace(nazwaKategorii) ? "Brak indeksu" : nazwaKategorii,
                "Stacja GIOŚ chwilowo nie publikuje ogólnego indeksu — pokazujemy pomiary ze współrzędnych tej stacji.",
                zrodlo,
                NeutralnyAkcent,
                NeutralnyTlo);
        }

        var etykieta = string.IsNullOrWhiteSpace(nazwaKategorii)
            ? $"Poziom {wartoscIndeksu.Value}"
            : nazwaKategorii;

        if (wartoscIndeksu.Value <= 1)
        {
            return new OcenaParametru(
                etykieta,
                "Według stacji GIOŚ jakość powietrza jest dobra lub bardzo dobra.",
                zrodlo,
                ZielonyAkcent,
                ZielonyTlo);
        }

        if (wartoscIndeksu.Value <= 3)
        {
            return new OcenaParametru(
                etykieta,
                "Według stacji GIOŚ jakość powietrza jest umiarkowana lub dostateczna — osoby wrażliwe powinny ograniczyć długi wysiłek.",
                zrodlo,
                ZoltyAkcent,
                ZoltyTlo);
        }

        return new OcenaParametru(
            etykieta,
            "Według stacji GIOŚ jakość powietrza jest zła lub bardzo zła — unikaj aktywności na zewnątrz.",
            zrodlo,
            CzerwonyAkcent,
            CzerwonyTlo);
    }
}
