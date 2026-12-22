using Moq;
using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.notifications;
using Pharmacy_Warehouse_Application.DTO.shared;
using Pharmacy_Warehouse_Application.Interfaces.currentuser;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;
using Pharmacy_Warehouse_Application.Services;
using pharmacy_warehouse_Domain.Enums.agentenum;
using pharmacy_warehouse_Domain.Enums.deviceplatform;
using pharmacy_warehouse_Domain.Models;

namespace Pharmacy_Warehouse_Application.Tests;

public sealed class NotificationServiceTests
{
    private readonly Mock<INotificationRepository> _repository = new();
    private readonly Mock<ICurrentUserService> _currentUser = new();
    private readonly Mock<ICancellableUnitOfWork> _unitOfWork = new();
    private readonly NotificationService _sut;
    private readonly Guid _userId = Guid.NewGuid();

    public NotificationServiceTests()
    {
        _sut = new NotificationService(
            _repository.Object,
            _currentUser.Object,
            _unitOfWork.Object);

        _unitOfWork
            .Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);
    }

    [Fact]
    public async Task RegisterDeviceTokenAsync_WhenUserIsUnauthenticated_Returns401AndDoesNotTouchDependencies()
    {
        _currentUser.SetupGet(x => x.UserId).Returns((Guid?)null);

        var result = await _sut.RegisterDeviceTokenAsync("token", DevicePlatform.Android);

        AssertFailure(result, 401, "User is not authenticated.");
        _repository.VerifyNoOtherCalls();
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task RegisterDeviceTokenAsync_WhenTokenIsEmpty_Returns400(string? token)
    {
        _currentUser.SetupGet(x => x.UserId).Returns(_userId);

        var result = await _sut.RegisterDeviceTokenAsync(token!, DevicePlatform.Android);

        AssertFailure(result, 400, "Device token is required.");
        _repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task RegisterDeviceTokenAsync_WhenPlatformIsInvalid_Returns400()
    {
        _currentUser.SetupGet(x => x.UserId).Returns(_userId);

        var result = await _sut.RegisterDeviceTokenAsync("token", (DevicePlatform)999);

        AssertFailure(result, 400, "Device platform is invalid.");
        _repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task RegisterDeviceTokenAsync_WhenTokenDoesNotExist_AddsTokenSavesAndReturnsMappedData()
    {
        _currentUser.SetupGet(x => x.UserId).Returns(_userId);
        _repository
            .Setup(x => x.GetDeviceTokenAsync("fcm-token", It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserDeviceToken?)null);

        UserDeviceToken? added = null;
        _repository
            .Setup(x => x.AddDeviceTokenAsync(It.IsAny<UserDeviceToken>(), It.IsAny<CancellationToken>()))
            .Callback<UserDeviceToken, CancellationToken>((entity, _) => added = entity)
            .Returns(Task.CompletedTask);

        var result = await _sut.RegisterDeviceTokenAsync(
            "  fcm-token  ",
            DevicePlatform.Android);

        Assert.True(result.Succeeded);
        Assert.Equal(200, result.StatusCode);
        Assert.NotNull(result.Data);
        Assert.NotNull(added);
        Assert.Equal(_userId, added!.UserId);
        Assert.Equal("fcm-token", added.Token);
        Assert.Equal(DevicePlatform.Android, result.Data!.Platform);
        Assert.True(result.Data.IsActive);
        Assert.Equal(result.Data.Id, added.Id);
        _repository.Verify(x => x.AddDeviceTokenAsync(added, It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RegisterDeviceTokenAsync_WhenTokenExists_UpdatesItWithoutAddingAndReturnsData()
    {
        _currentUser.SetupGet(x => x.UserId).Returns(_userId);
        var token = UserDeviceToken.Create(
            _userId,
            "fcm-token",
            DevicePlatform.Android,
            DateTime.UtcNow.AddMinutes(-5));
        token.Deactivate(DateTime.UtcNow.AddMinutes(-2));

        _repository
            .Setup(x => x.GetDeviceTokenAsync("fcm-token", It.IsAny<CancellationToken>()))
            .ReturnsAsync(token);

        var result = await _sut.RegisterDeviceTokenAsync(
            "fcm-token",
            DevicePlatform.IOS);

        Assert.True(result.Succeeded);
        Assert.Equal(DevicePlatform.IOS, token.Platform);
        Assert.True(token.IsActive);
        Assert.Equal(DevicePlatform.IOS, result.Data!.Platform);
        Assert.True(result.Data.IsActive);
        _repository.Verify(x => x.AddDeviceTokenAsync(It.IsAny<UserDeviceToken>(), It.IsAny<CancellationToken>()), Times.Never);
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetNotificationsAsync_WhenUserIsUnauthenticated_Returns401()
    {
        _currentUser.SetupGet(x => x.UserId).Returns((Guid?)null);
        var query = new NotificationListQuery();

        var result = await _sut.GetNotificationsAsync(query);

        AssertFailure(result, 401, "User is not authenticated.");
        _repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task GetNotificationsAsync_WhenAuthenticated_ReturnsRepositoryPage()
    {
        _currentUser.SetupGet(x => x.UserId).Returns(_userId);
        var query = new NotificationListQuery { PageNumber = 2, PageSize = 10, IsRead = false };
        var page = new PagedResponse<NotificationResponseDto>
        {
            PageNumber = 2,
            PageSize = 10,
            TotalCount = 21,
            Items = new[]
            {
                new NotificationResponseDto { Id = Guid.NewGuid(), Message = "Test" }
            }
        };
        _repository
            .Setup(x => x.GetForUserAsync(_userId, query, It.IsAny<CancellationToken>()))
            .ReturnsAsync(page);

        var result = await _sut.GetNotificationsAsync(query);

        Assert.True(result.Succeeded);
        Assert.Same(page, result.Data);
        Assert.Equal(21, result.Data!.TotalCount);
        _repository.Verify(x => x.GetForUserAsync(_userId, query, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData("ReadAtFrom must be less than or equal to ReadAtTo.", "read")]
    [InlineData("SentAtFrom must be less than or equal to SentAtTo.", "sent")]
    [InlineData("CreatedAtFrom must be less than or equal to CreatedAtTo.", "created")]
    public async Task GetNotificationsAsync_WhenDateRangeIsReversed_Returns400WithoutRepositoryCall(string expectedMessage, string range)
    {
        _currentUser.SetupGet(x => x.UserId).Returns(_userId);
        var from = DateTimeOffset.UtcNow;
        var to = from.AddMinutes(-1);
        var query = range switch
        {
            "read" => new NotificationListQuery { ReadAtFrom = from, ReadAtTo = to },
            "sent" => new NotificationListQuery { SentAtFrom = from, SentAtTo = to },
            _ => new NotificationListQuery { CreatedAtFrom = from, CreatedAtTo = to }
        };

        var result = await _sut.GetNotificationsAsync(query);

        AssertFailure(result, 400, expectedMessage);
        _repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task MarkAsReadAsync_WhenUserIsUnauthenticated_Returns401()
    {
        _currentUser.SetupGet(x => x.UserId).Returns((Guid?)null);

        var result = await _sut.MarkAsReadAsync(Guid.NewGuid(), CancellationToken.None);

        AssertFailure(result, 401, "User is not authenticated.");
        _repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task MarkAsReadAsync_WhenNotificationDoesNotBelongToUser_Returns404()
    {
        _currentUser.SetupGet(x => x.UserId).Returns(_userId);
        var notificationId = Guid.NewGuid();
        _repository
            .Setup(x => x.GetByIdForUserAsync(notificationId, _userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Notification?)null);

        var result = await _sut.MarkAsReadAsync(notificationId);

        AssertFailure(result, 404, "Notification not found.");
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task MarkAsReadAsync_WhenNotificationExists_MarksItAndSaves()
    {
        _currentUser.SetupGet(x => x.UserId).Returns(_userId);
        var notification = Notification.CreateNotification(
            _userId,
            NotificationType.InApp,
            "New notification");
        _repository
            .Setup(x => x.GetByIdForUserAsync(notification.Id, _userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(notification);

        var result = await _sut.MarkAsReadAsync(notification.Id);

        Assert.True(result.Succeeded);
        Assert.True(result.Data == true);
        Assert.True(notification.IsRead);
        Assert.NotNull(notification.ReadAt);
        Assert.Equal("Notification marked as read.", result.Message);
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateNotificationAsync_CreatesAddsSavesAndReturnsNotification()
    {
        Notification? added = null;
        _repository
            .Setup(x => x.AddNotificationAsync(It.IsAny<Notification>(), It.IsAny<CancellationToken>()))
            .Callback<Notification, CancellationToken>((entity, _) => added = entity)
            .Returns(Task.CompletedTask);

        var result = await _sut.CreateNotificationAsync(
            _userId,
            NotificationType.InApp,
            "  New notification  ");

        Assert.NotNull(result);
        Assert.Same(added, result);
        Assert.Equal(_userId, result.UserId);
        Assert.Equal(NotificationType.InApp, result.Type);
        Assert.Equal("New notification", result.Message);
        _repository.Verify(x => x.AddNotificationAsync(result, It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    private static void AssertFailure<T>(
      ServiceResult<T> result,
      int statusCode,
      string message)
    {
        Assert.False(result.Succeeded);
        Assert.Equal(statusCode, result.StatusCode);
        Assert.Equal(message, result.Message);
        Assert.Equal(default, result.Data);
    }
}
