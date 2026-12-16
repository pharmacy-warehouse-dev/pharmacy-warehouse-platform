namespace pharmacy_warehouse_Domain.Models
{
    public class Warehouse : User
    {
        private Warehouse()
        {
        }

        public Warehouse(
            string email,
            string phoneNumber,
            string firstName,
            string lastName,
            string name,
            string licensePhoto,
            string governorate,
            string address,
            string ownerPhone,
            string whatsappPhone)
            : base(
                email,
                phoneNumber,
                firstName,
                lastName,
                Enums.UserEnums.UserType.Warehouse)
        {
            UpdateData(
                name,
                licensePhoto,
                governorate,
                address,
                ownerPhone,
                whatsappPhone);

            IsActive = false;
            SearchVisible = true;
            CanReceiveOrders = true;
            CreditPurchaseEnabled = false;
        }

        public string Name { get; private set; } = null!;

        public string LicensePhoto { get; private set; } = null!;

        public string Governorate { get; private set; } = null!;

        public string Address { get; private set; } = null!;

        public string OwnerPhone { get; private set; } = null!;

        public string WhatsappPhone { get; private set; } = null!;

        public bool IsActive { get; private set; }

        public bool SearchVisible { get; private set; } = true;

        public bool CanReceiveOrders { get; private set; } = true;

        public bool CreditPurchaseEnabled { get; private set; }

        public decimal CommissionPercentage { get; private set; }

        public decimal MinOrderAmount { get; private set; }

        public ICollection<WarehouseServiceArea> ServiceAreas { get; private set; }
            = new List<WarehouseServiceArea>();

        public void Activate()
        {
            if (ApprovalStatus != Enums.UserEnums.ApprovalState.Approved)
                throw new InvalidOperationException(
                    "Warehouse must be approved before it can be activated.");

            if (IsActive)
                throw new InvalidOperationException(
                    "Warehouse is already active.");

            IsActive = true;
            UpdatedAt = DateTime.UtcNow;
        }

        public void Deactivate()
        {
            if (!IsActive)
                throw new InvalidOperationException(
                    "Warehouse is already inactive.");

            IsActive = false;
            UpdatedAt = DateTime.UtcNow;
        }

        public void EnableSearch()
        {
            SearchVisible = true;
            UpdatedAt = DateTime.UtcNow;
        }

        public void DisableSearch()
        {
            SearchVisible = false;
            UpdatedAt = DateTime.UtcNow;
        }

        public void EnableOrderReceiving()
        {
            CanReceiveOrders = true;
            UpdatedAt = DateTime.UtcNow;
        }

        public void DisableOrderReceiving()
        {
            CanReceiveOrders = false;
            UpdatedAt = DateTime.UtcNow;
        }

        public void EnableCreditPurchase()
        {
            CreditPurchaseEnabled = true;
            UpdatedAt = DateTime.UtcNow;
        }

        public void DisableCreditPurchase()
        {
            CreditPurchaseEnabled = false;
            UpdatedAt = DateTime.UtcNow;
        }

        public void SetCommissionPercentage(decimal percentage)
        {
            if (percentage < 0 || percentage > 100)
                throw new ArgumentOutOfRangeException(
                    nameof(percentage),
                    "Commission percentage must be between 0 and 100.");

            CommissionPercentage = percentage;
            UpdatedAt = DateTime.UtcNow;
        }

        public void SetMinimumOrderAmount(decimal amount)
        {
            if (amount < 0)
                throw new ArgumentOutOfRangeException(
                    nameof(amount),
                    "Minimum order amount cannot be negative.");

            MinOrderAmount = amount;
            UpdatedAt = DateTime.UtcNow;
        }

        public bool CanReceiveNewOrders()
        {
            return IsActive && CanReceiveOrders;
        }

        public bool CanBeShownToPharmacies()
        {
            return IsActive && SearchVisible;
        }

        public void UpdateData(
            string name,
            string licensePhoto,
            string governorate,
            string address,
            string ownerPhone,
            string whatsappPhone)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException(
                    "Warehouse name is required.",
                    nameof(name));

            if (string.IsNullOrWhiteSpace(licensePhoto))
                throw new ArgumentException(
                    "License photo is required.",
                    nameof(licensePhoto));

            if (string.IsNullOrWhiteSpace(governorate))
                throw new ArgumentException(
                    "Governorate is required.",
                    nameof(governorate));

            if (string.IsNullOrWhiteSpace(address))
                throw new ArgumentException(
                    "Address is required.",
                    nameof(address));

            if (string.IsNullOrWhiteSpace(ownerPhone))
                throw new ArgumentException(
                    "Owner phone is required.",
                    nameof(ownerPhone));

            if (string.IsNullOrWhiteSpace(whatsappPhone))
                throw new ArgumentException(
                    "WhatsApp phone is required.",
                    nameof(whatsappPhone));

            Name = name.Trim();
            LicensePhoto = licensePhoto.Trim();
            Governorate = governorate.Trim();
            Address = address.Trim();
            OwnerPhone = ownerPhone.Trim();
            WhatsappPhone = whatsappPhone.Trim();

            UpdatedAt = DateTime.UtcNow;
        }
    }
}
