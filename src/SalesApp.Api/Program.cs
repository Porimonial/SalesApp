using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Hosting;

namespace SalesApp.Api
{
    public class Program
    {
        public static void Main(string[] args)
        {
            CreateHostBuilder(args).Build().Run();
        }

        public static IHostBuilder CreateHostBuilder(string[] args) =>
            Host.CreateDefaultBuilder(args)
                .ConfigureWebHostDefaults(webBuilder =>
                {
                    // Слушаем все сетевые интерфейсы: приложение открывается и на localhost:5228,
                    // и с мобильного устройства в той же сети по IP компьютера.
                    webBuilder.UseUrls("http://0.0.0.0:5228");
                    webBuilder.UseStartup<Startup>();
                });
    }
}
