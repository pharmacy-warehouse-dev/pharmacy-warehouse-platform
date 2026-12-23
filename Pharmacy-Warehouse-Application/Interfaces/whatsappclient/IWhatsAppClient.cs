using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.Interfaces.whatsappclient
{
    public interface IWhatsAppClient
    {
        Task SendWarehouseDisconnectedAsync(
            string phoneNumber,
            string message,
            CancellationToken cancellationToken = default);

        Task SendPharmacyAccountStatusAsync(string phoneNumber, string message, CancellationToken cancellationToken = default);

        Task SendWarehouseAccountStatusAsync(string phoneNumber, string message, CancellationToken cancellationToken = default);
    }
}
