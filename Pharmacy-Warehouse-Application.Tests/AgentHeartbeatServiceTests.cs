using Moq;
using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.Agent;
using Pharmacy_Warehouse_Application.Interfaces.Agent;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;
using Pharmacy_Warehouse_Application.Services;
using pharmacy_warehouse_Domain.Enums.agentenum;
using pharmacy_warehouse_Domain.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.Tests
{

    public sealed class AgentHeartbeatServiceTests
    {
        private readonly Mock<IRepository<Warehouse>> _warehouseRepository = new();
        private readonly Mock<IWarehouseConnectionRepo> _connectionRepository = new();
        private readonly Mock<IAgentConnectionInitializationService> _initializationService = new();
        private readonly Mock<ICancellableRepository<ConnectionEvent>> _eventRepository = new();
        private readonly Mock<ICancellableUnitOfWork> _unitOfWork = new();
        private readonly AgentHeartbeatService _sut;
        private readonly Guid _warehouseId = Guid.NewGuid();

        public AgentHeartbeatServiceTests()
        {
            _sut = new AgentHeartbeatService(
                _warehouseRepository.Object,
                _connectionRepository.Object,
                _initializationService.Object,
                _eventRepository.Object,
                _unitOfWork.Object);

            _unitOfWork
                .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(1);
        }

        [Fact]
        public async Task ReceiveAsync_WhenPrincipalIsUnauthenticated_Returns401AndDoesNotCallDependencies()
        {
            var principal = new ClaimsPrincipal(new ClaimsIdentity());

            var result = await _sut.ReceiveAsync(
                principal,
                Request());

            AssertFailure(result, 401, "Authentication is required.");
            _connectionRepository.VerifyNoOtherCalls();
            _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task ReceiveAsync_WhenPrincipalIsNotWarehouse_Returns403()
        {
            var principal = Principal(_warehouseId, "Patient");

            var result = await _sut.ReceiveAsync(
                principal,
                Request());

            AssertFailure(result, 403, "Only a warehouse agent can send heartbeats.");
            _connectionRepository.VerifyNoOtherCalls();
        }

        [Fact]
        public async Task ReceiveAsync_WhenRequestIsNull_Returns400()
        {
            var result = await _sut.ReceiveAsync(
                Principal(_warehouseId),
                null!);

            AssertFailure(result, 400, "Request is required.");
            _connectionRepository.VerifyNoOtherCalls();
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public async Task ReceiveAsync_WhenAgentVersionIsMissing_Returns400(string? agentVersion)
        {
            var result = await _sut.ReceiveAsync(
                Principal(_warehouseId),
                new HeartbeatRequestDto { AgentVersion = agentVersion! });

            AssertFailure(result, 400, "AgentVersion is required.");
            _connectionRepository.VerifyNoOtherCalls();
        }

        [Fact]
        public async Task ReceiveAsync_WhenWarehouseIdentityClaimIsInvalid_Returns401()
        {
            var principal = Principal(Guid.NewGuid(), "Warehouse");
            var identity = (ClaimsIdentity)principal.Identity!;
            identity.RemoveClaim(identity.FindFirst(ClaimTypes.NameIdentifier)!);
            identity.AddClaim(new Claim(ClaimTypes.NameIdentifier, "not-a-guid"));

            var result = await _sut.ReceiveAsync(
                principal,
                Request());

            AssertFailure(result, 401, "The authenticated warehouse identity is invalid.");
            _connectionRepository.VerifyNoOtherCalls();
        }

        [Fact]
        public async Task ReceiveAsync_WhenFirstHeartbeatHasNoMode_Returns400()
        {
            SetupNoConnection();

            var result = await _sut.ReceiveAsync(
                Principal(_warehouseId),
                Request(mode: null));

            AssertFailure(result, 400, "Mode is required for the first heartbeat.");
            _warehouseRepository.VerifyNoOtherCalls();
            _initializationService.VerifyNoOtherCalls();
            _eventRepository.VerifyNoOtherCalls();
            _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task ReceiveAsync_WhenFirstHeartbeatWarehouseDoesNotExist_Returns404()
        {
            SetupNoConnection();
            _warehouseRepository
                .Setup(x => x.GetByIdAsync(_warehouseId))
                .ReturnsAsync((Warehouse?)null);

            var result = await _sut.ReceiveAsync(
                Principal(_warehouseId),
                Request(ConnectionMode.ReadWrite));

            AssertFailure(result, 404, "Warehouse was not found.");
            _initializationService.VerifyNoOtherCalls();
            _eventRepository.VerifyNoOtherCalls();
            _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task ReceiveAsync_WhenFirstHeartbeatWarehouseIsInactive_Returns403()
        {
            SetupNoConnection();
            var warehouse = CreateWarehouse();
            _warehouseRepository
                .Setup(x => x.GetByIdAsync(_warehouseId))
                .ReturnsAsync(warehouse);

            var result = await _sut.ReceiveAsync(
                Principal(_warehouseId),
                Request(ConnectionMode.ReadWrite));

            AssertFailure(result, 403, "Warehouse account is not active.");
            _initializationService.VerifyNoOtherCalls();
            _eventRepository.VerifyNoOtherCalls();
            _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task ReceiveAsync_WhenFirstHeartbeatIsValid_InitializesAddsEventSavesAndReturnsDto()
        {
            SetupNoConnection();
            var warehouse = CreateActiveWarehouse();
            var connection = new WarehouseConnection(
                _warehouseId,
                ConnectionMode.ReadWrite,
                "1.0.0");
            _warehouseRepository
                .Setup(x => x.GetByIdAsync(_warehouseId))
                .ReturnsAsync(warehouse);
            _initializationService
                .Setup(x => x.InitializeAsync(
                    _warehouseId,
                    ConnectionMode.ReadWrite,
                    "2.0.0",
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(connection);

            ConnectionEvent? addedEvent = null;
            _eventRepository
                .Setup(x => x.AddAsync(
                    It.IsAny<ConnectionEvent>(),
                    It.IsAny<CancellationToken>()))
                .Callback<ConnectionEvent, CancellationToken>((entity, _) => addedEvent = entity)
                .Returns(Task.CompletedTask);

            var result = await _sut.ReceiveAsync(
                Principal(_warehouseId),
                Request(ConnectionMode.ReadWrite, "2.0.0"));

            Assert.True(result.Succeeded);
            Assert.Equal(200, result.StatusCode);
            Assert.Equal(
                "Agent connection created and first heartbeat received.",
                result.Message);
            Assert.NotNull(result.Data);
            Assert.Equal(_warehouseId, result.Data!.WarehouseId);
            Assert.Equal(connection.Id, result.Data.ConnectionId);
            Assert.Equal(ConnectionMode.ReadWrite, result.Data.Mode);
            Assert.Equal(ConnectionState.Online, result.Data.Status);
            Assert.Equal("2.0.0", result.Data.AgentVersion);
            Assert.NotNull(result.Data.LastHeartbeatAt);
            Assert.NotNull(addedEvent);
            Assert.Equal(connection.Id, addedEvent!.WarehouseConnectionId);
            Assert.Equal(ConnectionEventType.Connected, addedEvent.EventType);
            _eventRepository.Verify(x => x.AddAsync(addedEvent, It.IsAny<CancellationToken>()), Times.Once);
            _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task ReceiveAsync_WhenFirstHeartbeatSaveHasConcurrencyConflict_Returns409()
        {
            SetupNoConnection();
            var warehouse = CreateActiveWarehouse();
            var connection = new WarehouseConnection(
                _warehouseId,
                ConnectionMode.ReadOnly,
                "1.0.0");
            _warehouseRepository
                .Setup(x => x.GetByIdAsync(_warehouseId))
                .ReturnsAsync(warehouse);
            _initializationService
                .Setup(x => x.InitializeAsync(
                    _warehouseId,
                    ConnectionMode.ReadOnly,
                    "1.0.0",
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(connection);
            _unitOfWork
                .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
                .ThrowsAsync(new ConcurrencyConflictException(new Exception("conflict")));

            var result = await _sut.ReceiveAsync(
                Principal(_warehouseId),
                Request(ConnectionMode.ReadOnly));

            AssertFailure(
                result,
                409,
                "The connection changed concurrently. Retry the heartbeat.");
            _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task ReceiveAsync_WhenExistingConnectionOwnerIsInactive_Returns403WithoutMutation()
        {
            var connection = new WarehouseConnection(
                _warehouseId,
                ConnectionMode.ReadOnly,
                "1.0.0");
            SetupExistingConnection(connection, warehouseIsActive: false, userIsActive: true);
            var oldVersion = connection.AgentVersion;

            var result = await _sut.ReceiveAsync(
                Principal(_warehouseId),
                Request(ConnectionMode.ReadWrite, "2.0.0"));

            AssertFailure(result, 403, "Warehouse account is not active.");
            Assert.Equal(oldVersion, connection.AgentVersion);
            _eventRepository.VerifyNoOtherCalls();
            _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task ReceiveAsync_WhenExistingOnlineConnection_UpdatesHeartbeatAndVersionWithoutEvent()
        {
            var connection = new WarehouseConnection(
                _warehouseId,
                ConnectionMode.ReadOnly,
                "1.0.0");
            connection.RecordHeartbeat(DateTimeOffset.UtcNow.AddMinutes(-1));
            SetupExistingConnection(connection, true, true);

            var result = await _sut.ReceiveAsync(
                Principal(_warehouseId),
                Request(ConnectionMode.ReadWrite, "2.0.0"));

            Assert.True(result.Succeeded);
            Assert.Equal(200, result.StatusCode);
            Assert.Equal("Heartbeat received successfully.", result.Message);
            Assert.Equal(ConnectionState.Online, result.Data!.Status);
            Assert.Equal("2.0.0", result.Data.AgentVersion);
            Assert.Equal(connection.Id, result.Data.ConnectionId);
            Assert.NotNull(result.Data.LastHeartbeatAt);
            _eventRepository.Verify(x => x.AddAsync(It.IsAny<ConnectionEvent>(), It.IsAny<CancellationToken>()), Times.Never);
            _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task ReceiveAsync_WhenExistingOfflineConnectionWithPreviousHeartbeat_AddsReconnectedEvent()
        {
            var connection = new WarehouseConnection(
                _warehouseId,
                ConnectionMode.ReadOnly,
                "1.0.0");
            connection.RecordHeartbeat(DateTimeOffset.UtcNow.AddMinutes(-10));
            connection.MarkOfflineIfStale(DateTimeOffset.UtcNow, TimeSpan.FromMinutes(1));
            SetupExistingConnection(connection, true, true);

            ConnectionEvent? addedEvent = null;
            _eventRepository
                .Setup(x => x.AddAsync(It.IsAny<ConnectionEvent>(), It.IsAny<CancellationToken>()))
                .Callback<ConnectionEvent, CancellationToken>((entity, _) => addedEvent = entity)
                .Returns(Task.CompletedTask);

            var result = await _sut.ReceiveAsync(
                Principal(_warehouseId),
                Request(ConnectionMode.ReadOnly, "2.0.0"));

            Assert.True(result.Succeeded);
            Assert.Equal(ConnectionState.Online, connection.Status);
            Assert.NotNull(addedEvent);
            Assert.Equal(ConnectionEventType.Reconnected, addedEvent!.EventType);
            Assert.Equal(connection.Id, addedEvent.WarehouseConnectionId);
            _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task ReceiveAsync_WhenExistingOfflineConnectionHasNoPreviousHeartbeat_AddsConnectedEvent()
        {
            var connection = new WarehouseConnection(
                _warehouseId,
                ConnectionMode.ReadOnly,
                "1.0.0");
            SetupExistingConnection(connection, true, true);

            ConnectionEvent? addedEvent = null;
            _eventRepository
                .Setup(x => x.AddAsync(It.IsAny<ConnectionEvent>(), It.IsAny<CancellationToken>()))
                .Callback<ConnectionEvent, CancellationToken>((entity, _) => addedEvent = entity)
                .Returns(Task.CompletedTask);

            var result = await _sut.ReceiveAsync(
                Principal(_warehouseId),
                Request(ConnectionMode.ReadOnly));

            Assert.True(result.Succeeded);
            Assert.NotNull(addedEvent);
            Assert.Equal(ConnectionEventType.Connected, addedEvent!.EventType);
            _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task ReceiveAsync_WhenExistingConnectionSaveHasConcurrencyConflict_Returns409()
        {
            var connection = new WarehouseConnection(
                _warehouseId,
                ConnectionMode.ReadOnly,
                "1.0.0");
            connection.RecordHeartbeat(DateTimeOffset.UtcNow.AddMinutes(-1));
            SetupExistingConnection(connection, true, true);
            _unitOfWork
                .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
                .ThrowsAsync(new ConcurrencyConflictException(new Exception("conflict")));

            var result = await _sut.ReceiveAsync(
                Principal(_warehouseId),
                Request(ConnectionMode.ReadOnly, "2.0.0"));

            AssertFailure(
                result,
                409,
                "The connection changed concurrently. Retry the heartbeat.");
            _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        private void SetupNoConnection()
        {
            _connectionRepository
                .Setup(x => x.GetWarehouseConnectionByWarehouseIdAsync(
                    _warehouseId,
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync((HeartbeatConnectionData?)null);
        }

        private void SetupExistingConnection(
            WarehouseConnection connection,
            bool warehouseIsActive,
            bool userIsActive)
        {
            _connectionRepository
                .Setup(x => x.GetWarehouseConnectionByWarehouseIdAsync(
                    _warehouseId,
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(new HeartbeatConnectionData
                {
                    Connection = connection,
                    WarehouseId = _warehouseId,
                    WarehouseIsActive = warehouseIsActive,
                    UserIsActive = userIsActive
                });
        }

        private Warehouse CreateWarehouse()
        {
            return new Warehouse(
                "warehouse@test.com",
                "01000000000",
                "First",
                "Last",
                "Warehouse",
                "license.jpg",
                "Cairo",
                "Address",
                "01000000001",
                "01000000002");
        }

        private Warehouse CreateActiveWarehouse()
        {
            var warehouse = CreateWarehouse();
            warehouse.ApproveRegistration();
            warehouse.Activate();
            return warehouse;
        }

        private ClaimsPrincipal Principal(
            Guid warehouseId,
            string role = "Warehouse")
        {
            var identity = new ClaimsIdentity(
                new[]
                {
                new Claim(ClaimTypes.NameIdentifier, warehouseId.ToString()),
                new Claim(ClaimTypes.Role, role)
                },
                authenticationType: "TestAuth",
                nameType: ClaimTypes.Name,
                roleType: ClaimTypes.Role);

            return new ClaimsPrincipal(identity);
        }

        private static HeartbeatRequestDto Request(
            ConnectionMode? mode = ConnectionMode.ReadOnly,
            string agentVersion = "1.0.0")
        {
            return new HeartbeatRequestDto
            {
                AgentVersion = agentVersion,
                Mode = mode
            };
        }

        private static void AssertFailure<T>(
            ServiceResult<T> result,
            int statusCode,
            string message)
        {
            Assert.False(result.Succeeded);
            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.Message);
            Assert.Null(result.Data);
        }
    }
}