using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Pharmacy_Warehouse_Application.DTO.shared;

namespace Pharmacy_Warehouse_Application.Interfaces.imagestorage
{
    public interface IImageStorageService
    {
        Task<string> UploadPrescriptionAsync(
            IFormFile file,
            CancellationToken cancellationToken = default);

        Task DeleteAsync(
            string storageKey,
            CancellationToken cancellationToken = default);

        Task<StoredFileDto?> OpenReadAsync(string storageKey, CancellationToken cancellationToken = default);
    }
}
