using System.Text.Json.Serialization;

namespace PogodoweAPI.Models;

public record OdpowiedzStacjeGios(
    [property: JsonPropertyName("Lista stacji pomiarowych")] List<StacjaGios>? Stacje
);

public record StacjaGios(
    [property: JsonPropertyName("Identyfikator stacji")] int Id,
    [property: JsonPropertyName("Nazwa stacji")] string? Nazwa,
    [property: JsonPropertyName("WGS84 φ N")] string? SzerokoscTekst,
    [property: JsonPropertyName("WGS84 λ E")] string? DlugoscTekst,
    [property: JsonPropertyName("Nazwa miasta")] string? Miasto,
    [property: JsonPropertyName("Ulica")] string? Ulica,
    [property: JsonPropertyName("Województwo")] string? Wojewodztwo
);

public record OdpowiedzIndeksGios(
    [property: JsonPropertyName("AqIndex")] IndeksGiosSzczegoly? Indeks
);

public record IndeksGiosSzczegoly(
    [property: JsonPropertyName("Identyfikator stacji pomiarowej")] int IdStacji,
    [property: JsonPropertyName("Data wykonania obliczeń indeksu")] string? DataObliczen,
    [property: JsonPropertyName("Wartość indeksu")] int? WartoscIndeksu,
    [property: JsonPropertyName("Nazwa kategorii indeksu")] string? NazwaKategorii,
    [property: JsonPropertyName("Nazwa kategorii indeksu dla wskażnika PM10")] string? KategoriaPm10,
    [property: JsonPropertyName("Nazwa kategorii indeksu dla wskażnika PM2.5")] string? KategoriaPm25,
    [property: JsonPropertyName("Nazwa kategorii indeksu dla wskażnika NO2")] string? KategoriaNo2,
    [property: JsonPropertyName("Kod zanieczyszczenia krytycznego")] string? ZanieczyszczenieKrytyczne
);

public record WyborMiasta(
    string Nazwa,
    double? Szerokosc,
    double? Dlugosc,
    bool CzyGps = false
)
{
    public override string ToString() => Nazwa;
}

public record DopasowanaStacjaGios(
    int Id,
    string Nazwa,
    string Miasto,
    string? Ulica,
    double Szerokosc,
    double Dlugosc,
    double OdlegloscKm,
    IndeksGiosSzczegoly? Indeks
);
