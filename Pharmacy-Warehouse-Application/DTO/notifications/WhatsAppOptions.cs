using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.DTO.notifications
{
    public sealed class WhatsAppOptions
    {
        public string BaseUrl { get; set; }
            = "https://graph.facebook.com";

        public string ApiVersion { get; set; }
            = string.Empty;

        public string PhoneNumberId { get; set; }
            = string.Empty;

        public string AccessToken { get; set; }
            = string.Empty;

        public string DisconnectTemplateName { get; set; }
            = "warehouse_agent_disconnected";

        public string PharmacyAccountStatusTemplateName { get; set; }
            = "pharmacy_account_status_update";

        public string WarehouseAccountStatusTemplateName { get; set; }
            = "warehouse_account_status_update";

        public string LanguageCode { get; set; }
            = "ar";
    }
}
