using System.ComponentModel.DataAnnotations;

namespace Pharmacy_Warehouse_Application.DTO.Patient.prescription;

public sealed class ApproveOffersDto
{
    [Required, MinLength(1, ErrorMessage = "At least one offer must be selected.")]
    public List<Guid> OfferIds { get; init; } = [];
}
