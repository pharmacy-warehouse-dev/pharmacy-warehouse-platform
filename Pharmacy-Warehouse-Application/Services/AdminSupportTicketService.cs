using Microsoft.AspNetCore.Http;
using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.shared;
using Pharmacy_Warehouse_Application.DTO.Support;
using Pharmacy_Warehouse_Application.Interfaces.Admin;
using Pharmacy_Warehouse_Application.Interfaces.currentuser;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;
using pharmacy_warehouse_Domain.Enums.agentenum;
using pharmacy_warehouse_Domain.Enums.orderenums;
using pharmacy_warehouse_Domain.Enums.supportenums;
using pharmacy_warehouse_Domain.Enums.UserEnums;
using pharmacy_warehouse_Domain.Models;

namespace Pharmacy_Warehouse_Application.Services;

// Platform admin support queue. Resolving an agreed cancellation
// ticket cancels the linked order with no commission.
public sealed class AdminSupportTicketService : IAdminSupportTicketService
{
    private readonly ICurrentUserService _currentUser;
    private readonly ICancellableRepository<User> _userRepository;
    private readonly ICancellableRepository<SupportTicket> _ticketRepository;
    private readonly ICancellableRepository<SupportMessage> _messageRepository;
    private readonly ICancellableRepository<Order> _orderRepository;
    private readonly ICancellableRepository<OrderStatusHistory> _historyRepository;
    private readonly ICancellableRepository<Notification> _notificationRepository;
    private readonly ICancellableUnitOfWork _unitOfWork;

