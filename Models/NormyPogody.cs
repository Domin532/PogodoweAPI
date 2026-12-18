using Microsoft.Maui.Graphics;

namespace PogodoweAPI.Models;

public static class NormyPogody
{
    public const double ProgMroz = 0.0;
    public const double ProgChlodno = 10.0;
    public const double ProgKomfortMax = 25.0;
    public const double ProgUpal = 30.0;

    public const double ProgWiatrSlaby = 5.0;
    public const double ProgWiatrSilny = 30.0;

    private static readonly Color ZielonyAkcent = Color.FromArgb("#1B5E20");
    private static readonly Color ZielonyTlo = Color.FromArgb("#E8F5E9");

    private static readonly Color ZoltyAkcent = Color.FromArgb("#B45309");
    private static readonly Color ZoltyTlo = Color.FromArgb("#FEF3C7");

    private static readonly Color CzerwonyAkcent = Color.FromArgb("#B91C1C");
    private static readonly Color CzerwonyTlo = Color.FromArgb("#FEE2E2");

    private static readonly Color NeutralnyAkcent = Color.FromArgb("#475569");
    private static readonly Color NeutralnyTlo = Color.FromArgb("#F1F5F9");

    public static OcenaParametru OcenTemperature(double? tempC)
    {
        const string zrodlo = "Skala komfortu termicznego (IMGW / WHO)";

        if (!tempC.HasValue)
        {
            return new OcenaParametru(
                "Brak danych",
                "Odśwież pogodę, aby sprawdzić aktualną temperaturę.",
                zrodlo,
                NeutralnyAkcent,
                NeutralnyTlo);
        }

        if (tempC.Value < ProgMroz)
        {
            return new OcenaParametru(
                "Mróz (< 0°C)",
                "Temperatura poniżej zera. Ubierz się warstwowo, chroń dłonie i głowę; uwaga na śliskie chodniki.",
                zrodlo,
                CzerwonyAkcent,
                CzerwonyTlo);
        }

        if (tempC.Value < ProgChlodno)
        {
            return new OcenaParametru(
                "Chłodno (0–10°C)",
                "Chłodna aura. Przyda się cieplejsza kurtka lub bluza, szczególnie rano i wieczorem.",
                zrodlo,
                ZoltyAkcent,
                ZoltyTlo);
        }

        if (tempC.Value <= ProgKomfortMax)
        {
            return new OcenaParametru(
                "Komfortowo (10–25°C)",
                "Przyjemna temperatura do spaceru, jazdy rowerem i załatwiania spraw w mieście.",
                zrodlo,
                ZielonyAkcent,
                ZielonyTlo);
        }

        if (tempC.Value < ProgUpal)
        {
            return new OcenaParametru(
                "Gorąco (25–30°C)",
                "Wysoka temperatura. Pij regularnie wodę, noś przewiewne ubrania i szukaj cienia.",
                zrodlo,
                ZoltyAkcent,
                ZoltyTlo);
        }

        return new OcenaParametru(
            "Upał (≥ 30°C)",
            "Ostrzeżenie przed upałem! Unikaj wysiłku w pełnym słońcu, nawadniaj organizm i chroń seniorów oraz dzieci.",
            zrodlo,
            CzerwonyAkcent,
            CzerwonyTlo);
    }

    public static OcenaParametru OcenPrzewietrzanie(double? wiatrKmH)
    {
        const string zrodlo = "Przewietrzanie miasta i rozpraszanie smogu (km/h)";

        if (!wiatrKmH.HasValue)
        {
            return new OcenaParametru(
                "Brak danych",
                "Brak odczytu prędkości wiatru.",
                zrodlo,
                NeutralnyAkcent,
                NeutralnyTlo);
        }

        if (wiatrKmH.Value < ProgWiatrSlaby)
        {
            return new OcenaParametru(
                "Słabe przewietrzanie (< 5 km/h)",
                "Prawie bezwietrznie — zanieczyszczenia pyłowe mogą zalegać w mieście. Zwróć szczególną uwagę na zakładkę Powietrze.",
                zrodlo,
                ZoltyAkcent,
                ZoltyTlo);
        }

        if (wiatrKmH.Value <= ProgWiatrSilny)
        {
            return new OcenaParametru(
                "Dobre przewietrzanie (5–30 km/h)",
                "Wiatr sprzyja rozpraszaniu zanieczyszczeń w mieście i nie utrudnia poruszania się na zewnątrz.",
                zrodlo,
                ZielonyAkcent,
                ZielonyTlo);
        }

        return new OcenaParametru(
            "Silny wiatr (> 30 km/h)",
            "Silne podmuchy wiatru! Unikaj parków i zadrzewionych alejek, zabezpiecz luźne przedmioty na balkonie.",
            zrodlo,
            CzerwonyAkcent,
            CzerwonyTlo);
    }

    public static OcenaParametru OcenOpady(double? opadyMm, double? wilgotnoscProc)
    {
        const string zrodlo = "Bieżące opady (mm) i wilgotność względna (%)";

        if (!opadyMm.HasValue && !wilgotnoscProc.HasValue)
        {
            return new OcenaParametru(
                "Brak danych",
                "Brak danych o opadach i wilgotności.",
                zrodlo,
                NeutralnyAkcent,
                NeutralnyTlo);
        }

        if ((opadyMm ?? 0) >= 2.0)
        {
            return new OcenaParametru(
                "Intensywne opady",
                "Zabierz parasol i wodoodporną kurtkę. Deszcz pomaga jednak szybko wypłukiwać pyły z powietrza.",
                zrodlo,
                CzerwonyAkcent,
                CzerwonyTlo);
        }

        if ((opadyMm ?? 0) > 0.0)
        {
            return new OcenaParametru(
                "Lekki opad",
                "Możliwe lekkie opady — przyda się parasol lub kaptur.",
                zrodlo,
                ZoltyAkcent,
                ZoltyTlo);
        }

        if ((wilgotnoscProc ?? 0) >= 85.0)
        {
            return new OcenaParametru(
                "Bez opadów, wysoka wilgotność",
                "Brak deszczu, ale powietrze jest wilgotne (możliwe zamglenia).",
                zrodlo,
                ZoltyAkcent,
                ZoltyTlo);
        }

        return new OcenaParametru(
            "Sucho i stabilnie",
            "Brak opadów atmosferycznych — dobre warunki na wyjście bez parasola.",
            zrodlo,
            ZielonyAkcent,
            ZielonyTlo);
    }

    public static string SkrocStatusTemperatury(double? tempC)
    {
        if (!tempC.HasValue)
        {
            return "Brak";
        }

        if (tempC.Value < ProgMroz)
        {
            return "Mróz";
        }

        if (tempC.Value < ProgChlodno)
        {
            return "Chłodno";
        }

        if (tempC.Value <= ProgKomfortMax)
        {
            return "Komfort";
        }

        if (tempC.Value < ProgUpal)
        {
            return "Gorąco";
        }

        return "Upał";
    }
}
