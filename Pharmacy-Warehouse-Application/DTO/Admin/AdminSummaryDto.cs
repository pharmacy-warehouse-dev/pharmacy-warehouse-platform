namespace Pharmacy_Warehouse_Application.DTO.Admin;

public sealed class AdminSummaryDto
{
    public int PendingPharmacies { get; init; }
    public int ApprovedPharmacies { get; init; }
    public int RejectedPharmacies { get; init; }
    public int PendingWarehouses { get; init; }
    public int ApprovedWarehouses { get; init; }
    public int RejectedWarehouses { get; init; }
    public int PendingAdmins { get; init; }
    public int ApprovedAdmins { get; init; }
    public int RejectedAdmins { get; init; }
}
