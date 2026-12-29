
using Microsoft.EntityFrameworkCore;
using Pharmacy_Warehouse_Application.DTO.Auth;
using Pharmacy_Warehouse_Application.DTO.shared;
using Pharmacy_Warehouse_Application.DTO.Warehouse;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;
using pharmacy_warehouse_Domain.Enums.UserEnums;
using pharmacy_warehouse_Domain.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace pharmacy_warehouse_Infrastructure.Persistence.Repositories
{

    public sealed class AdminWarehouseRepository : IAdminWarehouseRepository
    {

             private readonly ApplicationDbContext _dbContext;

            public AdminWarehouseRepository(ApplicationDbContext dbContext)
            {
                _dbContext = dbContext;
            }

            public Task<bool> IsActiveSuperAdminAsync(
                Guid userId,
                CancellationToken cancellationToken = default)
            {
                return _dbContext.Admins
                    .AsNoTracking()
                    .AnyAsync(
                        admin => admin.Id == userId &&
                                 admin.Role == AdminRole.SuperAdmin &&
                                 admin.IsActiveUser &&
                                 admin.ApprovalStatus == ApprovalState.Approved,
                        cancellationToken);
            }

            public async Task<PagedResponse<AdminWarehouseListItemDto>> GetAllAsync(
                AdminWarehouseListQuery query,
                CancellationToken cancellationToken = default)
            {
                IQueryable<Warehouse> warehouses = _dbContext.Warehouses.AsNoTracking();
                var status = query.Status ?? ApprovalState.Pending;
                warehouses = warehouses.Where(warehouse => warehouse.ApprovalStatus == status);

                if (!string.IsNullOrWhiteSpace(query.Governorate))
                {
                    var governorate = query.Governorate.Trim();
                    warehouses = warehouses.Where(warehouse =>
                        EF.Functions.ILike(warehouse.Governorate, governorate));
                }

                if (!string.IsNullOrWhiteSpace(query.Name))
                {
                    var namePattern = $"%{EscapeLikePattern(query.Name.Trim())}%";
                    warehouses = warehouses.Where(warehouse =>
                        EF.Functions.ILike(warehouse.Name, namePattern));
                }

                if (!string.IsNullOrWhiteSpace(query.Search))
                {
                    var searchPattern = $"%{EscapeLikePattern(query.Search.Trim())}%";
                    warehouses = warehouses.Where(warehouse =>
                        EF.Functions.ILike(warehouse.Name, searchPattern) ||
                        EF.Functions.ILike(warehouse.Email!, searchPattern) ||
                        EF.Functions.ILike(warehouse.PhoneNumber!, searchPattern) ||
                        EF.Functions.ILike(warehouse.OwnerPhone, searchPattern) ||
                        EF.Functions.ILike(warehouse.WhatsappPhone, searchPattern));
                }

                var totalCount = await warehouses.CountAsync(cancellationToken);
                var items = await warehouses
                    .OrderByDescending(warehouse => warehouse.CreatedAt)
                    .ThenBy(warehouse => warehouse.Id)
                    .Skip((query.PageNumber - 1) * query.PageSize)
                    .Take(query.PageSize)
                    .Select(warehouse => new AdminWarehouseListItemDto
                    {
                        Id = warehouse.Id,
                        Name = warehouse.Name,
                        Email = warehouse.Email!,
                        PhoneNumber = warehouse.PhoneNumber!,
                        Governorate = warehouse.Governorate,
                        ApprovalStatus = warehouse.ApprovalStatus,
                        IsActive = warehouse.IsActive,
                        CreatedAt = warehouse.CreatedAt
                    })
                    .ToListAsync(cancellationToken);

                return new PagedResponse<AdminWarehouseListItemDto>
                {
                    Items = items,
                    PageNumber = query.PageNumber,
                    PageSize = query.PageSize,
                    TotalCount = totalCount
                };
            }

            public Task<AdminWarehouseDetailsDto?> GetDetailsByIdAsync(
                Guid id,
                CancellationToken cancellationToken = default)
            {
                return _dbContext.Warehouses
                    .AsNoTracking()
                    .Where(warehouse => warehouse.Id == id)
                    .Select(warehouse => new AdminWarehouseDetailsDto
                    {
                        User = new ResponseUserDto
                        {
                            Id = warehouse.Id,
                            PublicId = warehouse.PublicId,
                            UserName = warehouse.UserName!,
                            FirstName = warehouse.FirstName,
                            LastName = warehouse.LastName,
                            PhoneNumber = warehouse.PhoneNumber!,
                            Email = warehouse.Email!,
                            AccountType = warehouse.AccountType,
                            ApprovalStatus = warehouse.ApprovalStatus,
                            IsActiveUser = warehouse.IsActiveUser,
                            CreatedAt = warehouse.CreatedAt,
                            UpdatedAt = warehouse.UpdatedAt,
                            ReviewedAt = warehouse.ReviewedAt
                        },
                        Warehouse = new WarehouseCurrentUserDetailsDto
                        {
                            Name = warehouse.Name,
                            LicensePhoto = warehouse.LicensePhoto,
                            Governorate = warehouse.Governorate,
                            Address = warehouse.Address,
                            OwnerPhone = warehouse.OwnerPhone,
                            WhatsappPhone = warehouse.WhatsappPhone,
                            IsActive = warehouse.IsActive,
                            SearchVisible = warehouse.SearchVisible,
                            CanReceiveOrders = warehouse.CanReceiveOrders,
                            CreditPurchaseEnabled = warehouse.CreditPurchaseEnabled,
                            CommissionPercentage = warehouse.CommissionPercentage,
                            MinOrderAmount = warehouse.MinOrderAmount,
                            RejectionReason = warehouse.RejectionReason,
                            DeactivationReason = warehouse.DeactivationReason
                        },
                        CreatedByAdminId = warehouse.CreatedByAdminId,
                        ReviewedByAdminId = warehouse.ReviewedByAdminId,
                        RejectionReason = warehouse.RejectionReason,
                        DeactivationReason = warehouse.DeactivationReason,
                        ReviewedAt = warehouse.ReviewedAt
                    })
                    .FirstOrDefaultAsync(cancellationToken);
            }

            public Task<Warehouse?> GetByIdForUpdateAsync(
                Guid id,
                CancellationToken cancellationToken = default)
            {
            return _dbContext.Warehouses
                .Include(warehouse => warehouse.Items)
                .FirstOrDefaultAsync(warehouse => warehouse.Id == id, cancellationToken);
        }

            public async Task AddServiceAreaAsync(
                WarehouseServiceArea serviceArea,
                CancellationToken cancellationToken = default)
            {
                await _dbContext.WarehouseServiceAreas.AddAsync(serviceArea, cancellationToken);
            }

            public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
            {
                return _dbContext.SaveChangesAsync(cancellationToken);
            }

            public async Task<int> SaveChangesWithWhatsAppNotificationAsync(
                Notification notification,
                CancellationToken cancellationToken = default)
            {
                _dbContext.Notifications.Add(notification);
                return await _dbContext.SaveChangesAsync(cancellationToken);
            }

            private static string EscapeLikePattern(string value) =>
                value.Replace("\\", "\\\\", StringComparison.Ordinal)
                    .Replace("%", "\\%", StringComparison.Ordinal)
                    .Replace("_", "\\_", StringComparison.Ordinal);
        }

    
}
