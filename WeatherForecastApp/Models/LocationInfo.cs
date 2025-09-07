using System.ComponentModel.DataAnnotations;

namespace WeatherForecastApp.Models;

/// <summary>
/// Konum bilgilerini temsil eden model sınıfı
/// </summary>
public class LocationInfo
{
    /// <summary>
    /// Şehir adı
    /// </summary>
    [Required(ErrorMessage = "Şehir adı gereklidir")]
    [StringLength(100, ErrorMessage = "Şehir adı 100 karakterden fazla olamaz")]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Ülke adı
    /// </summary>
    [Required(ErrorMessage = "Ülke adı gereklidir")]
    [StringLength(100, ErrorMessage = "Ülke adı 100 karakterden fazla olamaz")]
    public string Country { get; set; } = string.Empty;

    /// <summary>
    /// Ülke kodu (ISO 3166-1 alpha-2)
    /// </summary>
    [StringLength(2, MinimumLength = 2, ErrorMessage = "Ülke kodu 2 karakter olmalıdır")]
    public string CountryCode { get; set; } = string.Empty;

    /// <summary>
    /// Eyalet/İl adı
    /// </summary>
    [StringLength(100, ErrorMessage = "Eyalet adı 100 karakterden fazla olamaz")]
    public string State { get; set; } = string.Empty;

    /// <summary>
    /// Enlem koordinatı
    /// </summary>
    [Range(-90.0, 90.0, ErrorMessage = "Enlem -90 ile 90 derece arasında olmalıdır")]
    public double Lat { get; set; }

    /// <summary>
    /// Boylam koordinatı
    /// </summary>
    [Range(-180.0, 180.0, ErrorMessage = "Boylam -180 ile 180 derece arasında olmalıdır")]
    public double Lon { get; set; }

    /// <summary>
    /// Zaman dilimi (UTC offset saat cinsinden)
    /// </summary>
    [Range(-12, 14, ErrorMessage = "Zaman dilimi -12 ile +14 saat arasında olmalıdır")]
    public int TimeZoneOffset { get; set; }

    /// <summary>
    /// Zaman dilimi adı (örn: "Europe/Istanbul")
    /// </summary>
    [StringLength(50, ErrorMessage = "Zaman dilimi adı 50 karakterden fazla olamaz")]
    public string TimeZoneName { get; set; } = string.Empty;

    /// <summary>
    /// Nüfus bilgisi (varsa)
    /// </summary>
    [Range(0, int.MaxValue, ErrorMessage = "Nüfus negatif olamaz")]
    public int? Population { get; set; }

    /// <summary>
    /// Rakım (metre cinsinden)
    /// </summary>
    [Range(-500, 10000, ErrorMessage = "Rakım -500 ile 10000 metre arasında olmalıdır")]
    public double? Elevation { get; set; }

    /// <summary>
    /// Yerel saat
    /// </summary>
    public DateTime LocalTime => DateTime.UtcNow.AddHours(TimeZoneOffset);

    /// <summary>
    /// Alan kodu/posta kodu
    /// </summary>
    [StringLength(20, ErrorMessage = "Posta kodu 20 karakterden fazla olamaz")]
    public string PostalCode { get; set; } = string.Empty;

    /// <summary>
    /// Bölge/mahalle adı
    /// </summary>
    [StringLength(100, ErrorMessage = "Bölge adı 100 karakterden fazla olamaz")]
    public string District { get; set; } = string.Empty;

    // Computed Properties

    /// <summary>
    /// Tam konum adı (Şehir, Ülke formatında)
    /// </summary>
    public string FullName
    {
        get
        {
            var parts = new List<string>();

            if (!string.IsNullOrWhiteSpace(Name))
                parts.Add(Name);

            if (!string.IsNullOrWhiteSpace(State) && State != Name)
                parts.Add(State);

            if (!string.IsNullOrWhiteSpace(Country))
                parts.Add(Country);

            return string.Join(", ", parts);
        }
    }

    /// <summary>
    /// Kısa konum adı (Şehir, Ülke kodu formatında)
    /// </summary>
    public string ShortName => !string.IsNullOrWhiteSpace(CountryCode)
        ? $"{Name}, {CountryCode}"
        : $"{Name}, {Country}";

    /// <summary>
    /// Koordinat string formatı
    /// </summary>
    public string CoordinatesText => $"{Lat:F4}°, {Lon:F4}°";

