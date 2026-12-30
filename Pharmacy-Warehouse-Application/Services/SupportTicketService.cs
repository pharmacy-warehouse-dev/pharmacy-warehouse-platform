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

    internal sealed record SupportActor(Guid UserId, bool IsPharmacyAdmin, bool IsBranchEmployee, bool IsWarehouse, bool IsAdmin,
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
        if (actor.IsAdmin)
            return ServiceResult<SupportTicketDetailDto>.Failure("Admin accounts do not open support tickets.", StatusCodes.Status403Forbidden);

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

    public async Task<ServiceResult<SupportTicketDetailDto>> GetTicketAsync(Guid ticketId, CancellationToken cancellationToken = default)
    {
        var loaded = await LoadVisibleTicketAsync(ticketId, cancellationToken);
        if (!loaded.Succeeded)
            return ServiceResult<SupportTicketDetailDto>.Failure(loaded.Message, loaded.StatusCode, loaded.Errors);
        var (actor, ticket, order) = loaded.Data!;

        var messages = await LoadMessagesAsync(ticket.Id, cancellationToken);
        return ServiceResult<SupportTicketDetailDto>.Success(
            MapDetail(ticket, order, messages), "Support ticket retrieved successfully.");
    }

    public async Task<ServiceResult<SupportTicketDetailDto>> AddMessageAsync(Guid ticketId, AddSupportMessageRequestDto? request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request?.Body))
            return ServiceResult<SupportTicketDetailDto>.Failure("Message body is required.", StatusCodes.Status400BadRequest);

        var loaded = await LoadVisibleTicketAsync(ticketId, cancellationToken);
        if (!loaded.Succeeded)
            return ServiceResult<SupportTicketDetailDto>.Failure(loaded.Message, loaded.StatusCode, loaded.Errors);
        var (actor, ticket, order) = loaded.Data!;

        if (ticket.Status == SupportTicketStatus.Closed)
            return ServiceResult<SupportTicketDetailDto>.Failure("Cannot reply to a closed ticket.", StatusCodes.Status409Conflict);

        try
        {
            var message = new SupportMessage(ticket.Id, actor.UserId, request.Body);
            await _messageRepository.AddAsync(message, cancellationToken);

            if (ticket.Status == SupportTicketStatus.Resolved)
                ticket.Reopen();
            else if (actor.IsAdmin)
                ticket.MarkInProgress();

            if (actor.IsAdmin && ticket.OpenedByUserId != actor.UserId)
            {
                await _notificationRepository.AddAsync(
                    Notification.CreateNotification(ticket.OpenedByUserId, NotificationType.InApp,
                        $"Support replied to your ticket: {ticket.Subject}"), cancellationToken);
            }
            else if (order is not null)
            {
                var otherSideId = actor.IsWarehouse ? order.PharmacyId : order.WarehouseId;
                if (otherSideId != actor.UserId)
                {
                    await _notificationRepository.AddAsync(
                        Notification.CreateNotification(otherSideId, NotificationType.InApp,
                            $"New message on support ticket for order {order.OrderNumber}: {ticket.Subject}"), cancellationToken);
                }
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken);
            var messages = await LoadMessagesAsync(ticket.Id, cancellationToken);
            return ServiceResult<SupportTicketDetailDto>.Success(
                MapDetail(ticket, order, messages), "Message added successfully.", StatusCodes.Status201Created);
        }
        catch (ArgumentException exception)
        {
            return ServiceResult<SupportTicketDetailDto>.Failure(exception.Message, StatusCodes.Status400BadRequest);
        }
        catch (InvalidOperationException exception)
        {
            return ServiceResult<SupportTicketDetailDto>.Failure(exception.Message, StatusCodes.Status409Conflict);
        }
    }

    public async Task<ServiceResult<SupportTicketDetailDto>> AgreeCancellationAsync(Guid ticketId, CancellationToken cancellationToken = default)
    {
        var loaded = await LoadVisibleTicketAsync(ticketId, cancellationToken);
        if (!loaded.Succeeded)
            return ServiceResult<SupportTicketDetailDto>.Failure(loaded.Message, loaded.StatusCode, loaded.Errors);
        var (actor, ticket, order) = loaded.Data!;

        if (ticket.Type != SupportTicketType.OrderCancellation || order is null)
            return ServiceResult<SupportTicketDetailDto>.Failure("Only an order cancellation ticket can be agreed.", StatusCodes.Status409Conflict);
        if (actor.IsAdmin || ticket.OpenedByUserId == actor.UserId || !OwnsOrder(actor, order))
            return ServiceResult<SupportTicketDetailDto>.Failure("The other side of the order must agree to the cancellation.", StatusCodes.Status403Forbidden);

        try
        {
            ticket.AgreeCancellation(actor.UserId);
            await _notificationRepository.AddAsync(
                Notification.CreateNotification(ticket.OpenedByUserId, NotificationType.InApp,
                    $"The other side agreed to cancel order {order.OrderNumber}."), cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            var messages = await LoadMessagesAsync(ticket.Id, cancellationToken);
            return ServiceResult<SupportTicketDetailDto>.Success(
                MapDetail(ticket, order, messages), "Cancellation agreement recorded successfully.");
        }
        catch (InvalidOperationException exception)
        {
            return ServiceResult<SupportTicketDetailDto>.Failure(exception.Message, StatusCodes.Status409Conflict);
        }
    }

    public async Task<ServiceResult<SupportTicketDetailDto>> CloseTicketAsync(Guid ticketId, CancellationToken cancellationToken = default)
    {
        var loaded = await LoadVisibleTicketAsync(ticketId, cancellationToken);
        if (!loaded.Succeeded)
            return ServiceResult<SupportTicketDetailDto>.Failure(loaded.Message, loaded.StatusCode, loaded.Errors);
        var (actor, ticket, order) = loaded.Data!;

        var canClose = actor.IsAdmin || ticket.OpenedByUserId == actor.UserId
            || (actor.IsPharmacyAdmin && await IsPharmacyTicketAsync(actor, ticket, cancellationToken));
        if (!canClose)
            return ServiceResult<SupportTicketDetailDto>.Failure("Only the opener or an admin can close this ticket.", StatusCodes.Status403Forbidden);

        try
        {
            ticket.Close();
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            var messages = await LoadMessagesAsync(ticket.Id, cancellationToken);
            return ServiceResult<SupportTicketDetailDto>.Success(
                MapDetail(ticket, order, messages), "Support ticket closed successfully.");
        }
        catch (InvalidOperationException exception)
        {
            return ServiceResult<SupportTicketDetailDto>.Failure(exception.Message, StatusCodes.Status409Conflict);
        }
    }

    private async Task<ServiceResult<(SupportActor Actor, SupportTicket Ticket, Order? Order)>> LoadVisibleTicketAsync(Guid ticketId, CancellationToken cancellationToken)
    {
        var actorResult = await ResolveActorAsync(cancellationToken);
        if (!actorResult.Succeeded)
            return ServiceResult<(SupportActor, SupportTicket, Order?)>.Failure(actorResult.Message, actorResult.StatusCode, actorResult.Errors);
        var actor = actorResult.Data!;

        var ticket = await _ticketRepository.GetByIdAsync(ticketId, cancellationToken);
        if (ticket is null)
            return ServiceResult<(SupportActor, SupportTicket, Order?)>.Failure("Support ticket was not found.", StatusCodes.Status404NotFound);

        var order = ticket.OrderId is Guid orderId
            ? await _orderRepository.GetByIdAsync(orderId, cancellationToken)
            : null;

        if (!await CanSeeAsync(actor, ticket, order, cancellationToken))
            return ServiceResult<(SupportActor, SupportTicket, Order?)>.Failure("Support ticket was not found.", StatusCodes.Status404NotFound);

        return ServiceResult<(SupportActor, SupportTicket, Order?)>.Success((actor, ticket, order), string.Empty);
    }

    private async Task<bool> CanSeeAsync(SupportActor actor, SupportTicket ticket, Order? order, CancellationToken cancellationToken)
    {
        if (actor.IsAdmin || ticket.OpenedByUserId == actor.UserId)
            return true;
        if (actor.IsPharmacyAdmin && await IsPharmacyTicketAsync(actor, ticket, cancellationToken))
            return true;
        return order is not null && OwnsOrder(actor, order);
    }

    private async Task<bool> IsPharmacyTicketAsync(SupportActor actor, SupportTicket ticket, CancellationToken cancellationToken)
    {
        if (actor.PharmacyId is not Guid pharmacyId)
            return false;
        var opener = await _employeeRepository.GetByIdAsync(ticket.OpenedByUserId, cancellationToken);
        return opener is not null && opener.ParentPharmacyId == pharmacyId;
    }

    private async Task<IReadOnlyList<SupportMessage>> LoadMessagesAsync(Guid ticketId, CancellationToken cancellationToken) =>
        await _messageRepository.ToListAsync(
            _messageRepository.Query().Where(message => message.TicketId == ticketId)
                .OrderBy(message => message.CreatedAt), cancellationToken);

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
                    userId, access.IsPharmacyAdmin, access.IsBranchEmployee, false, false,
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
                    userId, false, false, true, false, null, null, warehouse.Id), string.Empty);
            }
            case UserType.Admin:
                return ServiceResult<SupportActor>.Success(new SupportActor(
                    userId, false, false, false, true, null, null, null), string.Empty);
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
