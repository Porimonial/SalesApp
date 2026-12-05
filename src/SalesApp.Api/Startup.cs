using System;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using SalesApp.Api.Services;
using SalesApp.Data;

namespace SalesApp.Api
{
    public class Startup
    {
        public Startup(IConfiguration configuration)
        {
            Configuration = configuration;
        }

        public IConfiguration Configuration { get; }

        public void ConfigureServices(IServiceCollection services)
        {
            var connectionString = Configuration.GetConnectionString("SalesDatabase");
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException("Не задана строка подключения SalesDatabase в appsettings.json");
            }

            services.AddSingleton<IDbProvider>(new SqliteProvider(connectionString));
            services.AddScoped<MutationService>();
            services.AddScoped<StockService>();
            services.AddScoped<SalesService>();
            services.AddScoped<OrderService>();
            services.AddScoped<WriteOffService>();
            services.AddScoped<ReportsService>();
            services.AddScoped<ExpenseRecognitionService>();

            services.AddControllers().AddJsonOptions(options =>
            {
                options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
                options.JsonSerializerOptions.DictionaryKeyPolicy = null;
                options.JsonSerializerOptions.PropertyNameCaseInsensitive = true;
            });

            services.AddCors(options =>
            {
                options.AddPolicy("AnyOrigin", builder => builder
                    .AllowAnyOrigin()
                    .AllowAnyMethod()
                    .AllowAnyHeader());
            });
        }

        public void Configure(IApplicationBuilder app, IWebHostEnvironment env, IDbProvider provider)
        {
            provider.InitializeAsync().GetAwaiter().GetResult();

            app.UseExceptionHandler(new Microsoft.AspNetCore.Builder.ExceptionHandlerOptions
            {
                ExceptionHandler = async context =>
                {
                    var error = context.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerFeature>()?.Error;
                    var status = error is ApiException apiError ? apiError.StatusCode : 500;
                    context.Response.StatusCode = status;
                    context.Response.ContentType = "application/json; charset=utf-8";
                    var body = JsonSerializer.Serialize(new { error = error?.Message ?? "Внутренняя ошибка сервера" });
                    await context.Response.WriteAsync(body);
                }
            });

            app.UseCors("AnyOrigin");

            // SPA: все не-API пути без расширения файла отдаём на index.html.
            app.Use(async (context, next) =>
            {
                var path = context.Request.Path.Value ?? "/";
                if (context.Request.Method == "GET" &&
                    !path.StartsWith("/api", StringComparison.OrdinalIgnoreCase) &&
                    !Path.HasExtension(path))
                {
                    context.Request.Path = "/index.html";
                }
                await next();
            });

            app.UseDefaultFiles();
            app.UseStaticFiles();

            app.UseRouting();
            app.UseEndpoints(endpoints => endpoints.MapControllers());
        }
    }
}
