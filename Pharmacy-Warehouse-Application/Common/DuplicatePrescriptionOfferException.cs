namespace Pharmacy_Warehouse_Application.Common;

public sealed class DuplicatePrescriptionOfferException : Exception
{
    public DuplicatePrescriptionOfferException(Exception innerException)
        : base("A pharmacy offer already exists for this request.", innerException)
    {
    }
}