    public AdminSupportTicketService(ICurrentUserService currentUser, ICancellableRepository<User> userRepository,
        ICancellableRepository<SupportTicket> ticketRepository, ICancellableRepository<SupportMessage> messageRepository,
        ICancellableRepository<Order> orderRepository, ICancellableRepository<OrderStatusHistory> historyRepository,
        ICancellableRepository<Notification> notificationRepository, ICancellableUnitOfWork unitOfWork)
    {
        _currentUser = currentUser;
        _userRepository = userRepository;
        _ticketRepository = ticketRepository;
        _messageRepository = messageRepository;
        _orderRepository = orderRepository;
        _historyRepository = historyRepository;
        _notificationRepository = notificationRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<ServiceResult<PagedResponse<SupportTicketSummaryDto>>> GetTicketsAsync(SupportTicketListQuery query, CancellationToken cancellationToken = default)
    {
        query ??= new SupportTicketListQuery();
        if (query.PageNumber < 1 || query.PageSize is < 1 or > 100)
            return ServiceResult<PagedResponse<SupportTicketSummaryDto>>.Failure("Page number must be at least 1 and page size between 1 and 100.", StatusCodes.Status400BadRequest);
        if (query.Status is not null && !Enum.IsDefined(query.Status.Value))
            return ServiceResult<PagedResponse<SupportTicketSummaryDto>>.Failure("Status is not valid.", StatusCodes.Status400BadRequest);
        if (query.Type is not null && !Enum.IsDefined(query.Type.Value))
            return ServiceResult<PagedResponse<SupportTicketSummaryDto>>.Failure("Type is not valid.", StatusCodes.Status400BadRequest);

        var admin = await ResolveAdminAsync(cancellationToken);
        if (!admin.Succeeded)
            return ServiceResult<PagedResponse<SupportTicketSummaryDto>>.Failure(admin.Message, admin.StatusCode, admin.Errors);

        var ticketsQuery = _ticketRepository.Query();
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
            Items = page.Select(ticket => SupportTicketService.MapSummary(
                ticket, orderNumbers.GetValueOrDefault(ticket.OrderId ?? Guid.Empty))).ToList(),
            PageNumber = query.PageNumber,
            PageSize = query.PageSize,
            TotalCount = all.Count
        }, "Support tickets retrieved successfully.");
    }

    public async Task<ServiceResult<SupportTicketDetailDto>> ResolveTicketAsync(Guid ticketId, ResolveSupportTicketRequestDto? request, CancellationToken cancellationToken = default)
    {
        var admin = await ResolveAdminAsync(cancellationToken);
        if (!admin.Succeeded)
            return ServiceResult<SupportTicketDetailDto>.Failure(admin.Message, admin.StatusCode, admin.Errors);
        var adminId = admin.Data;

        var ticket = await _ticketRepository.GetByIdAsync(ticketId, cancellationToken);
        if (ticket is null)
            return ServiceResult<SupportTicketDetailDto>.Failure("Support ticket was not found.", StatusCodes.Status404NotFound);
        if (ticket.Status is SupportTicketStatus.Resolved or SupportTicketStatus.Closed)
            return ServiceResult<SupportTicketDetailDto>.Failure("Ticket is already resolved or closed.", StatusCodes.Status409Conflict);

        var cancelOrder = request?.CancelOrder ?? true;
        Order? order = null;
        if (ticket.OrderId is Guid orderId)
            order = await _orderRepository.GetByIdAsync(orderId, cancellationToken);

        var isCancellation = ticket.Type == SupportTicketType.OrderCancellation;
        if (isCancellation && cancelOrder)
        {
            if (order is null)
                return ServiceResult<SupportTicketDetailDto>.Failure("Linked order was not found.", StatusCodes.Status404NotFound);
            if (!ticket.CancellationAgreed)
                return ServiceResult<SupportTicketDetailDto>.Failure(
                    "The other side has not agreed to the cancellation. Resolve with cancelOrder false to close without canceling.",
                    StatusCodes.Status409Conflict);
            if (order.Status is not (OrderStatus.New or OrderStatus.Confirmed or OrderStatus.Processing))
                return ServiceResult<SupportTicketDetailDto>.Failure(
                    $"Order cannot be canceled from {order.Status} status.", StatusCodes.Status409Conflict);
        }

        try
        {
            if (isCancellation && cancelOrder && order is not null)
            {
                var fromStatus = order.Status;
                order.Cancel();
                await _historyRepository.AddAsync(new OrderStatusHistory(
                    order.Id, fromStatus, OrderStatus.Canceled, adminId,
                    "Canceled through support ticket with both sides agreeing."), cancellationToken);

                await _notificationRepository.AddAsync(Notification.CreateNotification(
                    order.PharmacyId, NotificationType.InApp,
                    $"Order {order.OrderNumber} was canceled through support."), cancellationToken);
                await _notificationRepository.AddAsync(Notification.CreateNotification(
                    order.WarehouseId, NotificationType.InApp,
                    $"Order {order.OrderNumber} was canceled through support."), cancellationToken);
            }

            ticket.Resolve();
            if (ticket.OpenedByUserId != adminId)
            {
                await _notificationRepository.AddAsync(Notification.CreateNotification(
                    ticket.OpenedByUserId, NotificationType.InApp,
                    $"Your support ticket was resolved: {ticket.Subject}"), cancellationToken);
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken);
            var messages = await _messageRepository.ToListAsync(
                _messageRepository.Query().Where(message => message.TicketId == ticket.Id)
                    .OrderBy(message => message.CreatedAt), cancellationToken);
            return ServiceResult<SupportTicketDetailDto>.Success(
                SupportTicketService.MapDetail(ticket, order, messages), "Support ticket resolved successfully.");
        }
        catch (InvalidOperationException exception)
        {
            return ServiceResult<SupportTicketDetailDto>.Failure(exception.Message, StatusCodes.Status409Conflict);
        }
    }

    private async Task<ServiceResult<Guid>> ResolveAdminAsync(CancellationToken cancellationToken)
    {
        if (_currentUser.UserId is not Guid userId || userId == Guid.Empty)
            return ServiceResult<Guid>.Failure("Authentication is required.", StatusCodes.Status401Unauthorized);

        var user = await _userRepository.GetByIdAsync(userId, cancellationToken);
        if (user is null)
            return ServiceResult<Guid>.Failure("Account was not found.", StatusCodes.Status404NotFound);
        if (user.AccountType != UserType.Admin)
            return ServiceResult<Guid>.Failure("Admin access is required.", StatusCodes.Status403Forbidden);

        return ServiceResult<Guid>.Success(userId, string.Empty);
    }

    private async Task<Dictionary<Guid, string>> LoadOrderNumbersAsync(IReadOnlyList<SupportTicket> tickets, CancellationToken cancellationToken)
    {
        var orderIds = tickets.Where(ticket => ticket.OrderId is not null)
            .Select(ticket => ticket.OrderId!.Value).Distinct().ToList();
        var orders = await _orderRepository.ToListAsync(
            _orderRepository.Query().Where(order => orderIds.Contains(order.Id)), cancellationToken);
        return orders.ToDictionary(order => order.Id, order => order.OrderNumber);
    }
}
