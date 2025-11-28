using System;
using System.Collections.Generic;

namespace BarbarosKs.Shared.DTOs
{
    public class ApiResponse<T>
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public T Data { get; set; } = default!;
        public List<string> Errors { get; set; } = new List<string>();

        // Başarılı response için static factory method
        public static ApiResponse<T> SuccessResult(T data, string message = "İşlem başarılı")
        {
            return new ApiResponse<T>
            {
                Success = true,
                Message = message,
                Data = data,
                Errors = new List<string>()
            };
        }

        // Hata response için static factory method
        public static ApiResponse<T> ErrorResult(string message, List<string>? errors = null)
        {
            return new ApiResponse<T>
            {
                Success = false,
                Message = message,
                Data = default!,
                Errors = errors ?? new List<string>()
            };
        }

        // Info response için static factory method
        public static ApiResponse<T> InfoResult(string message, T data = default(T))
        {
            return new ApiResponse<T>
            {
                Success = true,
                Message = message,
                Data = data,
                Errors = new List<string>()
            };
        }
    }

    /// <summary>
    /// Data olmayan response'lar için
    /// </summary>
    public class ApiResponse : ApiResponse<object>
    {
        public static ApiResponse SuccessResult(string message = "İşlem başarılı")
        {
            return new ApiResponse
            {
                Success = true,
                Message = message,
                Data = null!,
                Errors = new List<string>()
            };
        }

        public new static ApiResponse ErrorResult(string message, List<string>? errors = null)
        {
            return new ApiResponse
            {
                Success = false,
                Message = message,
                Data = null!,
                Errors = errors ?? new List<string>()
            };
        }

        public static ApiResponse InfoResult(string message)
        {
            return new ApiResponse
            {
                Success = true,
                Message = message,
                Data = null!,
                Errors = new List<string>()
            };
        }
    }
    

    
    
}