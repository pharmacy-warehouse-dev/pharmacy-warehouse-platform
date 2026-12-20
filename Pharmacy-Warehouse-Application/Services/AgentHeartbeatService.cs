using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.Agent;
using Pharmacy_Warehouse_Application.Interfaces.Agent;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;
using pharmacy_warehouse_Domain.Enums.agentenum;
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

    public sealed class AgentHeartbeatService
        : IAgentHeartbeatService
    {
        private readonly IRepository<Warehouse>
            _warehouseRepository;

        private readonly IWarehouseConnectionRepo
            _connectionRepository;

        private readonly IAgentConnectionInitializationService
            _initializationService;

        private readonly ICancellableRepository<ConnectionEvent>
            _eventRepository;

        private readonly ICancellableUnitOfWork
            _unitOfWork;

        public AgentHeartbeatService(
            IRepository<Warehouse> warehouseRepository,
            IWarehouseConnectionRepo connectionRepository,
            IAgentConnectionInitializationService initializationService,
            ICancellableRepository<ConnectionEvent> eventRepository,
            ICancellableUnitOfWork unitOfWork)
        {
            _warehouseRepository = warehouseRepository;
            _connectionRepository = connectionRepository;
            _initializationService = initializationService;
            _eventRepository = eventRepository;
            _unitOfWork = unitOfWork;
        }

        public async Task<ServiceResult<AgentConnectionStatusDto>>
             ReceiveAsync(
                 ClaimsPrincipal principal,
                 HeartbeatRequestDto request,
                 CancellationToken cancellationToken = default)
        {
            if (principal.Identity?.IsAuthenticated != true)
            {
                return ServiceResult<AgentConnectionStatusDto>
                    .Failure(
                        "Authentication is required.",
                        401);
            }

            if (!principal.IsInRole(
                    UserType.Warehouse.ToString()))
            {
                return ServiceResult<AgentConnectionStatusDto>
                    .Failure(
                        "Only a warehouse agent can send heartbeats.",
                        403);
            }

            if (request is null)
            {
                return ServiceResult<AgentConnectionStatusDto>
                    .Failure(
                        "Request is required.",
                        400);
            }

            if (string.IsNullOrWhiteSpace(
                    request.AgentVersion))
            {
                return ServiceResult<AgentConnectionStatusDto>
                    .Failure(
                        "AgentVersion is required.",
                        400);
            }

            var warehouseIdClaim =
                principal.FindFirstValue(
                    ClaimTypes.NameIdentifier);

            if (!Guid.TryParse(
                    warehouseIdClaim,
                    out var warehouseId) ||
                warehouseId == Guid.Empty)
            {
                return ServiceResult<AgentConnectionStatusDto>
                    .Failure(
                        "The authenticated warehouse identity is invalid.",
                        401);
            }

            /*
             * Query واحدة:
             *
             * - Connection
             * - WarehouseId
             * - Warehouse.IsActive
             * - User.IsActiveUser
             *
             * ولا يتم تحميل Warehouse كاملة.
             */
            var heartbeatData =
                await _connectionRepository
                    .GetWarehouseConnectionByWarehouseIdAsync(
                        warehouseId,
                        cancellationToken);

            var now =
                DateTimeOffset.UtcNow;

            /*
             * First heartbeat:
             * لا توجد WarehouseConnection.
             */
            if (heartbeatData is null)
            {
                if (!request.Mode.HasValue)
                {
                    return ServiceResult<AgentConnectionStatusDto>
                        .Failure(
                            "Mode is required for the first heartbeat.",
                            400);
                }

                /*
                 * نحتاج هنا فقط إلى التأكد أن Warehouse موجود
                 * ونشط قبل إنشاء أول Connection.
                 */
                var warehouse =
                    await _warehouseRepository
                        .GetByIdAsync(warehouseId);

                if (warehouse is null)
                {
                    return ServiceResult<AgentConnectionStatusDto>
                        .Failure(
                            "Warehouse was not found.",
                            404);
                }

                if (!warehouse.IsActiveUser ||
                    !warehouse.IsActive)
                {
                    return ServiceResult<AgentConnectionStatusDto>
                        .Failure(
                            "Warehouse account is not active.",
                            403);
                }

                var newConnection =
                    await _initializationService
                        .InitializeAsync(
                            warehouseId,
                            request.Mode.Value,
                            request.AgentVersion,
                            cancellationToken);

                /*
                 * تسجيل أول نبضة.
                 */
                newConnection.RecordHeartbeat(now);

                /*
                 * تسجيل أول Event.
                 */
                var connectedEvent =
                    ConnectionEvent.Connected(
                        newConnection.Id,
                        now,
                        now);

                await _eventRepository.AddAsync(
                    connectedEvent,
                    cancellationToken);

                try
                {
                    /*
                     * يتم حفظ:
                     * - WarehouseConnection
                     * - أول Heartbeat
                     * - Connected Event
                     */
                    await _unitOfWork.SaveChangesAsync(
                        cancellationToken);
                }
                catch (ConcurrencyConflictException)
                {
                    return ServiceResult<AgentConnectionStatusDto>
                        .Failure(
                            "The connection changed concurrently. Retry the heartbeat.",
                            409);
                }

                return ServiceResult<AgentConnectionStatusDto>
                    .Success(
                        ToDto(
                            newConnection,
                            now),
                        "Agent connection created and first heartbeat received.");
            }

            /*
             * Existing connection.
             */
            if (!heartbeatData.WarehouseIsActive ||
                !heartbeatData.UserIsActive)
            {
                return ServiceResult<AgentConnectionStatusDto>
                    .Failure(
                        "Warehouse account is not active.",
                        403);
            }

            var connection =
                heartbeatData.Connection;

            var wasOffline =
                connection.Status ==
                ConnectionState.Offline;

            var hadPreviousHeartbeat =
                connection.LastHeartbeatAt is not null;

            /*
             * تحديث بيانات الاتصال.
             */
            connection.RecordHeartbeat(now);

            connection.UpdateAgentVersion(
                request.AgentVersion);

            /*
             * لا ننشئ Event في كل Heartbeat.
             *
             * Event فقط عند:
             * - Offline -> Online
             * - أول اتصال قديم لم يسجل Heartbeat
             */
            if (wasOffline)
            {
                var connectionEvent =
                    hadPreviousHeartbeat
                        ? ConnectionEvent.Reconnected(
                            connection.Id,
                            now,
                            now)
                        : ConnectionEvent.Connected(
                            connection.Id,
                            now,
                            now);

                await _eventRepository.AddAsync(
                    connectionEvent,
                    cancellationToken);
            }

            try
            {
                await _unitOfWork.SaveChangesAsync(
                    cancellationToken);
            }
            catch (ConcurrencyConflictException)
            {
                return ServiceResult<AgentConnectionStatusDto>
                    .Failure(
                        "The connection changed concurrently. Retry the heartbeat.",
                        409);
            }

            return ServiceResult<AgentConnectionStatusDto>
                .Success(
                    ToDto(
                        connection,
                        now),
                    "Heartbeat received successfully.");
        }

        private static AgentConnectionStatusDto ToDto(
            WarehouseConnection connection,
            DateTimeOffset serverUtcTime)
        {
            return new AgentConnectionStatusDto
            {
                WarehouseId =
                    connection.WarehouseId,

                ConnectionId =
                    connection.Id,

                Mode =
                    connection.Mode,

                Status =
                    connection.Status,

                LastHeartbeatAt =
                    connection.LastHeartbeatAt,

                AgentVersion =
                    connection.AgentVersion,

                LastSyncAt =
                    connection.LastSyncAt,

                ServerUtcTime =
                    serverUtcTime
            };
        }
    }
}