    /// <summary>
    /// Detaylı koordinat formatı (derece, dakika, saniye)
    /// </summary>
    public string DetailedCoordinatesText
    {
        get
        {
            var latDms = ConvertToDMS(Lat, true);
            var lonDms = ConvertToDMS(Lon, false);
            return $"{latDms}, {lonDms}";
        }
    }

    /// <summary>
    /// Zaman dilimi string formatı
    /// </summary>
    public string TimeZoneText
    {
        get
        {
            var sign = TimeZoneOffset >= 0 ? "+" : "";
            return $"UTC{sign}{TimeZoneOffset}";
        }
    }

    /// <summary>
    /// Yerel saat string formatı
    /// </summary>
    public string LocalTimeText => LocalTime.ToString("HH:mm");

    /// <summary>
    /// Rakım string formatı
    /// </summary>
    public string ElevationText => Elevation.HasValue
        ? $"{Elevation:F0} m"
        : "Bilinmiyor";

    /// <summary>
    /// Nüfus string formatı
    /// </summary>
    public string PopulationText
    {
        get
        {
            if (!Population.HasValue) return "Bilinmiyor";

            return Population.Value switch
            {
                >= 1000000 => $"{Population.Value / 1000000.0:F1}M",
                >= 1000 => $"{Population.Value / 1000.0:F0}K",
                _ => Population.Value.ToString("N0")
            };
        }
    }

    /// <summary>
    /// İki konum arasındaki mesafeyi hesaplar (kilometre)
    /// </summary>
    /// <param name="other">Diğer konum</param>
    /// <returns>Mesafe (km)</returns>
    public double DistanceTo(LocationInfo other)
    {
        return CalculateDistance(this.Lat, this.Lon, other.Lat, other.Lon);
    }

    /// <summary>
    /// İki koordinat arasındaki mesafeyi Haversine formülü ile hesaplar
    /// </summary>
    /// <param name="lat1">Birinci nokta enlemi</param>
    /// <param name="lon1">Birinci nokta boylamı</param>
    /// <param name="lat2">İkinci nokta enlemi</param>
    /// <param name="lon2">İkinci nokta boylamı</param>
    /// <returns>Mesafe (km)</returns>
    private static double CalculateDistance(double lat1, double lon1, double lat2, double lon2)
    {
        const double EarthRadius = 6371; // Dünya'nın yarıçapı (km)

        var dLat = ToRadians(lat2 - lat1);
        var dLon = ToRadians(lon2 - lon1);

        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(ToRadians(lat1)) * Math.Cos(ToRadians(lat2)) *
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2);

        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));

        return EarthRadius * c;
    }

    /// <summary>
    /// Derece cinsinden değeri radyana çevirir
    /// </summary>
    private static double ToRadians(double degrees) => degrees * (Math.PI / 180);

    /// <summary>
    /// Ondalık koordinatı DMS (Degrees, Minutes, Seconds) formatına çevirir
    /// </summary>
    /// <param name="coordinate">Ondalık koordinat</param>
    /// <param name="isLatitude">Enlem mi boylam mı</param>
    /// <returns>DMS formatında string</returns>
    private static string ConvertToDMS(double coordinate, bool isLatitude)
    {
        var isNegative = coordinate < 0;
        coordinate = Math.Abs(coordinate);

        var degrees = (int)coordinate;
        var minutes = (int)((coordinate - degrees) * 60);
        var seconds = ((coordinate - degrees) * 60 - minutes) * 60;

        var direction = isLatitude
            ? (isNegative ? "G" : "K")  // Güney/Kuzey
            : (isNegative ? "B" : "D"); // Batı/Doğu

        return $"{degrees}°{minutes}'{seconds:F1}\"{direction}";
    }

    /// <summary>
    /// Nesnenin string temsilini döndürür
    /// </summary>
    public override string ToString() => FullName;

    /// <summary>
    /// Nesnelerin eşitliğini kontrol eder
    /// </summary>
    public override bool Equals(object? obj)
    {
        if (obj is not LocationInfo other) return false;

        return Math.Abs(Lat - other.Lat) < 0.001 &&
               Math.Abs(Lon - other.Lon) < 0.001 &&
               Name.Equals(other.Name, StringComparison.OrdinalIgnoreCase) &&
               Country.Equals(other.Country, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Hash kodunu döndürür
    /// </summary>
    public override int GetHashCode()
    {
        return HashCode.Combine(
            Name.ToLowerInvariant(),
            Country.ToLowerInvariant(),
            Math.Round(Lat, 3),
            Math.Round(Lon, 3)
        );
    }
}