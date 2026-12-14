using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace pharmacy_warehouse_Domain.Models
{
    public class Warehouse : BaseEntity
    {
        private Warehouse()
        {
        }

        public Warehouse(
            Guid id,
            Guid userId,
            string name,
            string licensePhoto,
            string governorate,
            string address,
             string ownerPhone,
            string managerPhone)
        {
            if (id == Guid.Empty)
                throw new ArgumentException(
                    "Warehouse id is required.",
                    nameof(id));

            if (userId == Guid.Empty)
                throw new ArgumentException(
                    "Warehouse user id is required.",
                    nameof(userId));

            Id = id;
            UserId = userId;

            UpdateData(
                name,
                licensePhoto,
                governorate,
                address,
                 ownerPhone,
                managerPhone);

            IsActive = false;
            SearchVisible = true;
            CanReceiveOrders = true;
            CreditPurchaseEnabled = false;
        }

        public Guid Id { get; private set; }

        public Guid UserId { get; private set; }

        public string Name { get; private set; } = null!;

        public string LicensePhoto { get; private set; } = null!;

        public string Governorate { get; private set; } = null!;

        public string Address { get; private set; } = null!;

        public string OwnerPhone { get; private set; } = null!;

        public string ManagerPhone { get; private set; } = null!;

 
        public bool IsActive { get; private set; }

        public bool SearchVisible { get; private set; } = true;

        public bool CanReceiveOrders { get; private set; } = true;

        public bool CreditPurchaseEnabled { get; private set; }

        public decimal CommissionPercentage { get; private set; }

        public decimal MinOrderAmount { get; private set; }

        public User User { get; private set; } = null!;

        public ICollection<WarehouseServiceArea> ServiceAreas { get; private set; }
            = new List<WarehouseServiceArea>();

        public void Activate()
        {
            if (IsActive)
                throw new InvalidOperationException(
                    "warehouse is already active.");
            IsActive = true;
            MarkAsUpdated();
        }

        public void Deactivate()
        {
            if (!IsActive)
                throw new InvalidOperationException(
                    "warehouse is already inactive.");
            IsActive = false;
            MarkAsUpdated();
        }

        public void EnableSearch()
        {
            SearchVisible = true;
            MarkAsUpdated();
        }

        public void DisableSearch()
        {
            SearchVisible = false;
            MarkAsUpdated();
        }

        public void EnableOrderReceiving()
        {
            CanReceiveOrders = true;
            MarkAsUpdated();
        }

        public void DisableOrderReceiving()
        {
            CanReceiveOrders = false;
            MarkAsUpdated();
        }

        public void EnableCreditPurchase()
        {
            CreditPurchaseEnabled = true;
            MarkAsUpdated();
        }

        public void DisableCreditPurchase()
        {
            CreditPurchaseEnabled = false;
            MarkAsUpdated();
        }

        public void SetCommissionPercentage(decimal percentage)
        {
            if (percentage < 0 || percentage > 100)
                throw new ArgumentOutOfRangeException(
                    nameof(percentage),
                    "Commission percentage must be between 0 and 100.");

            CommissionPercentage = percentage;
            MarkAsUpdated();
        }

        public void SetMinimumOrderAmount(decimal amount)
        {
            if (amount < 0)
                throw new ArgumentOutOfRangeException(
                    nameof(amount),
                    "Minimum order amount cannot be negative.");

            MinOrderAmount = amount;
            MarkAsUpdated();
        }

        

        public bool CanReceiveNewOrders()
        {
            return IsActive && CanReceiveOrders;
        }

        public bool CanBeShownToPharmacies()
        {
            return IsActive &&
                   SearchVisible;
        }

        public void UpdateData(
            string name,
            string licensePhoto,
            string governorate,
            string address,
             string ownerPhone,
            string managerPhone)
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

            if (string.IsNullOrWhiteSpace(managerPhone))
                throw new ArgumentException(
                    "Manager phone is required.",
                    nameof(managerPhone));

            Name = name.Trim();
            LicensePhoto = licensePhoto.Trim();
            Governorate = governorate.Trim();
            Address = address.Trim();
             OwnerPhone = ownerPhone.Trim();
            ManagerPhone = managerPhone.Trim();

            MarkAsUpdated();
        }
    }
}
