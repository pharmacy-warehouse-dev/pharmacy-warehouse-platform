namespace Pharmacy_Warehouse_Application.Common
{
    public sealed class ServiceResult<T>
    {
        public bool Succeeded { get; init; }

        public T? Data { get; init; }

        public int StatusCode { get; init; }

        public string Message { get; init; } = string.Empty;

        public Dictionary<string, string[]> Errors { get; init; } = new();

        public static ServiceResult<T> Success(T data,string message,int statusCode = 200)
        {
            return new ServiceResult<T>
            {
                Succeeded = true,
                Data = data,
                Message = message,
                StatusCode = statusCode
            };
        }

        public static ServiceResult<T> Failure(string message,int statusCode,Dictionary<string, string[]>? errors = null)
        {
            return new ServiceResult<T>
            {
                Succeeded = false,
                Message = message,
                StatusCode = statusCode,
                Errors = errors ?? new Dictionary<string, string[]>()
            };
        }

    }
}
