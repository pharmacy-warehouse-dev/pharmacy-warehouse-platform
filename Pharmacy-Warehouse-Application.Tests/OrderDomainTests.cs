using pharmacy_warehouse_Domain.Enums.orderenums;
using pharmacy_warehouse_Domain.Models;

namespace Pharmacy_Warehouse_Application.Tests;

public sealed class OrderDomainTests
{
    [Fact]
    public void AddItem_RecalculatesTotalsFromSnapshots()
    {
        var order = CreateOrder();
        order.AddItem(CreateItem(order, quantity: 2, listUnitPrice: 100m, discountPercentage: 10m, netUnitPrice: 90m));
        order.AddItem(CreateItem(order, quantity: 1, listUnitPrice: 50m, discountPercentage: 10m, netUnitPrice: 45m));

        Assert.Equal(250m, order.Subtotal);
        Assert.Equal(225m, order.Total);
        Assert.Equal(25m, order.DiscountTotal);
        Assert.Equal(OrderStatus.New, order.Status);
    }

    [Fact]
    public void HappyPath_NewToCompleted()
    {
        var order = CreateOrderWithItem();

        order.Accept();
        Assert.Equal(OrderStatus.Confirmed, order.Status);
        Assert.NotNull(order.AcceptedAt);

        order.StartProcessing();
        Assert.Equal(OrderStatus.Processing, order.Status);

        order.Ship();
        Assert.Equal(OrderStatus.Shipped, order.Status);

        order.Complete();
        Assert.Equal(OrderStatus.Completed, order.Status);
        Assert.NotNull(order.CompletedAt);
    }

    [Fact]
    public void InvalidTransition_Throws()
    {
        var order = CreateOrderWithItem();

        Assert.Throws<InvalidOperationException>(() => order.Ship());
        Assert.Throws<InvalidOperationException>(() => order.Complete());
        Assert.Throws<InvalidOperationException>(() => order.StartProcessing());
    }

    [Fact]
    public void Reject_RequiresReason()
    {
        var order = CreateOrderWithItem();

        Assert.Throws<ArgumentException>(() => order.Reject("  "));
        order.Reject("Out of stock");
        Assert.Equal(OrderStatus.Rejected, order.Status);
        Assert.Equal("Out of stock", order.RejectionReason);
    }

    [Fact]
    public void ApproveModification_AppliesQuantitiesRecalculatesAndConfirms()
    {
        var order = CreateOrderWithItem(quantity: 10);
        var item = order.Items.Single();
        item.ProposeQuantity(7);
        order.ProposeModification();

        order.ApproveModification();

        Assert.Equal(OrderStatus.Confirmed, order.Status);
        Assert.False(order.HasPendingModification);
        Assert.Equal(7, item.Quantity);
        Assert.Null(item.ProposedQuantity);
        Assert.Equal(630m, order.Total);
    }

    [Fact]
    public void RejectModification_ReturnsToNewWithOriginalQuantities()
    {
        var order = CreateOrderWithItem(quantity: 10);
        var item = order.Items.Single();
        item.ProposeQuantity(7);
        order.ProposeModification();

        order.RejectModification();

        Assert.Equal(OrderStatus.New, order.Status);
        Assert.False(order.HasPendingModification);
        Assert.Equal(10, item.Quantity);
        Assert.Null(item.ProposedQuantity);
        Assert.Equal(900m, order.Total);
    }

    [Fact]
    public void Accept_WithPendingModification_Throws()
    {
        var order = CreateOrderWithItem();
        order.Items.Single().ProposeQuantity(1);
        order.ProposeModification();

        Assert.Throws<InvalidOperationException>(() => order.Accept());
    }

    [Fact]
    public void Cancel_FromCompleted_Throws()
    {
        var order = CreateOrderWithItem();
        order.Accept();
        order.StartProcessing();
        order.Ship();
        order.Complete();

        Assert.Throws<InvalidOperationException>(() => order.Cancel());
    }

    private static Order CreateOrder() =>
        new(Guid.NewGuid(), null, Guid.NewGuid(), PaymentTerm.Cash, minOrderAmountSnapshot: 500m);

    private static Order CreateOrderWithItem(int quantity = 2)
    {
        var order = CreateOrder();
        order.AddItem(CreateItem(order, quantity, listUnitPrice: 100m, discountPercentage: 10m, netUnitPrice: 90m));
        return order;
    }

    private static OrderItem CreateItem(Order order, int quantity, decimal listUnitPrice, decimal discountPercentage, decimal netUnitPrice) =>
        new(order.Id, Guid.NewGuid(), "6221234567890", "Item name", "Item", quantity, listUnitPrice, discountPercentage, netUnitPrice);
}
