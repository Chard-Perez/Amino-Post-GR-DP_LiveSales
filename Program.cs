//using Amino_Post_GR_DP_LiveSales.Services;
using Amino_Post_GR_DP_LiveSales.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Serilog;
using Serilog.Events;
using System.Text.Json;

namespace Amino_Post_GR_DP_LiveSales
{
    internal class Program
    {
        public static async Task Main(string[] args)
        {
            Console.WriteLine(AppContext.BaseDirectory);
            var config = new ConfigurationBuilder()
                .SetBasePath(AppContext.BaseDirectory)
               .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
               .Build();

            string logPath = config["Serilog:WriteTo:1:Args:path"]
           ?? Path.Combine(AppContext.BaseDirectory, "Logs", "Amino Integration", "logs-.txt");

            Log.Logger = new LoggerConfiguration()
                .MinimumLevel.Information()
                .WriteTo.Console()
                .WriteTo.File(logPath, rollingInterval: RollingInterval.Day)
                .CreateLogger();

            //Log.Logger = new LoggerConfiguration()
            //    .MinimumLevel.Information()
            //    .WriteTo.Console()
            //    .WriteTo.File(
            //        path: Path.Combine("Logs", "ingestion-.log"),
            //        rollingInterval: RollingInterval.Day,
            //        retainedFileCountLimit: 30,
            //        outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {Message:lj}{NewLine}{Exception}")
            //    .CreateLogger();

            try
            {
                Log.Information("Starting FTP Advances Ingestion Engine...");

                var builder = Host.CreateApplicationBuilder(args);
                builder.Logging.ClearProviders();
                builder.Logging.AddSerilog(Log.Logger);

                builder.Services.AddTransient<postDPConfirmToBOS>();
                builder.Services.AddTransient<saveAsDraftGRDPConfirm>();
                builder.Services.AddTransient<postGRDPConfirm>();
                builder.Services.AddTransient<saveDPConfirm>();
                //builder.Services.AddTransient<FileArchiverService>();
                builder.Services.AddDbContextFactory<AppDBContext>(options =>
                            options.UseSqlServer(config["AppSettings:ConnectionString"]));
                builder.Services.AddHttpClient();
                using var host = builder.Build();

                var processor = host.Services.GetRequiredService<postDPConfirmToBOS>();

                var cancellationToken = new CancellationTokenSource();
                Console.CancelKeyPress += (s, e) =>
                {
                    e.Cancel = true;
                    cancellationToken.Cancel();
                };

                await processor.postDPConfirm();
                //await processor.PostDPConfirm(
                //inputDirectory: "C:/Logs/Amino Integration/DP_LiveSales/To Process/",
                //archiveDirectory: "C:/Logs/Amino Integration/DP_LiveSales/Success/",
                //filePrefix: "DP_LiveSales",
                //cancellationToken: cancellationToken.Token
                //);
            }
            catch (TaskCanceledException)
            {
                Log.Information("Ingestion Service canceled.");
            }
            catch (Exception ex)
            {
                Log.Fatal(ex, "Application fatal initialization error.");
            }
            finally
            {
                Log.CloseAndFlush();
            }
        }
    }
}
