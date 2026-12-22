namespace Pharmacy_Warehouse_Application.DTO.Admin;

public sealed class AdminPharmacyStatusDto
{
    public Guid Id { get; init; }
    public bool IsActive { get; init; }
    public string? DeactivationReason { get; init; }
}
