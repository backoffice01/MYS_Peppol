using Microsoft.Extensions.Options;
using MYSPeppol.Models;
using MYSPeppol.Services.Interface;
using MYSPeppol.Services.Services.Postgres;
using MYSPeppol.XMLGenerate;
using Serilog;

namespace MYSPeppol.Console
{
    /// <summary>
    /// Fetches the invoices LHDN has validated and writes the PINT-MY XML of each one to AppSettings:XMLOutputPath.
    /// An invoice whose XML file already exists is skipped. The database is only read.
    /// </summary>
    public class PintMyXmlProcessor
    {
        private const int BatchSize = 50;
        private static readonly TimeSpan ScanInterval = TimeSpan.FromSeconds(60);

        private readonly PintMyInvoiceService _pintMyInvoiceService;
        private readonly IeInvoiceServices _eInvoiceServices;
        private readonly PintMyXmlGenerator _xmlGenerator;
        private readonly Appsetting _appSettings;
        private DateTime _nextScanUtc = DateTime.MinValue;

        public PintMyXmlProcessor(PintMyInvoiceService pintMyInvoiceService, IeInvoiceServices eInvoiceServices,
                                  PintMyXmlGenerator xmlGenerator, IOptions<Appsetting> appSettings)
        {
            _pintMyInvoiceService = pintMyInvoiceService;
            _eInvoiceServices = eInvoiceServices;
            _xmlGenerator = xmlGenerator;
            _appSettings = appSettings.Value;
        }

        /// <summary>Creates the XML of every cleared invoice that has none yet (at most once per minute).</summary>
        public async Task ProcessPendingInvoices(CancellationToken cancellationToken)
        {
            if (DateTime.UtcNow < _nextScanUtc) return;

            int afterId = 0, created = 0, failed = 0;
            while (!cancellationToken.IsCancellationRequested)
            {
                var invoices = await _pintMyInvoiceService.GetClearedInvoices(afterId, BatchSize);
                if (invoices.Count == 0) break;

                foreach (var invoice in invoices)
                {
                    afterId = invoice.Id;
                    string path = Path.Combine(_appSettings.XMLOutputPath, _xmlGenerator.GetFileName(invoice));
                    if (File.Exists(path)) continue;

                    try
                    {
                        var lines = await _eInvoiceServices.GetInvoiceLineItems(invoice.Id);
                        var allowanceCharges = await _eInvoiceServices.GetInvoiceAllowanceCharges(invoice.Id);
                        string written = await _xmlGenerator.WriteXml(invoice, lines, allowanceCharges, _appSettings.XMLOutputPath, cancellationToken);
                        created++;

                        System.Console.WriteLine($"Invoice {invoice.Id} ({invoice.eInvoiceNumber}): PINT-MY XML written to {written}");

                        Log.Information("Invoice {InvoiceId} ({InvoiceNumber}): PINT-MY XML written to {Path}", invoice.Id, invoice.eInvoiceNumber, written);
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        failed++;
                        Log.Error(ex, "Invoice {InvoiceId} ({InvoiceNumber}): PINT-MY XML not created", invoice.Id, invoice.eInvoiceNumber);
                    }
                }
            }

            if (created > 0 || failed > 0)
                Log.Information("PINT-MY XML pass done: {Created} created, {Failed} failed", created, failed);
            _nextScanUtc = DateTime.UtcNow + ScanInterval;
        }
    }
}
