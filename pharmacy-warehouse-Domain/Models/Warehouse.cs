using pharmacy_warehouse_Domain.Enums.UserEnums;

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
            SearchVisible = false;
            CanReceiveOrders = false;
            CreditPurchaseEnabled = false;
        }

        public string Name { get; private set; } = null!;

        public string LicensePhoto { get; private set; } = null!;

        public string Governorate { get; private set; } = null!;

        public string Address { get; private set; } = null!;

        public string OwnerPhone { get; private set; } = null!;

        public string WhatsappPhone { get; private set; } = null!;

        public bool IsActive { get; private set; }

        public bool SearchVisible { get; private set; }

        public bool CanReceiveOrders { get; private set; }

        public bool CreditPurchaseEnabled { get; private set; }

        public decimal CommissionPercentage { get; private set; }

        public decimal MinOrderAmount { get; private set; }

        public Guid? CreatedByAdminId { get; private set; }

        public Guid? ReviewedByAdminId { get; private set; }

        public string? RejectionReason { get; private set; }

        public string? DeactivationReason { get; private set; }

        public Admin? CreatedByAdmin { get; private set; }

        public Admin? ReviewedByAdmin { get; private set; }
 
        public ICollection<WarehouseServiceArea> ServiceAreas { get; private set; }
            = new List<WarehouseServiceArea>();

        public ICollection<WarehouseItem> Items { get; private set; }
    = new List<WarehouseItem>();



        public static Warehouse CreateWarehouse(
         string email,
         string phoneNumber,
         string firstName,
         string lastName,
         string name,
         string licensePhoto,
         string governorate,
         string address,
         string ownerPhone,
         string whatsappPhone,
         Guid adminId)
        {
            var warehouse = new Warehouse(
                email,
                phoneNumber,
                firstName,
                lastName,
                name,
                licensePhoto,
                governorate,
                address,
                ownerPhone,
                whatsappPhone);

            warehouse.ApproveAndActivateByAdmin(adminId);
            return warehouse;
        }

        public void ApproveAndActivateByAdmin(Guid adminId)
        {
            if (adminId == Guid.Empty)
                throw new ArgumentException("Admin id is required.", nameof(adminId));

            if (IsActive)
                throw new InvalidOperationException(
                    "Warehouse is already active.");

            // The user account is created active (IsActiveUser = true);
            // only the warehouse flag needs activating here.
            ApproveRegistration();

            IsActive = true;
            SearchVisible = true;
            CanReceiveOrders = true;
            CreatedByAdminId = adminId;
            ReviewedByAdminId = adminId;
            RejectionReason = null;
            UpdatedAt = DateTime.UtcNow;
        }
        public void Approve(Guid adminId)
        {
            if (adminId == Guid.Empty)
                throw new ArgumentException("Admin id is required.", nameof(adminId));

             ApproveRegistration();

            IsActive = true;
            SearchVisible = true;
            CanReceiveOrders = true;
            ReviewedByAdminId = adminId;
            RejectionReason = null;
            UpdatedAt = DateTime.UtcNow;
        }

        public void Reject(Guid adminId, string reason)
        {
            if (adminId == Guid.Empty)
                throw new ArgumentException("Admin id is required.", nameof(adminId));

            if (string.IsNullOrWhiteSpace(reason))
                throw new ArgumentException("A rejection reason is required.", nameof(reason));

            if (reason.Trim().Length > 1000)
                throw new ArgumentException(
                    "Rejection reason cannot exceed 1000 characters.",
                    nameof(reason));

            RejectRegistration();

            IsActive = false;
            SearchVisible = false;
            CanReceiveOrders = false;
            ReviewedByAdminId = adminId;
            RejectionReason = reason.Trim();
            UpdatedAt = DateTime.UtcNow;
        }
        public void Resubmit(
            string name,
            string licensePhoto,
            string governorate,
            string address,
            string ownerPhone,
            string whatsappPhone)
        {
            UpdateData(
                name,
                licensePhoto,
                governorate,
                address,
                ownerPhone,
                whatsappPhone);

            ResubmitRegistration(isActiveUser: true);
            IsActive = false;
            SearchVisible = false;
            CanReceiveOrders = false;
            ReviewedByAdminId = null;
            RejectionReason = null;
            DeactivationReason = null;
            UpdatedAt = DateTime.UtcNow;
        }

        public void Deactivate(string reason)
        {
            if (string.IsNullOrWhiteSpace(reason))
                throw new ArgumentException(
                    "A deactivation reason is required.", nameof(reason));

            if (ApprovalStatus != ApprovalState.Approved)
                throw new InvalidOperationException(
                    "Only an approved warehouse can be deactivated.");

            if (!IsActive)
                throw new InvalidOperationException(
                    "Warehouse is already inactive.");

            if (!IsActiveUser)
                throw new InvalidOperationException(
                    "Warehouse user is already inactive.");

            base.Deactivate();
            IsActive = false;

            DeactivationReason = reason.Trim();
            UpdatedAt = DateTime.UtcNow;
        }

        public void Reactivate()
        {
            if (ApprovalStatus != ApprovalState.Approved)
                throw new InvalidOperationException(
                    "Only an approved warehouse can be reactivated.");

            if (IsActive)
                throw new InvalidOperationException(
                    "Warehouse is already active.");

            if (IsActiveUser)
                throw new InvalidOperationException(
                    "Warehouse user is already active.");

            base.Activate();
            IsActive = true;
            DeactivationReason=null;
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

        public bool CanPurchaseOnCredit()
        {
            return IsActive && CreditPurchaseEnabled;
        }

        public bool HasActiveServiceArea()
        {
            return IsActive &&
                   ServiceAreas.Any(area => area.IsApprovedAndActive());
        }

        public bool CanBeShownToPharmacies()
        {
            return IsActive &&
                   SearchVisible &&
                   HasActiveServiceArea();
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
                    "Warehouse name is required.", nameof(name));

            if (string.IsNullOrWhiteSpace(licensePhoto))
                throw new ArgumentException(
                    "License photo is required.", nameof(licensePhoto));

            if (string.IsNullOrWhiteSpace(governorate))
                throw new ArgumentException(
                    "Governorate is required.", nameof(governorate));

            if (string.IsNullOrWhiteSpace(address))
                throw new ArgumentException(
                    "Address is required.", nameof(address));

            if (string.IsNullOrWhiteSpace(ownerPhone))
                throw new ArgumentException(
                    "Owner phone is required.", nameof(ownerPhone));

            if (string.IsNullOrWhiteSpace(whatsappPhone))
                throw new ArgumentException(
                    "WhatsApp phone is required.", nameof(whatsappPhone));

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
