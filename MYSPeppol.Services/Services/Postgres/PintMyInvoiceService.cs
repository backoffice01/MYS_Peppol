using Common.Config;
using Common.DataAccess.PostgreSql;
using MYSPeppol.Models;
using NpgsqlTypes;
using System.Data;
using System.Globalization;

namespace MYSPeppol.Services.Services.Postgres
{
    /// <summary>
    /// Reads the invoices LHDN has validated, with only the columns the PINT-MY XML needs.
    /// </summary>
    public class PintMyInvoiceService
    {
        private const string ClearedStatus = "IRBResponseSuccess";
        private readonly QueryHelper _queryHelper;

        public PintMyInvoiceService(DbConfig dbConfig)
        {
            _queryHelper = new QueryHelper(dbConfig.ConnectionString);
        }

        /// <summary>Cleared invoices with an Id greater than afterId, ordered by Id.</summary>
        public async Task<List<Invoice>> GetClearedInvoices(int afterId, int batchSize)
        {
            const string sql = @"SELECT id, einvoicenumber, cbcinvoicetypecode, einvoicedatetime, cbcdocumentcurrencycode, cbccurrencyexchangerate,
                       cbcsourceinvoicenumber, irbmuniqueidentifiernumber, validationlink, cbcirbmvalidationdate,
                       cbcsellername, cbcsellervatid, cbcscategory, cbcsbrnnumber, cbcsnric, cbcsellersstregistrationnumber,
                       cbcsellertourismtaxregistrationnumber, cbcmsiccode, cbcbusinessactivitydesc, cbcsellerelectronicmail, cbcsellertelephone,
                       cbcsstreetname, cbcsadditionalstreetname1, cbcsadditionalstreetname2, cbcspostalzone, cbcscityname,
                       cbcscountrysubentity, cbcscountryidentificationcode,
                       cbcbuyername, cbcbuyervatid, cbcbcategory, cbcbbrnnumber, cbcbnric, cbcbsstregistrationnumber,
                       cbcbuyerelectronicmail, cbcbuyertelephone,
                       cbcbstreetname, cbcbadditionalstreetname1, cbcbadditionalstreetname2, cbcbpostalzone, cbcbcityname,
                       cbcbcountrysubentity, cbcbcountryidentificationcode,
                       paymentmode, cbcsupplierbankaccountnumber, cacpaymentterms, cbcpaiddate, cbcpaidtime,
                       cbclineextensionamount, cbctaxexclusiveamount, cbctaxinclusiveamount, cbcpayableamount,
                       prepaidamount, payableroundingamount
                FROM InvoiceData
                WHERE Status = @Status AND Id > @AfterId
                ORDER BY Id
                LIMIT @BatchSize";
            var parameters = new List<IDataParameter>
            {
                QueryHelper.CreateSqlParameter("@Status", ClearedStatus, NpgsqlDbType.Varchar),
                QueryHelper.CreateSqlParameter("@AfterId", afterId, NpgsqlDbType.Integer),
                QueryHelper.CreateSqlParameter("@BatchSize", batchSize, NpgsqlDbType.Integer)
            };
            return (await _queryHelper.Read(sql, parameters, InvoiceMake, 180))?.ToList() ?? new List<Invoice>();
        }

