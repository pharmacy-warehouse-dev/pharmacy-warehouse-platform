namespace pharmacy_warehouse_platform.Authorization;

[AttributeUsage(AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
public sealed class AllowPendingAccountAttribute : Attribute
{
}
