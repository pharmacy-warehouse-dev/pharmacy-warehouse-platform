using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace pharmacy_warehouse_platform
{
    public class ApiResponse
    {
        public int Status { get; init; }

        public string Message { get; init; } = string.Empty;

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public Dictionary<string, string[]>? Errors { get; init; }

        public static ApiResponse Success(int status, string message)
        {
            return new ApiResponse
            {
                Status = status,
                Message = message
            };
        }

        public static ApiResponse Failure(
            int status,
            string message,
            Dictionary<string, string[]>? errors = null)
        {
            return new ApiResponse
            {
                Status = status,
                Message = message,
                Errors = errors
            };
        }

        public static ApiResponse FromModelState(string message, ModelStateDictionary modelState)
        {
            var errors = modelState
                .Where(entry => entry.Value is { Errors.Count: > 0 })
                .ToDictionary(
                    entry => entry.Key,
                    entry => entry.Value!.Errors
                        .Select(error => string.IsNullOrWhiteSpace(error.ErrorMessage)
                            ? "Invalid value."
                            : error.ErrorMessage)
                        .ToArray());

            return Failure(400, message, errors);
        }
    }

    public class ApiResponse<T> : ApiResponse
    {
        public T? Data { get; init; }

        public static ApiResponse<T> Success(int status, string message, T data)
        {
            return new ApiResponse<T>
            {
                Status = status,
                Message = message,
                Data = data
            };
        }

        public new static ApiResponse<T> Failure(
            int status,
            string message,
            Dictionary<string, string[]>? errors = null)
        {
            return new ApiResponse<T>
            {
                Status = status,
                Message = message,
                Errors = errors
            };
        }
    }
}
