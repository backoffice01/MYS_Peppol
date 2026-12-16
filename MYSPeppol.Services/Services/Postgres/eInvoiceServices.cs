using Common.Config;
using Common.DataAccess.PostgreSql;
using Common.DataAccess.RDBMS;
using Microsoft.AspNetCore.Http;
using MYSPeppol.Models;
using MYSPeppol.Services.Interface;
using NpgsqlTypes;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MYSPeppol.Services.Services.Postgres
{
    public class eInvoiceServices : IeInvoiceServices
    {
        private readonly QueryHelper _queryHelper = null;
        private readonly QueryHelper _queryHelperMain = null;
        private readonly string _connectionString;
        private readonly Appsetting _appSettings;
        private readonly dynamic returnOutput = new System.Dynamic.ExpandoObject();
        private readonly string connectionString;
        private readonly IHttpContextAccessor _httpContextAccessor;
        public string conectionstring = null;
        private readonly string _BulkConnectionString;

        public eInvoiceServices(DbConfig dbConfig, ConnectionStringManagerv1 connManager)
        {
            _connectionString = dbConfig.ConnectionString;
            _queryHelperMain = new QueryHelper(dbConfig.ConnectionString);

            var tenantConn = connManager.GetConnectionString();
            var initialConnectionString = !string.IsNullOrEmpty(tenantConn)
                                         ? tenantConn
                                         : dbConfig.ConnectionString;

            connectionString = initialConnectionString;
            _queryHelper = new QueryHelper(initialConnectionString);
            _BulkConnectionString = initialConnectionString;
        }

        public static bool ColumnExists(IDataReader reader, string columnName)
        {
            var schemaTable = reader.GetSchemaTable();
            return schemaTable != null && schemaTable.Rows.Cast<DataRow>()
                .Any(row => row["ColumnName"].ToString().Equals(columnName, StringComparison.OrdinalIgnoreCase));
        }

        #region Service Make

        private readonly Func<IDataReader, Invoice> InvoiceMake = reader =>
        new Invoice
        {
            PDFXml = reader["PDFXml"] == DBNull.Value ? null : (byte[])reader["PDFXml"],
            PDFBlob = reader["PDFBlob"] == DBNull.Value ? null : (byte[])reader["PDFBlob"],
            PDFWithQRBlob = reader["PDFWithQRBlob"] == DBNull.Value ? null : (byte[])reader["PDFWithQRBlob"],
            mode = reader["mode"].AsString(),

            MaintenanceStatus = ColumnExists(reader, "MaintenanceStatus") ? reader["MaintenanceStatus"].AsString() : null,
            PDFRegen = ColumnExists(reader, "PDFRegen") ? reader["PDFRegen"].AsString() : null,

            EmailResend = ColumnExists(reader, "EmailResend") ? reader["EmailResend"].AsString() : null,
            PDFSFTPRegen = ColumnExists(reader, "PDFSFTPRegen") ? reader["PDFSFTPRegen"].AsString() : null,
            PDFandEmailRegen = ColumnExists(reader, "PDFandEmailRegen") ? reader["PDFandEmailRegen"].AsString() : null,

            SubmittedToIRBDate = reader["SubmittedToIRBDate"].AsDateTime(),

            TenantId = ColumnExists(reader, "TenantId") ? reader["TenantId"].AsInt() : 0,

            RN = ColumnExists(reader, "RN") ? reader["RN"].AsString() : null,
            MRN = ColumnExists(reader, "MRN") ? reader["MRN"].AsString() : null,

            Entity = ColumnExists(reader, "Entity") ? reader["Entity"].AsString() : null,
            InputMode = ColumnExists(reader, "InputMode") ? reader["InputMode"].AsString() : null,
            FileVersion = ColumnExists(reader, "FileVersion") ? reader["FileVersion"].AsString() : null,
            SFTPFileLocation = ColumnExists(reader, "SFTPFileLocation") ? reader["SFTPFileLocation"].AsString() : null,
            SFTPClientFileName = ColumnExists(reader, "SFTPClientFileName") ? reader["SFTPClientFileName"].AsString() : null,
            SFTPCompletion = ColumnExists(reader, "SFTPCompletion") ? reader["SFTPCompletion"].AsString() : null,
            SFTPClientFileDateTime = ColumnExists(reader, "SFTPClientFileDateTime") ? reader["SFTPClientFileDateTime"].AsDateTime() : null,
            SFTPAIFFileDateTime = ColumnExists(reader, "SFTPAIFFileDateTime") ? reader["SFTPAIFFileDateTime"].AsDateTime() : null,

            SourceInvoıceNumber = reader["SourceInvoıceNumber"].AsString(),
            EmailAttachmentFileName = reader["EmailAttachmentFileName"].AsString(),
            OutputFileName = reader["OutputFileName"].AsString(),
            Id = reader["Id"].AsInt(),
            Delivery_SendEmail = reader["Delivery_SendEmail"].AsBool(),
            templateId = reader["templateId"].AsInt(),
            cbcBuyerCompanyID = reader["cbcBuyerCompanyID"].AsString(),
            schemeAgencyName = reader["schemeAgencyName"].AsString(),
            ExportAuthorizationNumber = reader["ExportAuthorizationNumber"].AsString(),
            cbcIDInvoiceNumber = reader["cbcIDInvoiceNumber"].AsString(),
            eInvoiceType = reader["eInvoiceType"].AsString(),
            Status = reader["Status"].AsString(),
            cbcDocumentCurrencyCode = reader["cbcDocumentCurrencyCode"].AsString(),
            eInvoiceNumber = reader["eInvoiceNumber"].AsString(),
            eInvoiceDateTime = reader["eInvoiceDateTime"].AsDateTime(),
            SourceFileName = reader["SourceFileName"].AsString(),
            cbcBAdditionalStreetName1 = reader["cbcBAdditionalStreetName1"].AsString(),
            cbcBAdditionalStreetName2 = reader["cbcBAdditionalStreetName2"].AsString(),
            cbcBCityName = reader["cbcBCityName"].AsString(),
            cbcBCountryIdentificationCode = reader["cbcBCountryIdentificationCode"].AsString(),
            cbcBCountrySubentity = reader["cbcBCountrySubentity"].AsString(),
            cbcBPostalZone = reader["cbcBPostalZone"].AsString(),
            cbcBSSTRegistrationNumber = reader["cbcBSSTRegistrationNumber"].AsString(),
            cbcBStreetName = reader["cbcBStreetName"].AsString(),
            cbcBusinessActivityDesc = reader["cbcBusinessActivityDesc"].AsString(),
            cbcBuyerElectronicMail = reader["cbcBuyerElectronicMail"].AsString(),
            cbcBuyerName = reader["cbcBuyerName"].AsString(),
            cbcBuyerTelephone = reader["cbcBuyerTelephone"].AsString(),
            cbcBuyerVATID = reader["cbcBuyerVATID"].AsString(),
            cbcDescription = reader["cbcDescription"].AsString(),
            cbcEndDate = reader["cbcEndDate"].AsDateTime(),
            cacPaymentTerms = reader["cacPaymentTerms"].AsString(),
            cbcInvoiceTypeCode = reader["cbcInvoiceTypeCode"].AsString(),
            cbcPaidDate = reader["cbcPaidDate"].AsDateTime(),
            cbcPaidTime = reader["cbcPaidTime"].AsString(),
            cbcIRBMValidationDate = reader["cbcIRBMValidationDate"].AsDateTime(),
            cbcIssueDate = reader["cbcIssueDate"].AsString(),
            cbcLineExtensionAmount = reader["cbcLineExtensionAmount"].AsString(),
            cbcMSICCode = reader["cbcMSICCode"].AsString(),
            cbcPayableAmount = reader["cbcPayableAmount"].AsString(),
            cbcSAdditionalStreetName1 = reader["cbcSAdditionalStreetName1"].AsString(),
            cbcSAdditionalStreetName2 = reader["cbcSAdditionalStreetName2"].AsString(),
            cbcSCityName = reader["cbcSCityName"].AsString(),
            cbcSCountryIdentificationCode = reader["cbcSCountryIdentificationCode"].AsString(),
            cbcSCountrySubentity = reader["cbcSCountrySubentity"].AsString(),
            cbcSellerElectronicMail = reader["cbcSellerElectronicMail"].AsString(),
            cbcSellerName = reader["cbcSellerName"].AsString(),
            cbcSellerSSTRegistrationNumber = reader["cbcSellerSSTRegistrationNumber"].AsString(),
            cbcSellerTelephone = reader["cbcSellerTelephone"].AsString(),
            cbcSellerTourismTaxRegistrationNumber = reader["cbcSellerTourismTaxRegistrationNumber"].AsString(),
            cbcSellerVATID = reader["cbcSellerVATID"].AsString(),
            cbcSPostalZone = reader["cbcSPostalZone"].AsString(),
            cbcSStreetName = reader["cbcSStreetName"].AsString(),
            cbcStartDate = reader["cbcStartDate"].AsDateTime(),
            cbcTaxExclusiveAmount = reader["cbcTaxExclusiveAmount"].AsString(),
            cbcTaxInclusiveAmount = reader["cbcTaxInclusiveAmount"].AsString(),
            eTemplateId = reader["eTemplateId"].AsInt(),
            InvoiceVersion = reader["InvoiceVersion"].AsString(),
            IRBMUniqueNo = reader["IRBMUniqueNo"].AsString(),
            PayableRoundingAmount = reader["PayableRoundingAmount"].AsString(),
            PrePaidAmount = reader["PrePaidAmount"].AsString(),
            TotalAllowanceAmount = reader["TotalAllowanceAmount"].AsString(),
            TotalChangeAmount = reader["TotalChangeAmount"].AsString(),
            TotalLineAmount = reader["TotalLineAmount"].AsString(),
            TotalTaxAmount = reader["TotalTaxAmount"].AsString(),
            cbcSCategory = reader["cbcSCategory"].AsString(),
            cbcSBRNNumber = reader["cbcSBRNNumber"].AsString(),
            cbcSNRIC = reader["cbcSNRIC"].AsString(),
            cbcBCategory = reader["cbcBCategory"].AsString(),
            cbcBBRNNumber = reader["cbcBBRNNumber"].AsString(),
            cbcBNRIC = reader["cbcBNRIC"].AsString(),
            IRBMUniqueIdentifierNumber = reader["IRBMUniqueIdentifierNumber"].AsString(),
            cbcBillReferenceNumber = reader["cbcBillReferenceNumber"].AsString(),
            cbcCurrencyExchangeRate = reader["cbcCurrencyExchangeRate"].AsString(),
            cbcSupplierBankAccountNumber = reader["cbcSupplierBankAccountNumber"].AsString(),
            PaymentMode = reader["PaymentMode"].AsString(),
            OutputFormat = reader["OutputFormat"].AsString(),
            ValidationLink = reader["ValidationLink"].AsString(),
            sourcename = reader["sourcename"].AsString(),
            taxofficeschedulerid = reader["taxofficeschedulerid"].AsInt(),
        };

        private readonly Func<IDataReader, InvoiceLineItem> InvoiceLineMake = reader =>
       new InvoiceLineItem
       {
           InvoiceId = reader["InvoiceId"].AsInt(),
           Id = reader["Id"].AsInt(),
           cbcBaseQuantity = reader["cbcBaseQuantity"].AsString(),
           cbcDescription = reader["cbcDescription"].AsString(),
           cbcIDItemCountryOfOrigin = reader["cbcIDItemCountryOfOrigin"].AsString(),
           cbcIDVATcategoryCode = reader["cbcIDVATcategoryCode"].AsString(),
           cbcMeasure = reader["cbcMeasure"].AsString(),
           cbcPrice = reader["cbcPrice"].AsString(),
           cbcTaxAmount = reader["cbcTaxAmount"].AsString(),
           cbcTaxExemptionDetails = reader["cbcTaxExemptionDetails"].AsString(),
           cbcTaxRate = reader["cbcTaxRate"].AsString(),
           cbcTaxType = reader["cbcTaxType"].AsString(),
           cbcItemClassificationCode = reader["cbcItemClassificationCode"].AsString(),
           cbcTaxschemeAgencyCode = reader["cbcTaxschemeAgencyCode"].AsString(),
           cbcInvoiceLineNetAmount = reader["cbcInvoiceLineNetAmount"].AsString(),
           cbcTaxschemeAgencyID = reader["cbcTaxschemeAgencyID"].AsString(),
           cbcTaxschemeID = reader["cbcTaxschemeID"].AsString(),
           ProductId = reader["ProductId"].AsString(),
           cbcItemClassificationClass = reader["cbcItemClassificationClass"].AsString(),
           cbcSubtotal = reader["cbcSubtotal"].AsString(),
       };

        public readonly Func<IDataReader, InvoiceAllowanceCharge> MakeInvoiceAllowanceCharge = reader =>
        new InvoiceAllowanceCharge
        {
            AllowanceChargeId = reader["AllowanceChargeId"].AsInt(),
            AccountingCost = reader["AccountingCost"].AsString(),
            AccountingCostCode = reader["AccountingCostCode"].AsString(),
            AllowanceCharge = reader["AllowanceCharge"].AsString(),
            AllowanceChargeReason = reader["AllowanceChargeReason"].AsString(),
            AllowanceChargeReasonCode = reader["AllowanceChargeReasonCode"].AsString(),
            Amount = reader["Amount"].AsString(),
            BaseAmount = reader["BaseAmount"].AsString(),
            ChargeIndicator = reader["ChargeIndicator"].AsBool(),
            InvoiceItemItemcode = reader["InvoiceItemItemcode"].AsString(),
            InvoiceItemLineId = reader["InvoiceItemLineId"].AsInt(),
            InvoiceNumber = reader["InvoiceNumber"].AsString(),
            MultiplierFactorNumeric = reader["MultiplierFactorNumeric"].AsString(),
            PaymentMeans = reader["PaymentMeans"].AsString(),
            PerUnitAmount = reader["PerUnitAmount"].AsString(),
            SequenceNumeric = reader["SequenceNumeric"].AsString(),
            TaxCategory = reader["TaxCategory"].AsString(),
            TaxTotal = reader["TaxTotal"].AsString(),
        };

        public readonly Func<IDataReader, InvoiceAdditionalReference> AdditionalRefMake = reader =>
        new InvoiceAdditionalReference
        {
            Id = reader["Id"].AsInt(),
            InvoiceId = reader["InvoiceId"].AsInt(),
            DocName = reader["DocName"].AsString(),
            DocType = reader["DocType"].AsString(),
            ExternalReferenceUri = reader["ExternalReferenceUri"].AsString(),
            IssueDate = reader["IssueDate"].AsDateTime(),
        };

        private readonly Func<IDataReader, DocTaxSubTotal> DocTaxSubTotalMake = reader =>
        new DocTaxSubTotal
        {
            DocumentSubTotalId = reader["DocumentSubTotalId"].AsInt(),
            InvoiceId = reader["InvoiceId"].AsInt(),
            CategoryTaxableAmount = reader["CategoryTaxableAmount"].AsString(),
            CategoryTaxAmount = reader["CategoryTaxAmount"].AsString(),
            CategoryTaxCategory = reader["CategoryTaxCategory"].AsString(),
            CategoryTaxExemptionReason = reader["CategoryTaxExemptionReason"].AsString(),
            cbcTaxschemeAgencyCode = reader["cbcTaxschemeAgencyCode"].AsString(),
            cbcTaxschemeAgencyID = reader["cbcTaxschemeAgencyID"].AsString(),
            CategoryTaxRate = reader["CategoryTaxRate"].AsString(),
            CategoryTotalLines = reader["CategoryTotalLines"].AsString(),
            TaxAmount = reader["TaxAmount"].AsString(),
            CategoryTaxSchemeId = reader["CategoryTaxSchemeId"].AsString(),
            AmountExemptedfromTax = reader["AmountExemptedfromTax"].AsString(),
            InvoiceLineItemId = reader["InvoiceLineItemId"].AsInt(),
        };

        #endregion Service Make

        #region GetInvoice

        public async Task<List<Invoice>> GetInvoices(string ids)
        {
            try
            {
                //string sql = $"select * from InvoiceData where Status = @Status";
                string sql = @"SELECT * FROM InvoiceData
                    WHERE Status = @Status
                    ORDER BY Id
                    LIMIT 10";
                var parameters = new List<IDataParameter>
                {
                        QueryHelper.CreateSqlParameter("@Status", "IRBResponseSuccess", NpgsqlDbType.Varchar)
                        //QueryHelper.CreateSqlParameter("@Status", "Processing", NpgsqlDbType.Varchar)
                };

                var data = (await _queryHelper.Read(sql, parameters, InvoiceMake, 180))?.ToList();

                return data;
            }
            catch (Exception)
            {
                throw;
            }
        }

        public async Task<List<InvoiceLineItem>> GetInvoiceLineItems(int ids)
        {
            try
            {
                string sql = $"SELECT * FROM InvoiceLineItems WHERE InvoiceId = @ids";
                var parameters = new List<IDataParameter>
                    {
                        QueryHelper.CreateSqlParameter("@ids", ids, NpgsqlDbType.Integer)
                    };
                var value = (await _queryHelper.Read(sql, parameters, InvoiceLineMake)).ToList();

                return value;
            }
            catch (Exception)
            {
                throw;
            }
        }


        public async Task<DocTaxSubTotal> GetDocTaxSubTotal(int ids)
        {
            try
            {
                string sql = $"SELECT * FROM DocTaxSubTotal WHERE InvoiceId = @ids";
                var parameters = new List<IDataParameter>
                    {
                        QueryHelper.CreateSqlParameter("@ids", ids, NpgsqlDbType.Integer)
                    };
                var value = (await _queryHelper.Read(sql, parameters, DocTaxSubTotalMake)).FirstOrDefault();
                return value;
            }
            catch (Exception)
            {
                throw;
            }
        }

        public async Task<List<InvoiceAllowanceCharge>> GetInvoiceAllowanceCharges(int InvoiceId)
        {
            try
            {
                const string sql = "Select * from InvoiceAllowanceCharge WHERE  InvoiceId = @InvoiceId";

                var parameters = new List<IDataParameter>
                {
                    QueryHelper.CreateSqlParameter("@InvoiceId", InvoiceId,  NpgsqlDbType.Integer)
                };

                var data = (await _queryHelper.Read(sql, parameters, MakeInvoiceAllowanceCharge)).ToList();
                return data;
            }
            catch (Exception ex)
            {
                throw;
            }
        }




        #endregion GetInvoice

    }
}
