using Common.Config;
using Common.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Serilog;
using Serilog.Events;
using System;
using System.Net;
using MYSPeppol.Models;
using MYSPeppol.Services;
using MYSPeppol.Services.Interface;
using MYSPeppol.Services.Services.Postgres;
using MYSPeppol.XMLGenerate;

namespace MYSPeppol.Console
{
    public class Program
    {
        public static void Main(string[] args)
        {
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            Log.Logger = CreateLogger();
            RegisterGlobalErrorHandlers();

            try
            {
                Log.Information("Application starting up");
                var host = CreateHostBuilder(args).Build();

                host.Run();
            }
            catch (Exception ex)
            {
                Log.Fatal(ex, "Application start-up failed");
            }
            finally
            {
                Log.CloseAndFlush();
            }
        }

        /// <summary>
        /// Errors outside every try/catch: a crashing thread and a failed task nobody awaited. Both are logged with the
        /// exception (-> support email); on a crash the alert is handed to the email queue before the process ends.
        /// </summary>
        private static void RegisterGlobalErrorHandlers()
        {
            AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            {
                Log.Fatal(e.ExceptionObject as Exception, "Unhandled exception in the worker process (terminating: {Terminating})", e.IsTerminating);
                
                Log.CloseAndFlush();
            };

            TaskScheduler.UnobservedTaskException += (_, e) =>
            {
                Log.Error(e.Exception, "Unobserved task exception in the worker process");
                e.SetObserved();
            };
        }

        /// <summary>
        /// Worker logging (Serilog), settings in appsettings.json "WorkerLogging" (all optional):
        ///   MinimumLevel       Debug | Information | Warning ... (default Information; Debug shows the idle polling loop)
        ///   LogFolder          default: "logs" next to the executable (not the working directory, which is System32 for a Windows service)
        ///   RetainedFileCount  number of log files kept per log (default 31); old files are deleted
        ///   FileSizeLimitMB    a new file is started when this size is reached (default 100)
        /// Files: log-yyyyMMdd.txt (everything) and errors-yyyyMMdd.txt (Warning and higher only, for quick checks).
        /// Every line: time, level, worker name, InboundId ("-" outside a document) and the message.
        /// </summary>
        private static Serilog.ILogger CreateLogger()
        {
            var configuration = new ConfigurationBuilder()
                .SetBasePath(AppContext.BaseDirectory)
                .AddJsonFile("appsettings.json", optional: true)
                .AddJsonFile($"appsettings.{Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT") ?? "Production"}.json", optional: true)
                .AddEnvironmentVariables()
                .Build();

            var logging = configuration.GetSection("WorkerLogging");
            var minimumLevel = Enum.TryParse(logging["MinimumLevel"], true, out LogEventLevel level) ? level : LogEventLevel.Information;
            int retainedFiles = int.TryParse(logging["RetainedFileCount"], out int r) && r > 0 ? r : 31;
            long fileSizeLimit = (long.TryParse(logging["FileSizeLimitMB"], out long mb) && mb > 0 ? mb : 100) * 1024 * 1024;

            string logFolder = logging["LogFolder"];
            if (string.IsNullOrWhiteSpace(logFolder))
                logFolder = "logs";
            if (!System.IO.Path.IsPathRooted(logFolder))
                logFolder = System.IO.Path.Combine(AppContext.BaseDirectory, logFolder);

            // Worker name in every line, so logs of several worker instances (Inbound, Email ...) can be told apart
            string processType = configuration["AppSettings:ProcessType"];
            string workerName = string.Equals(processType, "Email", StringComparison.OrdinalIgnoreCase) || string.Equals(processType, "PDF", StringComparison.OrdinalIgnoreCase)
                ? processType
                : $"{configuration["AppSettings:CountryCode"]}-{configuration["AppSettings:DocumentType"]}";

            // Job = step of the inbound worker loop (InboundPull, TddRetry, BuyerMlsTimeout, Email), CorrelationId = one run of that step,
            // InboundId = the received document / sub-job inside the run. Search a CorrelationId to see one complete run.
            // DocumentNumber = invoice / credit note number while a document is processed ("-" otherwise): search it to see all its steps
            const string fileTemplate = "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] [{Worker}] [{Job}] [{CorrelationId}] [{InboundId}] [{DocumentNumber}] {Message:lj}{NewLine}{Exception}";
            const string consoleTemplate = "{Timestamp:HH:mm:ss} [{Level:u3}] [{Job}] [{InboundId}] [{DocumentNumber}] {Message:lj}{NewLine}{Exception}";

