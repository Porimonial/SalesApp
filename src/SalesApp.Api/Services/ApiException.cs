using System;

namespace SalesApp.Api.Services
{
    public class ApiException : Exception
    {
        public ApiException(int statusCode, string message) : base(message)
        {
            StatusCode = statusCode;
        }

        public int StatusCode { get; }
    }
}
