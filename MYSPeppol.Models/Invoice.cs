using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MYSPeppol.Models
{
    public class Invoice
    {
        public int Id { get; set; }
        public int TenantId { get; set; }
        public int ReceiptId { get; set; }
        public bool Delivery_SendEmail { get; set; }
        public int taxofficeschedulerid { get; set; }
        public string? LongId { get; set; }
        public string? EmailAttachmentFileName { get; set; }
        public string? ExportAuthorizationNumber { get; set; }
        public string? OutputFileName { get; set; }

        public string? MaintenanceStatus { get; set; }
        public string? PDFRegen { get; set; }
        public string? EmailResend { get; set; }
        public string? PDFSFTPRegen { get; set; }
        public string? PDFandEmailRegen { get; set; }

        public string? MRN { get; set; }
        public string? RN { get; set; }
        public string? Entity { get; set; }
        public string? InputMode { get; set; }
        public string? FileVersion { get; set; }
        public string? SFTPFileLocation { get; set; }
        public string? SFTPClientFileName { get; set; }
        public string? SFTPCompletion { get; set; }
        public DateTime? SFTPClientFileDateTime { get; set; }
        public DateTime? SFTPAIFFileDateTime { get; set; }
        public string? sourcename { get; set; }
        public string? SourceFileName { get; set; }
        public string? eInvoiceNumber { get; set; }
        public string? SourceInvoıceNumber { get; set; }
        public string? OutputFormat { get; set; }
        public string? mode { get; set; }
        public string? Status { get; set; }
        public string? cbcInvoiceTypeCode { get; set; }
        public string? cbcIssueDate { get; set; }
        public string? cbcLineExtensionAmount { get; set; }
        public string? cbcSellerName { get; set; }
        public string? cbcBuyerName { get; set; }
        public string? cbcBuyerCompanyID { get; set; }
        public string? ValidationLink { get; set; }
        public string? cbcSellerVATID { get; set; }
        public string? cbcBuyerVATID { get; set; }
        public string? cbcDescription { get; set; }
        public string? eInvoiceType { get; set; }
        public int? eTemplateId { get; set; }
        public int? templateId { get; set; }
        public DateTime? eInvoiceDateTime { get; set; }
        public DateTime? IRBMValidationDate { get; set; }
        public DateTime? IRBMValidationTime { get; set; }
        public DateTime? ValidityEndDateTime { get; set; }
        public string? cacPaymentTerms { get; set; }
        public string? RemainingHours { get; set; }
        public string? cbcIDInvoiceNumber { get; set; }
        public string? cbcSellerElectronicMail { get; set; }
        public string? cbcBuyerElectronicMail { get; set; }
        public string? cbcDocumentCurrencyCode { get; set; }
        public string? cbcPayableAmount { get; set; }
        public string? cbcTaxExclusiveAmount { get; set; }
        public string? cbcTaxInclusiveAmount { get; set; }
        public string? cbcSellerTelephone { get; set; }
        public string? cbcBuyerTelephone { get; set; }
        public string? cbcBusinessActivityDesc { get; set; }
        public string? TotalAllowanceAmount { get; set; }
        public string? TotalTaxAmount { get; set; }
        public string? PrePaidAmount { get; set; }
        public DateTime? cbcPaidDate { get; set; }
        public string? cbcPaidTime { get; set; }
        public string? PayableRoundingAmount { get; set; }
        public string? TotalChangeAmount { get; set; }
        public string? TotalLineAmount { get; set; }
        public string? cbcMSICCode { get; set; }
        public DateTime? cbcIRBMValidationDate { get; set; }
        public string? IRBMUniqueNo { get; set; }
        public DateTime? UpdatedDate { get; set; }

        public object? PDFBlob { get; set; }
        public object? PDFXml { get; set; }
        public object? PDFWithQRBlob { get; set; }
        public string? InvoiceVersion { get; set; }
        public string? cbcSellerSSTRegistrationNumber { get; set; }
        public string? cbcSellerTourismTaxRegistrationNumber { get; set; }
        public string? cbcSStreetName { get; set; }
        public string? cbcSAdditionalStreetName1 { get; set; }
        public string? cbcSAdditionalStreetName2 { get; set; }
        public string? cbcSPostalZone { get; set; }
        public string? cbcSCityName { get; set; }
        public string? cbcSCountrySubentity { get; set; }
        public string? cbcSCountryIdentificationCode { get; set; }
        public string? cbcBStreetName { get; set; }
        public string? cbcBAdditionalStreetName1 { get; set; }
        public string? cbcBAdditionalStreetName2 { get; set; }
        public string? cbcBPostalZone { get; set; }
        public string? cbcBCityName { get; set; }
        public string? cbcBCountrySubentity { get; set; }
        public string? cbcBCountryIdentificationCode { get; set; }
        public string? cbcBSSTRegistrationNumber { get; set; }
        public DateTime? cbcStartDate { get; set; }
        public DateTime? cbcEndDate { get; set; }

        public string? cbcSCategory { get; set; }
        public string? cbcSBRNNumber { get; set; }
        public string? cbcSNRIC { get; set; }
        public string? cbcBCategory { get; set; }
        public string? cbcBBRNNumber { get; set; }
        public string? cbcBNRIC { get; set; }
        public string? IRBMUniqueIdentifierNumber { get; set; }
        public string? cbcCurrencyExchangeRate { get; set; }
        public string? PaymentMode { get; set; }
        public string? cbcSupplierBankAccountNumber { get; set; }
        public string? cbcBillReferenceNumber { get; set; }
        public string? schemeAgencyName { get; set; }

        public int isSearch { get; set; }
        public string? IhhFacilityCode { get; set; }


        public string? Sourcedocumentcode { get; set; }
        public DateTime SubmittedToIRBDate { get; set; }



        public string cbcIDVATcategoryCode { get; set; }
        public string cbcTaxExemptionReason { get; set; }
        public string filename { get; set; }
        public TimeSpan Checke2ActionTime { get; set; }
        public DateTime DataTıme { get; set; }
        public DateTime SourceDocumentDateTime { get; set; }
        public DateTime CreatedDate { get; set; }
        public DateTime ValidationDate { get; set; }
        public DateTime ValidityEndDateTıme { get; set; }
        public string CreatedBy { get; set; }
        public string ProcessType { get; set; }
        public string WorkflowType { get; set; }
        public string SchedulerName { get; set; }
        public string ETLJobName { get; set; }
        public string SourceCalculationMode { get; set; }
        public string EtlCalculationMode { get; set; }
        public string cbcTaxRate { get; set; }
        public string InputFormat { get; set; }
        public string Notifications { get; set; }
        public string NetAmount { get; set; }
        public string TotalInvoiceLines { get; set; }
        public string Delivery_emailValidation { get; set; }
        public string TotalSplits { get; set; }
        public string CancelDateTime { get; set; }
        public string CancelStatusReason { get; set; }
        public string ValidityStatus { get; set; }

        public string UserId { get; set; }
        public string CustomerTenantId { get; set; }

    }

    public class InvoiceLineItem
    {
        public int Id { get; set; }
        public int LineId { get; set; }
        public int InvoiceId { get; set; }
        public string cbcIDVATcategoryCode { get; set; }
        public string ProductId { get; set; }
        public string cbcIDItemCountryOfOrigin { get; set; }
        public string cbcDescription { get; set; }
        public string cbcBaseQuantity { get; set; }
        public string? cbcTaxType { get; set; }
        public string? cbcTaxRate { get; set; }
        public string? cbcTaxAmount { get; set; }
        public string? cbcMeasure { get; set; }
        public string? cbcPrice { get; set; }
        public string? cbcTaxExemptionDetails { get; set; }
        public string? cbcItemClassificationCode { get; set; }
        public string? cbcTaxschemeID { get; set; }
        public string? cbcTaxschemeAgencyID { get; set; }
        public string? cbcTaxschemeAgencyCode { get; set; }
        public string? cbcInvoiceLineNetAmount { get; set; }
        public string? cbcItemClassificationClass { get; set; }
        public string? cbcSubtotal { get; set; }



        public string? cbcDescriptionCode { get; set; }
        public string? cbcBaseAmount { get; set; }
        public decimal? cbcAmount { get; set; }
        public decimal? cbcDiscountRate { get; set; }
        public string? cbcDiscountAmount { get; set; }
        public string? cbcAllowanceType { get; set; }
        public string? cbcAllowanceReasonCode { get; set; }
        public string? cbcAllowanceText { get; set; }
        public string? cbcAllowanceBaseAmount { get; set; }
        public string? cbcAllowanceMultiplierFactor { get; set; }
        public string? cbcAllowanceAmount { get; set; }
        public string? cbcChargeType { get; set; }
        public string? cbcChargeReasonCode { get; set; }
        public string? cbcChargeText { get; set; }
        public string? cbcChargeBaseAmount { get; set; }
        public string? cbcChargeMultiplierFactor { get; set; }
        public string? cbcChargeAmount { get; set; }
        public string? cbcTaxExemptedAmount { get; set; }
        public string? cbcTotalExcludingTax { get; set; }
        public string? cbcProductTariffClass { get; set; }
        public string? cbcNetAmount { get; set; }
        public string? cbcProductTariffCode { get; set; }
        public string? cbcSSTTaxCategory { get; set; }
        public string? Grouping { get; set; }
        public string? SourceDocumentCode { get; set; }

    }
    public class InvoiceAdditionalReference
    {
        public int Id { get; set; }
        public int InvoiceId { get; set; }
        public string DocName { get; set; }
        public string DocType { get; set; }
        public string ExternalReferenceUri { get; set; }
        public DateTime IssueDate { get; set; }
    }

    public class DocTaxSubTotal
    {
        public int DocumentSubTotalId { get; set; }
        public int InvoiceId { get; set; }
        public string TaxAmount { get; set; }
        public string CategoryTotalLines { get; set; }
        public string CategoryTaxCategory { get; set; }
        public string CategoryTaxableAmount { get; set; }
        public string CategoryTaxAmount { get; set; }
        public string CategoryTaxRate { get; set; }
        public string CategoryTaxExemptionReason { get; set; }
        public string CategoryTaxSchemeId { get; set; }
        public string cbcTaxschemeAgencyID { get; set; }
        public string cbcTaxschemeAgencyCode { get; set; }
        public string AmountExemptedfromTax { get; set; }
        public int InvoiceLineItemId { get; set; }
    }

    public class InvoiceAllowanceCharge
    {
        public int AllowanceChargeId { get; set; }
        public int InvoiceItemLineId { get; set; }
        public string InvoiceNumber { get; set; }
        public string InvoiceItemItemcode { get; set; }
        public string AllowanceCharge { get; set; }
        public bool ChargeIndicator { get; set; }
        public string AllowanceChargeReasonCode { get; set; }
        public string AllowanceChargeReason { get; set; }
        public string MultiplierFactorNumeric { get; set; }
        public string SequenceNumeric { get; set; }
        public string Amount { get; set; }
        public string BaseAmount { get; set; }
        public string AccountingCostCode { get; set; }
        public string AccountingCost { get; set; }
        public string PerUnitAmount { get; set; }
        public string TaxCategory { get; set; }
        public string TaxTotal { get; set; }
        public string PaymentMeans { get; set; }
    }


}