            return new LoggerConfiguration()
                .MinimumLevel.Is(minimumLevel)
                .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
                .MinimumLevel.Override("System", LogEventLevel.Warning)
                .Enrich.FromLogContext()
                // Defaults; LogContext (pushed per job run / inbound document) wins over these
                .Enrich.WithProperty("InboundId", "-")
                .Enrich.WithProperty("Job", "-")
                .Enrich.WithProperty("CorrelationId", "-")
                .Enrich.WithProperty("DocumentNumber", "-")
                .Enrich.WithProperty("Worker", workerName)
                // unexpected errors -> support email (filtered and throttled in SupportAlertDispatcher)
                //.WriteTo.Sink(new SupportAlertSink())
                .WriteTo.File(
                    System.IO.Path.Combine(logFolder, "log-.txt"),
                    rollingInterval: RollingInterval.Day,
                    rollOnFileSizeLimit: true,
                    fileSizeLimitBytes: fileSizeLimit,
                    retainedFileCountLimit: retainedFiles,
                    shared: true,   // several worker instances may run from the same folder
                    outputTemplate: fileTemplate)
                .WriteTo.File(
                    System.IO.Path.Combine(logFolder, "errors-.txt"),
                    restrictedToMinimumLevel: LogEventLevel.Warning,
                    rollingInterval: RollingInterval.Day,
                    rollOnFileSizeLimit: true,
                    fileSizeLimitBytes: fileSizeLimit,
                    retainedFileCountLimit: retainedFiles,
                    shared: true,
                    outputTemplate: fileTemplate)
                //.WriteTo.Console(outputTemplate: consoleTemplate)
                .CreateLogger();
        }

        public static IHostBuilder CreateHostBuilder(string[] args) =>
            Host.CreateDefaultBuilder(args)
                .ConfigureLogging(logging =>
                {
                    logging.ClearProviders();
                })
                .UseSerilog()
                .ConfigureServices((context, services) =>
                {
                   services.Configure<DbConfig>(context.Configuration.GetSection("DatabaseSettings"));
                   var config = new DbConfig();
                   var section = context.Configuration.GetSection("DatabaseSettings");
                   config = section.Get<DbConfig>();

                   // Database Settings Decryption
                   var encPassword = string.Empty;

                   if (config.DataProvider.ToLower() == "postgresql")
                   {
                       encPassword = config.ConnectionString.Split(';')[3].Substring(9);
                   }
                   else if (config.DataProvider.ToLower() == "sqlserver" || config.DataProvider.ToLower() == "oracle")
                   {
                       encPassword = config.ConnectionString.Split(';')[3].Substring(10);
                   }
                   else
                   {
                       Log.Information("Data Provider not found please check in Appsettings.");
                       return;
                   }

                   var password = SecurityHelper.DecryptWithEmbedKey(encPassword);
                   config.ConnectionString = config.ConnectionString.Replace(encPassword, password);

                   if (config.IHQIDFMasterConnection != null)
                   {
                       if (config.DataProvider.ToLower() == "postgresql")
                       {
                           encPassword = config.IHQIDFMasterConnection.Split(';')[3].Substring(9);
                       }
                       else if (config.DataProvider.ToLower() == "sqlserver" || config.DataProvider.ToLower() == "oracle")
                       {
                           encPassword = config.IHQIDFMasterConnection.Split(';')[3].Substring(10);
                       }
                       else
                       {
                           Log.Information("Data Provider not found please check in Appsettings.");
                           return;
                       }
                       var password1 = SecurityHelper.DecryptWithEmbedKey(encPassword);
                       config.IHQIDFMasterConnection = config.IHQIDFMasterConnection.Replace(encPassword, password1);
                   }

                   services.AddSingleton(config);
                   services.Configure<Appsetting>(context.Configuration.GetSection("AppSettings"));
                   services.AddLogging();
                    //services.AddHttpClient();

                    // ==========================================
                    // 1. CORE TENANT SERVICES (SCOPED)
                    // ==========================================


                    // ==========================================
                    // 2. BACKGROUND WORKERS
                    // ==========================================

                    services.AddSingleton<ConnectionStringManagerv1>();
                    services.AddSingleton<IeInvoiceServices, eInvoiceServices>();
                    services.AddSingleton<PintMyInvoiceService>();
                    services.AddSingleton<PintMyXmlGenerator>();
                    services.AddSingleton<PintMyXmlProcessor>();

                    services.AddHostedService<Worker>();

                    // ==========================================
                    // 3. EMAIL & PDF SERVICES
                    // ==========================================


                    // ==========================================
                    // 4. DATA PREPARATION & XML HELPERS
                    // ==========================================

                    //services.AddMemoryCache();

                    // ==========================================
                    // 5. DIRECT POSTGRESQL REPOSITORIES (No Factory)
                    // ==========================================



                    //// Register FastReport
                    //FastReport.Utils.RegisteredObjects.AddConnection(typeof(MsSqlDataConnection));
                    //FastReport.Utils.RegisteredObjects.AddConnection(typeof(FastReport.Data.PostgresDataConnection));
                });

    }
}