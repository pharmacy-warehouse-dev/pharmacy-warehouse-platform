using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.drugs;
using Pharmacy_Warehouse_Application.DTO.shared;
using Pharmacy_Warehouse_Application.Interfaces.Admin;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;
using pharmacy_warehouse_Domain.Enums.UserEnums;
using pharmacy_warehouse_Domain.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.Services
{
    // Platform drugs: the drugs the platform itself sells, managed by
    // the admin. Unrelated to WarehouseItem (warehouse inventory
    // synced by the Agent); nothing here reads or writes warehouse
    // items, and sync never touches drugs.
    public sealed class AdminDrugService : IAdminDrugService
    {
        private readonly IAdminDrugRepository _repository;
        private readonly ICancellableUnitOfWork _unitOfWork;

        public AdminDrugService(
            IAdminDrugRepository repository,
            ICancellableUnitOfWork unitOfWork)
        {
            _repository = repository;
            _unitOfWork = unitOfWork;
        }

        public async Task<ServiceResult<PagedResponse<DrugResponseDto>>> GetDrugsAsync(
            ClaimsPrincipal principal,
            DrugListQuery query,
            CancellationToken cancellationToken = default)
        {
            var failure = ValidateAdmin<PagedResponse<DrugResponseDto>>(principal);
            if (failure is not null)
                return failure;

            query ??= new DrugListQuery();
            var pageNumber = Math.Max(1, query.PageNumber);
            var pageSize = Math.Clamp(query.PageSize, 1, 100);
            var rawSearch = string.IsNullOrWhiteSpace(query.Search)
                ? null
                : query.Search.Trim();
            var normalizedSearch = rawSearch is null
                ? null
                : ActiveIngredient.Normalize(rawSearch);

            var (items, totalCount) = await _repository.GetPagedAsync(
                normalizedSearch, rawSearch, query.IsActive,
                pageNumber, pageSize, cancellationToken);

            return ServiceResult<PagedResponse<DrugResponseDto>>.Success(
                new PagedResponse<DrugResponseDto>
                {
                    Items = items.Select(ToDto).ToArray(),
                    PageNumber = pageNumber,
                    PageSize = pageSize,
                    TotalCount = totalCount
                },
                "Drugs retrieved successfully.");
        }

        public async Task<ServiceResult<DrugResponseDto>> CreateDrugAsync(
            ClaimsPrincipal principal,
            CreateDrugDto request,
            CancellationToken cancellationToken = default)
        {
            var failure = ValidateAdmin<DrugResponseDto>(principal);
            if (failure is not null)
                return failure;

            if (request is null || string.IsNullOrWhiteSpace(request.NameAr))
                return ServiceResult<DrugResponseDto>.Failure(
                    "NameAr is required.", 400);

            if (HasInvalidIngredient(request.ActiveIngredients))
                return ServiceResult<DrugResponseDto>.Failure(
                    "Active ingredient name is required.", 400);

            if (await ExistsAsync(request.NameAr, request.NameEn,
                    request.Barcode, excludeDrugId: null, cancellationToken))
                return ServiceResult<DrugResponseDto>.Failure(
                    "A drug with this name or barcode already exists.", 409);

            try
            {
                return await _unitOfWork.ExecuteInTransactionAsync(
                    async ct =>
                    {
                        var drug = Drug.Create(
                            request.NameAr, request.NameEn, request.Barcode,
                            request.Description, 
                            request.ExpiryDate, request.Price,
                            request.DiscountPercentage);
                        await _repository.AddDrugAsync(drug, ct);
                        await SyncIngredientsAsync(
                            drug, request.ActiveIngredients, ct);
                        await _unitOfWork.SaveChangesAsync(ct);

                        return ServiceResult<DrugResponseDto>.Success(
                            ToDto(drug), "Drug created successfully.",
                            statusCode: 201);
                    },
                    result => result.Succeeded,
                    cancellationToken);
            }
            catch (ConcurrencyConflictException)
            {
                return ServiceResult<DrugResponseDto>.Failure(
                    "The catalogue changed concurrently. Retry.", 409);
            }
            catch (ArgumentException exception)
            {
                return ServiceResult<DrugResponseDto>.Failure(
                    exception.Message, 400);
            }
        }

        public async Task<ServiceResult<DrugResponseDto>> UpdateDrugAsync(
            ClaimsPrincipal principal,
            Guid id,
            UpdateDrugDto request,
            CancellationToken cancellationToken = default)
        {
            var failure = ValidateAdmin<DrugResponseDto>(principal);
            if (failure is not null)
                return failure;

            if (request is null || string.IsNullOrWhiteSpace(request.NameAr))
                return ServiceResult<DrugResponseDto>.Failure(
                    "NameAr is required.", 400);

            if (HasInvalidIngredient(request.ActiveIngredients))
                return ServiceResult<DrugResponseDto>.Failure(
                    "Active ingredient name is required.", 400);

            var drug = await _repository.GetByIdAsync(id, cancellationToken);
            if (drug is null)
                return ServiceResult<DrugResponseDto>.Failure(
                    "Drug was not found.", 404);
            if (!drug.IsActive)
            {
                return ServiceResult<DrugResponseDto>.Failure(
                  "Drug was not active.", 409);
            }

            if (await ExistsAsync(request.NameAr, request.NameEn,
                    request.Barcode, excludeDrugId: id, cancellationToken))
                return ServiceResult<DrugResponseDto>.Failure(
                    "A drug with this name or barcode already exists.", 409);

            try
            {
                return await _unitOfWork.ExecuteInTransactionAsync(
                    async ct =>
                    {
                        drug.UpdateDetails(
                            request.NameAr, request.NameEn, request.Barcode,
                            request.Description, 
                            request.ExpiryDate, request.Price,
                            request.DiscountPercentage);
                        // Null keeps the current ingredients; an
                        // empty list clears them.
                        if (request.ActiveIngredients is not null)
                            await SyncIngredientsAsync(
                                drug, request.ActiveIngredients, ct);
                        await _unitOfWork.SaveChangesAsync(ct);

                        return ServiceResult<DrugResponseDto>.Success(
                            ToDto(drug), "Drug updated successfully.");
                    },
                    result => result.Succeeded,
                    cancellationToken);
            }
            catch (ConcurrencyConflictException)
            {
                return ServiceResult<DrugResponseDto>.Failure(
                    "The catalogue changed concurrently. Retry.", 409);
            }
            catch (ArgumentException exception)
            {
                return ServiceResult<DrugResponseDto>.Failure(
                    exception.Message, 400);
            }
        }

        public async Task<ServiceResult<DrugResponseDto>> DeactivateDrugAsync(
            ClaimsPrincipal principal,
            Guid id,
            CancellationToken cancellationToken = default)
        {
            var failure = ValidateAdmin<DrugResponseDto>(principal);
            if (failure is not null)
                return failure;

            var drug = await _repository.GetByIdAsync(id, cancellationToken);
            if (drug is null)
                return ServiceResult<DrugResponseDto>.Failure(
                    "Drug was not found.", 404);

            // Idempotent: deactivating an inactive drug is a no-op
            // success. The row stays, so old orders are untouched.
            if (drug.IsActive)
            {
                drug.Deactivate(drug);
                await _unitOfWork.SaveChangesAsync(cancellationToken);
            }

            return ServiceResult<DrugResponseDto>.Success(
                ToDto(drug), "Drug deactivated successfully.");
        }

        public async Task<ServiceResult<DrugResponseDto>> reactivateDrugAsync(
          ClaimsPrincipal principal,
          Guid id,
          CancellationToken cancellationToken = default)
        {
            var failure = ValidateAdmin<DrugResponseDto>(principal);
            if (failure is not null)
                return failure;

            var drug = await _repository.GetByIdAsync(id, cancellationToken);
            if (drug is null)
                return ServiceResult<DrugResponseDto>.Failure(
                    "Drug was not found.", 404);

            // Idempotent: reactivating an active drug is a no-op
            // success. The row stays, so old orders are untouched.
            if (!drug.IsActive)
            {
                drug.Activate(drug);
                await _unitOfWork.SaveChangesAsync(cancellationToken);
            }

            return ServiceResult<DrugResponseDto>.Success(
                ToDto(drug), "Drug reactivated successfully.");
        }


        // Replace the drug's ingredient set with the requested one,
        // get-or-creating ingredients by normalized name.
        private async Task SyncIngredientsAsync(
            Drug drug,
            IReadOnlyList<DrugIngredientInputDto>? requested,
            CancellationToken cancellationToken)
        {
          //database ingredients:1,2,3,4,5,6,7
          //drug has ingredients:
          //request has intregient:3,4,5,6,8,9,55


            //3,4,5,6
            var requestedByNormalized = (requested
                    ?? Array.Empty<DrugIngredientInputDto>())
                .GroupBy(x => ActiveIngredient.Normalize(x.Name))
                .ToDictionary(g => g.Key, g => g.First());
            //3,4,5,6
            var ingredients = (await _repository
                    .GetActiveIngredientsByNormalizedNamesAsync(
                        requestedByNormalized.Keys.ToArray(), cancellationToken))
                .ToDictionary(x => x.NormalizedName);
            
            foreach (var (normalized, dto) in requestedByNormalized)
            {
                if (!ingredients.TryGetValue(normalized, out var ingredient))
                {
                    ingredient = ActiveIngredient.Create(dto.Name!);
                    await _repository.AddActiveIngredientAsync(
                        ingredient, cancellationToken);
                    ingredients[normalized] = ingredient;
                }
            }

            var wantedIds = ingredients.Values.Select(x => x.Id).ToHashSet();

            foreach (var link in drug.DrugActiveIngredients
                         .Where(x => !wantedIds.Contains(x.ActiveIngredientId))
                         .ToList())
            {
                drug.DrugActiveIngredients.Remove(link);
            }

            foreach (var (normalized, dto) in requestedByNormalized)
            {
                var ingredient = ingredients[normalized];
                var existing = drug.DrugActiveIngredients
                    .FirstOrDefault(x => x.ActiveIngredientId == ingredient.Id);

                if (existing is null)
                    drug.AddActiveIngredient(ingredient, dto.Note);
                else
                    existing.UpdateNote(dto.Note);
            }
        }

        private static bool HasInvalidIngredient(
            IReadOnlyList<DrugIngredientInputDto>? ingredients)
            => ingredients is not null && ingredients.Any(x =>
                x is null || string.IsNullOrWhiteSpace(x.Name));

        private Task<bool> ExistsAsync(
            string nameAr,
            string? nameEn,
            string? barcode,
            Guid? excludeDrugId,
            CancellationToken cancellationToken)
            => _repository.ExistsByNameOrBarcodeAsync(
                ActiveIngredient.Normalize(nameAr),
                ActiveIngredient.Normalize(nameEn),
                string.IsNullOrWhiteSpace(barcode) ? null : barcode.Trim(),
                excludeDrugId,
                cancellationToken);

        private static ServiceResult<T>? ValidateAdmin<T>(ClaimsPrincipal principal)
        {
            if (principal.Identity?.IsAuthenticated != true)
                return ServiceResult<T>.Failure("Authentication is required.", 401);

            if (!principal.IsInRole(UserType.Admin.ToString()))
                return ServiceResult<T>.Failure(
                    "Only an admin can manage drugs.", 403);

            return null;
        }

        private static DrugResponseDto ToDto(Drug drug)
            => new()
            {
                Id = drug.Id,
                NameAr = drug.NameAr,
                NameEn = drug.NameEn,
                Barcode = drug.Barcode,
                Description = drug.Description,
                 ExpiryDate = drug.ExpiryDate,
                Price = drug.Price,
                DiscountPercentage = drug.DiscountPercentage,
                NetPrice = drug.GetNetPrice(),
                IsActive = drug.IsActive,
                ActiveIngredients = drug.DrugActiveIngredients
                    .Select(x => new DrugActiveIngredientDto
                    {
                        Id = x.ActiveIngredientId,
                        Name = x.ActiveIngredient?.Name ?? string.Empty,
                        Note = x.Note
                    })
                    .ToArray(),
                CreatedAt = drug.CreatedAt,
                UpdatedAt = drug.UpdatedAt
            };
    }
}
