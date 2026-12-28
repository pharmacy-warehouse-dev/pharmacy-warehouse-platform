using Pharmacy_Warehouse_Application.DTO.Pharmacy;

namespace Pharmacy_Warehouse_Application.DTO.Admin;

public sealed class AdminPharmacyBranchDetailsDto : PharmacyBranchDto
{
    public string ParentPharmacyName { get; init; }
}
