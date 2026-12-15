using NetTopologySuite.Geometries;

namespace pharmacy_warehouse_Domain.Models;

public class Patient : User
{
     private Patient()
     {
     }

    public Patient(
        string userName,
        string email,
        string phoneNumber,
        string firstName,
        string lastName,
        string governorate,
        string district,
        string street,
        string landmark,
        string whatsappPhone,
        double latitude,
        double longitude)
        : base(
            userName,
            email,
            phoneNumber,
            firstName,
            lastName,
            pharmacy_warehouse_Domain.Enums.UserEnums.AccountType.Patient)
    {
        UpdateProfile(governorate, district, street, landmark);
        ChangeWhatsappPhone(whatsappPhone);
        SetGpsLocation(latitude, longitude);
    }

    public string WhatsappPhone { get; private set; } = string.Empty;

    public string Governorate { get; private set; } = string.Empty;

    public string District { get; private set; } = string.Empty;

    public string Street { get; private set; } = string.Empty;

    public string Landmark { get; private set; } = string.Empty;

    public Point GpsLocation { get; private set; } = null!;

    public void UpdateProfile(
        string governorate,
        string district,
        string street,
        string landmark)
    {
        if (string.IsNullOrWhiteSpace(governorate))
            throw new ArgumentException("Governorate is required.", nameof(governorate));

        if (string.IsNullOrWhiteSpace(district))
            throw new ArgumentException("District is required.", nameof(district));

        if (string.IsNullOrWhiteSpace(street))
            throw new ArgumentException("Street is required.", nameof(street));

        if (string.IsNullOrWhiteSpace(landmark))
            throw new ArgumentException("Landmark is required.", nameof(landmark));

        Governorate = governorate.Trim();
        District = district.Trim();
        Street = street.Trim();
        Landmark = landmark.Trim();
        UpdatedAt = DateTime.UtcNow;
    }

    public void ChangeWhatsappPhone(string whatsappPhone)
    {
        if (string.IsNullOrWhiteSpace(whatsappPhone))
            throw new ArgumentException("WhatsApp phone is required.", nameof(whatsappPhone));

        WhatsappPhone = whatsappPhone.Trim();
        UpdatedAt = DateTime.UtcNow;
    }

    public void SetGpsLocation(double latitude, double longitude)
    {
        ValidateCoordinates(latitude, longitude);
        SetGpsLocation(new Point(longitude, latitude) { SRID = 4326 });
    }

    public void SetGpsLocation(Point location)
    {
        ArgumentNullException.ThrowIfNull(location);

        if (location.SRID != 4326)
            location.SRID = 4326;

        ValidateCoordinates(location.Y, location.X);
        GpsLocation = location;
        UpdatedAt = DateTime.UtcNow;
    }

    public void ClearGpsLocation()
    {
        throw new InvalidOperationException(
            "Patient GPS location is required and cannot be cleared.");
    }

    private static void ValidateCoordinates(double latitude, double longitude)
    {
        if (!double.IsFinite(latitude) || latitude is < -90 or > 90)
            throw new ArgumentOutOfRangeException(nameof(latitude));

        if (!double.IsFinite(longitude) || longitude is < -180 or > 180)
            throw new ArgumentOutOfRangeException(nameof(longitude));
    }
}
