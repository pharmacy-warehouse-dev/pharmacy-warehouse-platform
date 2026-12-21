using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Pharmacy_Warehouse_Application.DTO.shared;
using Pharmacy_Warehouse_Application.Interfaces.imagestorage;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.Services
{
    public sealed class LocalImageStorageService
         : IImageStorageService
    {
        private const long MaxFileSize = 10 * 1024 * 1024;

        private static readonly IReadOnlyDictionary<string, string> AllowedTypes =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                [".jpg"] = "image/jpeg",
                [".jpeg"] = "image/jpeg",
                [".png"] = "image/png",
                [".webp"] = "image/webp"
            };

        private readonly string _rootPath;

        public LocalImageStorageService(
            IHostEnvironment environment,
            IOptions<FileStorageOptions> options)
        {
            var configuredPath = options.Value.RootPath;

            _rootPath = Path.IsPathRooted(configuredPath)
                ? configuredPath
                : Path.Combine(
                    environment.ContentRootPath,
                    configuredPath);
        }

        public async Task<string> UploadPrescriptionAsync(
            IFormFile file,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(file);

            ValidateFileMetadata(file);

            var extension =
                Path.GetExtension(file.FileName).ToLowerInvariant();

            await ValidateFileSignatureAsync(
                file,
                extension,
                cancellationToken);

            var year = DateTime.UtcNow.Year.ToString();
            var month = DateTime.UtcNow.Month.ToString("D2");
            var folder = Path.Combine(
                "prescriptions",
                year,
                month);

            var storageKey = Path.Combine(
                folder,
                $"{Guid.NewGuid():N}{extension}")
                .Replace('\\', '/');

            var absolutePath = GetSafeAbsolutePath(storageKey);

            Directory.CreateDirectory(
                Path.GetDirectoryName(absolutePath)!);

            try
            {
                await using var input = file.OpenReadStream();
                await using var output = new FileStream(
                    absolutePath,
                    FileMode.CreateNew,
                    FileAccess.Write,
                    FileShare.None,
                    bufferSize: 81920,
                    useAsync: true);

                await input.CopyToAsync(
                    output,
                    cancellationToken);

                return storageKey;
            }
            catch
            {
                if (File.Exists(absolutePath))
                {
                    File.Delete(absolutePath);
                }

                throw;
            }
        }

        public Task DeleteAsync(
            string storageKey,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(storageKey))
            {
                return Task.CompletedTask;
            }

            var absolutePath = GetSafeAbsolutePath(storageKey);

            if (File.Exists(absolutePath))
            {
                File.Delete(absolutePath);
            }

            return Task.CompletedTask;
        }

        public Task<StoredFileDto?> OpenReadAsync(string storageKey, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (string.IsNullOrWhiteSpace(storageKey))
                return Task.FromResult<StoredFileDto?>(null);

            var absolutePath = GetSafeAbsolutePath(storageKey);
            if (!File.Exists(absolutePath))
                return Task.FromResult<StoredFileDto?>(null);

            var extension = Path.GetExtension(absolutePath);
            if (!AllowedTypes.TryGetValue(extension, out var contentType))
                return Task.FromResult<StoredFileDto?>(null);

            Stream content = new FileStream(absolutePath, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true);
            return Task.FromResult<StoredFileDto?>(new StoredFileDto(content, contentType, Path.GetFileName(absolutePath)));
        }

        private static void ValidateFileMetadata(
            IFormFile file)
        {
            if (file.Length <= 0)
            {
                throw new InvalidDataException(
                    "Prescription file cannot be empty.");
            }

            if (file.Length > MaxFileSize)
            {
                throw new InvalidDataException(
                    "Prescription file cannot exceed 10 MB.");
            }

            var extension =
                Path.GetExtension(file.FileName);

            if (!AllowedTypes.TryGetValue(
                extension,
                out var expectedContentType))
            {
                throw new InvalidDataException(
                    "Only JPG, PNG and WebP files are allowed.");
            }

            if (!string.Equals(
                file.ContentType,
                expectedContentType,
                StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidDataException(
                    "File content type does not match its extension.");
            }
        }

        private static async Task ValidateFileSignatureAsync(
            IFormFile file,
            string extension,
            CancellationToken cancellationToken)
        {
            await using var stream = file.OpenReadStream();
            var header = new byte[12];
            var read = 0;
            while (read < header.Length)
            {
                var bytesRead = await stream.ReadAsync(
                    header.AsMemory(read),
                    cancellationToken);

                if (bytesRead == 0)
                    break;

                read += bytesRead;
            }

            var valid = extension switch
            {
                ".jpg" or ".jpeg" =>
                    read >= 3 &&
                    header[0] == 0xFF &&
                    header[1] == 0xD8 &&
                    header[2] == 0xFF,

                ".png" =>
                    read >= 8 &&
                    header[0] == 0x89 &&
                    header[1] == 0x50 &&
                    header[2] == 0x4E &&
                    header[3] == 0x47 &&
                    header[4] == 0x0D &&
                    header[5] == 0x0A &&
                    header[6] == 0x1A &&
                    header[7] == 0x0A,

                ".webp" =>
                    read >= 12 &&
                    header[0] == (byte)'R' &&
                    header[1] == (byte)'I' &&
                    header[2] == (byte)'F' &&
                    header[3] == (byte)'F' &&
                    header[8] == (byte)'W' &&
                    header[9] == (byte)'E' &&
                    header[10] == (byte)'B' &&
                    header[11] == (byte)'P',

                _ => false
            };

            if (!valid)
            {
                throw new InvalidDataException(
                    "The uploaded file content does not match its type.");
            }
        }

        private string GetSafeAbsolutePath(
            string storageKey)
        {
            var normalizedKey =
                storageKey.Replace('\\', '/').TrimStart('/');

            if (normalizedKey.Contains("../", StringComparison.Ordinal) ||
                normalizedKey.Contains("..\\", StringComparison.Ordinal))
            {
                throw new InvalidDataException(
                    "Invalid storage key.");
            }

            var root =
                Path.GetFullPath(_rootPath + Path.DirectorySeparatorChar);

            var fullPath =
                Path.GetFullPath(
                    Path.Combine(_rootPath, normalizedKey));

            if (!fullPath.StartsWith(
                root,
                StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidDataException(
                    "Invalid storage path.");
            }

            return fullPath;
        }
    }

}
