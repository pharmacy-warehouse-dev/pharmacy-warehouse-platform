using Microsoft.AspNetCore.Http;
using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.shared;
using Pharmacy_Warehouse_Application.DTO.Support;
using Pharmacy_Warehouse_Application.Interfaces.currentuser;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;
using Pharmacy_Warehouse_Application.Interfaces.pharmacy;
using Pharmacy_Warehouse_Application.Interfaces.support;
using pharmacy_warehouse_Domain.Enums.agentenum;
using pharmacy_warehouse_Domain.Enums.supportenums;
using pharmacy_warehouse_Domain.Enums.UserEnums;
using pharmacy_warehouse_Domain.Models;

namespace Pharmacy_Warehouse_Application.Services;

// Support tickets opened by pharmacy admin, branch employee, or
// warehouse. Order-linked tickets notify the other side in-app.
public sealed class SupportTicketService : ISupportTicketService
{
    private readonly ICurrentUserService _currentUser;
    private readonly IPharmacyAccessService _pharmacyAccess;
    private readonly ICancellableRepository<User> _userRepository;
    private readonly ICancellableRepository<Warehouse> _warehouseRepository;
    private readonly ICancellableRepository<PharmacyEmployee> _employeeRepository;
    private readonly ICancellableRepository<Order> _orderRepository;
    private readonly ICancellableRepository<SupportTicket> _ticketRepository;
    private readonly ICancellableRepository<SupportMessage> _messageRepository;
    private readonly ICancellableRepository<Notification> _notificationRepository;
    private readonly ICancellableUnitOfWork _unitOfWork;

    public SupportTicketService(ICurrentUserService currentUser, IPharmacyAccessService pharmacyAccess,
        ICancellableRepository<User> userRepository, ICancellableRepository<Warehouse> warehouseRepository,
        ICancellableRepository<PharmacyEmployee> employeeRepository, ICancellableRepository<Order> orderRepository,
        ICancellableRepository<SupportTicket> ticketRepository, ICancellableRepository<SupportMessage> messageRepository,
        ICancellableRepository<Notification> notificationRepository, ICancellableUnitOfWork unitOfWork)
    {
        _currentUser = currentUser;
        _pharmacyAccess = pharmacyAccess;
        _userRepository = userRepository;
        _warehouseRepository = warehouseRepository;
        _employeeRepository = employeeRepository;
        _orderRepository = orderRepository;
        _ticketRepository = ticketRepository;
        _messageRepository = messageRepository;
        _notificationRepository = notificationRepository;
        _unitOfWork = unitOfWork;
    }

    internal sealed record SupportActor(Guid UserId, bool IsPharmacyAdmin, bool IsBranchEmployee, bool IsWarehouse,
        Guid? PharmacyId, Guid? BranchId, Guid? WarehouseId);

