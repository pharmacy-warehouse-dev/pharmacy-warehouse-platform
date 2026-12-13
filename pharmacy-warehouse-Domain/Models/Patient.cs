using System;
using System.Collections.Generic;
using NetTopologySuite.Geometries;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace pharmacy_warehouse_Domain.Models
{
    public class Patient
    {
        private Patient()
        {
        }
        public Patient(
            Guid userId,
             string governorate,
            string district,
             string street,
            string landmark)
        {
            if (userId == Guid.Empty)
                throw new ArgumentException(
                    "User id is required.",
                    nameof(userId));

            UserId = userId;

            UpdateProfile(
                 governorate,
                district,
                 street,
                landmark);
        }
        public Guid UserId { get; private set; }

          public string? WhatsappPhone { get; private set; }

        public string Governorate { get; private set; } = null!;

        public string District { get; private set; } = null!;

        public string Street { get; private set; } = null!;

        public string Landmark { get; private set; } = null!;

        public Point? GpsLocation { get; private set; }

        public User User { get; private set; } = null!;

        public void UpdateProfile(
             string governorate,
            string district,
             string street,
            string landmark)
        {
          

            if (string.IsNullOrWhiteSpace(governorate))
                throw new ArgumentException(
                    "Governorate is required.",
                    nameof(governorate));

            if (string.IsNullOrWhiteSpace(district))
                throw new ArgumentException(
                    "District is required.",
                    nameof(district));
 

            if (string.IsNullOrWhiteSpace(street))
                throw new ArgumentException(
                    "Street is required.",
                    nameof(street));

            if (string.IsNullOrWhiteSpace(landmark))
                throw new ArgumentException(
                    "Landmark is required.",
                    nameof(landmark));

            Governorate = governorate.Trim();
            District = district.Trim();
             Street = street.Trim();
            Landmark = landmark.Trim();
        }

        public void ChangeWhatsappPhone(string? whatsappPhone)
        {
            WhatsappPhone = string.IsNullOrWhiteSpace(whatsappPhone)
                ? null
                : whatsappPhone.Trim();
        }

        public void SetGpsLocation(Point location)
        {
            GpsLocation = location;
        }

        public void ClearGpsLocation()
        {
            GpsLocation = null;
        }
    }
}
