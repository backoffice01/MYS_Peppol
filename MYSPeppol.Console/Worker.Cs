using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Console = System.Console;

namespace MYSPeppol.Console
{
    public class Worker : IHostedService
    {
        private readonly PintMyXmlProcessor _pintMyXmlProcessor;

        public Worker(PintMyXmlProcessor pintMyXmlProcessor)
        {
            _pintMyXmlProcessor = pintMyXmlProcessor;
        }

        public async Task StartAsync(CancellationToken cancellationToken)
        {
            System.Console.WriteLine("Worker Service Started");


            while (!cancellationToken.IsCancellationRequested)
            {
                try
                {
                    // Fetch cleared invoices and create their PINT-MY XML
                    await _pintMyXmlProcessor.ProcessPendingInvoices(cancellationToken);

                    // Small delay to avoid tight loop
                    await Task.Delay(2000, cancellationToken);
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    // with the exception -> log file + support email (SupportAlertSink)
                    Serilog.Log.Error(ex, "Worker loop failed (ProcessType {ProcessType}, DocumentType {DocumentType}), restarting in 5 s");

                    // Prevent crash loop
                    await Task.Delay(5000, cancellationToken);
                }
            }
            System.Console.WriteLine("🛑 Worker Service Stopped");
        }

        public Task StopAsync(CancellationToken cancellationToken)
        {
            throw new NotImplementedException();
        }
    }
}