        private static readonly Func<IDataReader, Invoice> InvoiceMake = r => new Invoice
        {
            Id = Convert.ToInt32(r["id"]),
            eInvoiceNumber = Str(r["einvoicenumber"]),
            cbcInvoiceTypeCode = Str(r["cbcinvoicetypecode"]),
            eInvoiceDateTime = Date(r["einvoicedatetime"]),
            cbcDocumentCurrencyCode = Str(r["cbcdocumentcurrencycode"]),
            cbcCurrencyExchangeRate = Str(r["cbccurrencyexchangerate"]),
            SourceInvoıceNumber = Str(r["cbcsourceinvoicenumber"]),
            IRBMUniqueIdentifierNumber = Str(r["irbmuniqueidentifiernumber"]),
            ValidationLink = Str(r["validationlink"]),
            cbcIRBMValidationDate = Date(r["cbcirbmvalidationdate"]),

            cbcSellerName = Str(r["cbcsellername"]),
            cbcSellerVATID = Str(r["cbcsellervatid"]),
            cbcSCategory = Str(r["cbcscategory"]),
            cbcSBRNNumber = Str(r["cbcsbrnnumber"]),
            cbcSNRIC = Str(r["cbcsnric"]),
            cbcSellerSSTRegistrationNumber = Str(r["cbcsellersstregistrationnumber"]),
            cbcSellerTourismTaxRegistrationNumber = Str(r["cbcsellertourismtaxregistrationnumber"]),
            cbcMSICCode = Str(r["cbcmsiccode"]),
            cbcBusinessActivityDesc = Str(r["cbcbusinessactivitydesc"]),
            cbcSellerElectronicMail = Str(r["cbcsellerelectronicmail"]),
            cbcSellerTelephone = Str(r["cbcsellertelephone"]),
            cbcSStreetName = Str(r["cbcsstreetname"]),
            cbcSAdditionalStreetName1 = Str(r["cbcsadditionalstreetname1"]),
            cbcSAdditionalStreetName2 = Str(r["cbcsadditionalstreetname2"]),
            cbcSPostalZone = Str(r["cbcspostalzone"]),
            cbcSCityName = Str(r["cbcscityname"]),
            cbcSCountrySubentity = Str(r["cbcscountrysubentity"]),
            cbcSCountryIdentificationCode = Str(r["cbcscountryidentificationcode"]),

            cbcBuyerName = Str(r["cbcbuyername"]),
            cbcBuyerVATID = Str(r["cbcbuyervatid"]),
            cbcBCategory = Str(r["cbcbcategory"]),
            cbcBBRNNumber = Str(r["cbcbbrnnumber"]),
            cbcBNRIC = Str(r["cbcbnric"]),
            cbcBSSTRegistrationNumber = Str(r["cbcbsstregistrationnumber"]),
            cbcBuyerElectronicMail = Str(r["cbcbuyerelectronicmail"]),
            cbcBuyerTelephone = Str(r["cbcbuyertelephone"]),
            cbcBStreetName = Str(r["cbcbstreetname"]),
            cbcBAdditionalStreetName1 = Str(r["cbcbadditionalstreetname1"]),
            cbcBAdditionalStreetName2 = Str(r["cbcbadditionalstreetname2"]),
            cbcBPostalZone = Str(r["cbcbpostalzone"]),
            cbcBCityName = Str(r["cbcbcityname"]),
            cbcBCountrySubentity = Str(r["cbcbcountrysubentity"]),
            cbcBCountryIdentificationCode = Str(r["cbcbcountryidentificationcode"]),

            PaymentMode = Str(r["paymentmode"]),
            cbcSupplierBankAccountNumber = Str(r["cbcsupplierbankaccountnumber"]),
            cacPaymentTerms = Str(r["cacpaymentterms"]),
            cbcPaidDate = Date(r["cbcpaiddate"]),
            cbcPaidTime = Str(r["cbcpaidtime"]),

            cbcLineExtensionAmount = Str(r["cbclineextensionamount"]),
            cbcTaxExclusiveAmount = Str(r["cbctaxexclusiveamount"]),
            cbcTaxInclusiveAmount = Str(r["cbctaxinclusiveamount"]),
            cbcPayableAmount = Str(r["cbcpayableamount"]),
            PrePaidAmount = Str(r["prepaidamount"]),
            PayableRoundingAmount = Str(r["payableroundingamount"]),
        };

        private static string? Str(object value)
        {
            if (value == null || value == DBNull.Value) return null;
            string? text = value is IFormattable f ? f.ToString(null, CultureInfo.InvariantCulture) : value.ToString();
            return string.IsNullOrWhiteSpace(text) ? null : text.Trim();
        }

        private static DateTime? Date(object value) =>
            value == null || value == DBNull.Value ? null : Convert.ToDateTime(value, CultureInfo.InvariantCulture);
    }
}
