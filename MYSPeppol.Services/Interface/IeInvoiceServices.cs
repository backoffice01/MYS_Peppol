using MYSPeppol.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MYSPeppol.Services.Interface
{
    public interface IeInvoiceServices
    {
        Task<List<Invoice>> GetInvoices(string ids);
        Task<List<InvoiceLineItem>> GetInvoiceLineItems(int ids);
        Task<DocTaxSubTotal> GetDocTaxSubTotal(int ids);
        Task<List<InvoiceAllowanceCharge>> GetInvoiceAllowanceCharges(int InvoiceId);



    }
}