    public async Task<ServiceResult<SupportTicketDetailDto>> CreateTicketAsync(CreateSupportTicketRequestDto? request, CancellationToken cancellationToken = default)
    {
        if (request?.Type is not SupportTicketType type || !Enum.IsDefined(type)
            || string.IsNullOrWhiteSpace(request.Subject) || string.IsNullOrWhiteSpace(request.Body))
            return ServiceResult<SupportTicketDetailDto>.Failure("Type, subject, and body are required.", StatusCodes.Status400BadRequest);
        if (type is SupportTicketType.OrderCancellation or SupportTicketType.Dispute && request.OrderId is null)
            return ServiceResult<SupportTicketDetailDto>.Failure("An order is required for this ticket type.", StatusCodes.Status400BadRequest);

        var actorResult = await ResolveActorAsync(cancellationToken);
        if (!actorResult.Succeeded)
            return ServiceResult<SupportTicketDetailDto>.Failure(actorResult.Message, actorResult.StatusCode, actorResult.Errors);
        var actor = actorResult.Data!;

        Order? order = null;
        if (request.OrderId is Guid orderId)
        {
            order = await _orderRepository.GetByIdAsync(orderId, cancellationToken);
            if (order is null || !OwnsOrder(actor, order))
                return ServiceResult<SupportTicketDetailDto>.Failure("Order was not found.", StatusCodes.Status404NotFound);

            if (type == SupportTicketType.OrderCancellation)
            {
                var existing = await _ticketRepository.FirstOrDefaultAsync(
                    ticket => ticket.OrderId == orderId
                        && ticket.Type == SupportTicketType.OrderCancellation
                        && (ticket.Status == SupportTicketStatus.Open || ticket.Status == SupportTicketStatus.InProgress),
                    cancellationToken);
                if (existing is not null)
                    return ServiceResult<SupportTicketDetailDto>.Failure(
                        "An open cancellation ticket already exists for this order.", StatusCodes.Status409Conflict);
            }
        }

        try
        {
            var ticket = new SupportTicket(actor.UserId, type, request.OrderId, request.Subject);
            var message = new SupportMessage(ticket.Id, actor.UserId, request.Body);
            await _ticketRepository.AddAsync(ticket, cancellationToken);
            await _messageRepository.AddAsync(message, cancellationToken);

            if (order is not null)
            {
                var otherSideId = actor.IsWarehouse ? order.PharmacyId : order.WarehouseId;
                await _notificationRepository.AddAsync(
                    Notification.CreateNotification(otherSideId, NotificationType.InApp,
                        $"A {type} support ticket was opened for order {order.OrderNumber}: {ticket.Subject}"),
                    cancellationToken);
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return ServiceResult<SupportTicketDetailDto>.Success(
                MapDetail(ticket, order, [message]), "Support ticket created successfully.", StatusCodes.Status201Created);
        }
        catch (ArgumentException exception)
        {
            return ServiceResult<SupportTicketDetailDto>.Failure(exception.Message, StatusCodes.Status400BadRequest);
        }
        catch (ConcurrencyConflictException)
        {
            return ServiceResult<SupportTicketDetailDto>.Failure(
                "An open cancellation ticket already exists for this order.", StatusCodes.Status409Conflict);
        }
    }

    public async Task<ServiceResult<PagedResponse<SupportTicketSummaryDto>>> GetMyTicketsAsync(SupportTicketListQuery query, CancellationToken cancellationToken = default)
    {
        query ??= new SupportTicketListQuery();
        if (query.PageNumber < 1 || query.PageSize is < 1 or > 100)
            return ServiceResult<PagedResponse<SupportTicketSummaryDto>>.Failure("Page number must be at least 1 and page size between 1 and 100.", StatusCodes.Status400BadRequest);
        if (query.Status is not null && !Enum.IsDefined(query.Status.Value))
            return ServiceResult<PagedResponse<SupportTicketSummaryDto>>.Failure("Status is not valid.", StatusCodes.Status400BadRequest);
        if (query.Type is not null && !Enum.IsDefined(query.Type.Value))
            return ServiceResult<PagedResponse<SupportTicketSummaryDto>>.Failure("Type is not valid.", StatusCodes.Status400BadRequest);

        var actorResult = await ResolveActorAsync(cancellationToken);
        if (!actorResult.Succeeded)
            return ServiceResult<PagedResponse<SupportTicketSummaryDto>>.Failure(actorResult.Message, actorResult.StatusCode, actorResult.Errors);
        var actor = actorResult.Data!;

        var openerIds = new List<Guid> { actor.UserId };
        if (actor.IsPharmacyAdmin && actor.PharmacyId is Guid pharmacyId)
        {
            var employees = await _employeeRepository.ToListAsync(
                _employeeRepository.Query().Where(employee => employee.ParentPharmacyId == pharmacyId), cancellationToken);
            openerIds.AddRange(employees.Select(employee => employee.Id));
        }

        var ticketsQuery = _ticketRepository.Query().Where(ticket => openerIds.Contains(ticket.OpenedByUserId));
        if (query.Status is not null)
            ticketsQuery = ticketsQuery.Where(ticket => ticket.Status == query.Status.Value);
        if (query.Type is not null)
            ticketsQuery = ticketsQuery.Where(ticket => ticket.Type == query.Type.Value);

        var all = await _ticketRepository.ToListAsync(
            ticketsQuery.OrderByDescending(ticket => ticket.CreatedAt), cancellationToken);
        var page = all.Skip((query.PageNumber - 1) * query.PageSize).Take(query.PageSize).ToList();
        var orderNumbers = await LoadOrderNumbersAsync(page, cancellationToken);

        return ServiceResult<PagedResponse<SupportTicketSummaryDto>>.Success(new PagedResponse<SupportTicketSummaryDto>
        {
            Items = page.Select(ticket => MapSummary(ticket, orderNumbers.GetValueOrDefault(ticket.OrderId ?? Guid.Empty))).ToList(),
            PageNumber = query.PageNumber,
            PageSize = query.PageSize,
            TotalCount = all.Count
        }, "Support tickets retrieved successfully.");
    }

    internal async Task<ServiceResult<SupportActor>> ResolveActorAsync(CancellationToken cancellationToken)
    {
        if (_currentUser.UserId is not Guid userId || userId == Guid.Empty)
            return ServiceResult<SupportActor>.Failure("Authentication is required.", StatusCodes.Status401Unauthorized);

        var user = await _userRepository.GetByIdAsync(userId, cancellationToken);
        if (user is null)
            return ServiceResult<SupportActor>.Failure("Account was not found.", StatusCodes.Status404NotFound);

        switch (user.AccountType)
        {
            case UserType.Pharmacy:
            {
                var accessResult = await _pharmacyAccess.GetCurrentAsync(requireOperating: true, cancellationToken);
                if (!accessResult.Succeeded)
                    return ServiceResult<SupportActor>.Failure(accessResult.Message, accessResult.StatusCode, accessResult.Errors);
                var access = accessResult.Data!;
                return ServiceResult<SupportActor>.Success(new SupportActor(
                    userId, access.IsPharmacyAdmin, access.IsBranchEmployee, false,
                    access.Pharmacy.Id, access.Branch?.Id, null), string.Empty);
            }
            case UserType.Warehouse:
            {
                var warehouse = await _warehouseRepository.GetByIdAsync(userId, cancellationToken);
                if (warehouse is null)
                    return ServiceResult<SupportActor>.Failure("Warehouse account was not found.", StatusCodes.Status404NotFound);
                if (!warehouse.IsActive || warehouse.ApprovalStatus != ApprovalState.Approved)
                    return ServiceResult<SupportActor>.Failure("Your warehouse must be active and approved to access this resource.", StatusCodes.Status403Forbidden);
                return ServiceResult<SupportActor>.Success(new SupportActor(
                    userId, false, false, true, null, null, warehouse.Id), string.Empty);
            }
            default:
                return ServiceResult<SupportActor>.Failure("This account cannot open support tickets.", StatusCodes.Status403Forbidden);
        }
    }

    internal static bool OwnsOrder(SupportActor actor, Order order)
    {
        if (actor.IsWarehouse)
            return order.WarehouseId == actor.WarehouseId;
        if (actor.IsBranchEmployee)
            return order.PharmacyId == actor.PharmacyId && order.BranchId == actor.BranchId;
        return order.PharmacyId == actor.PharmacyId;
    }

    internal async Task<Dictionary<Guid, string>> LoadOrderNumbersAsync(IReadOnlyList<SupportTicket> tickets, CancellationToken cancellationToken)
    {
        var orderIds = tickets.Where(ticket => ticket.OrderId is not null)
            .Select(ticket => ticket.OrderId!.Value).Distinct().ToList();
        var orders = await _orderRepository.ToListAsync(
            _orderRepository.Query().Where(order => orderIds.Contains(order.Id)), cancellationToken);
        return orders.ToDictionary(order => order.Id, order => order.OrderNumber);
    }

    internal static SupportTicketSummaryDto MapSummary(SupportTicket ticket, string? orderNumber) =>
        new()
        {
            Id = ticket.Id,
            OpenedByUserId = ticket.OpenedByUserId,
            Type = ticket.Type,
            OrderId = ticket.OrderId,
            OrderNumber = orderNumber,
            Subject = ticket.Subject,
            Status = ticket.Status,
            CancellationAgreed = ticket.CancellationAgreed,
            IsOverdue = ticket.IsOverdue(DateTime.UtcNow),
            CreatedAt = ticket.CreatedAt,
            UpdatedAt = ticket.UpdatedAt,
            ResolvedAt = ticket.ResolvedAt
        };

    internal static SupportTicketDetailDto MapDetail(SupportTicket ticket, Order? order, IReadOnlyList<SupportMessage> messages) =>
        new()
        {
            Id = ticket.Id,
            OpenedByUserId = ticket.OpenedByUserId,
            Type = ticket.Type,
            OrderId = ticket.OrderId,
            OrderNumber = order?.OrderNumber,
            Subject = ticket.Subject,
            Status = ticket.Status,
            CancellationAgreed = ticket.CancellationAgreed,
            IsOverdue = ticket.IsOverdue(DateTime.UtcNow),
            CreatedAt = ticket.CreatedAt,
            UpdatedAt = ticket.UpdatedAt,
            ResolvedAt = ticket.ResolvedAt,
            Messages = messages.OrderBy(message => message.CreatedAt).Select(message => new SupportMessageDto
            {
                Id = message.Id,
                SenderUserId = message.SenderUserId,
                Body = message.Body,
                CreatedAt = message.CreatedAt
            }).ToList()
        };
}
