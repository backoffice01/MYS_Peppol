using Microsoft.Extensions.Options;
using MYSPeppol.Models;
using MYSPeppol.XMLGenerate.Interface;
using Serilog;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection.Metadata.Ecma335;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace MYSPeppol.XMLGenerate
{
    public class eInvoiceXMLGenerate : IeInvoiceXMLGenerate
    {

        private readonly Appsetting _appsetting;

        public eInvoiceXMLGenerate(IOptions<Appsetting> appsetting)
        {
            _appsetting = appsetting.Value;
        }

        public async Task<string> InvoiceDocumentXml(Invoice rootdata, List<InvoiceLineItem> lineItems, List<InvoiceAllowanceCharge> allowanceCharges,
            List<DocTaxSubTotal> taxTotal, string outputFilePath, string DocSpecType)
        {
            try
            {
                string elementName = peppolProfiles.document_xmlns.Split(' ')[0];
                string mainNsValue = Regex.Match(peppolProfiles.document_xmlns, "xmlns=\"([^\"]+)\"").Groups[1].Value;
                string cacNsValue = Regex.Match(peppolProfiles.cac_xmlns, "xmlns:cac=\"([^\"]+)\"").Groups[1].Value;
                string cbcNsValue = Regex.Match(peppolProfiles.cbc_xmlns, "xmlns:cbc=\"([^\"]+)\"").Groups[1].Value;
                XNamespace xsiNsValue = Regex.Match(peppolProfiles.xsi_xmlns, "xmlns:xsi=\"([^\"]+)\"").Groups[1].Value;
                string xsischemaLocationNsValue = Regex.Match(peppolProfiles.XsischemaLocation_xmlns, "xsi:schemaLocation=\"([^\"]+)\"").Groups[1].Value;

                try
                {
                    decimal exchangeRate = decimal.Parse(rootdata.cbcCurrencyExchangeRate, System.Globalization.CultureInfo.InvariantCulture);
                    decimal taxAmount = taxTotal.Sum(x => decimal.Parse(x.TaxAmount, System.Globalization.CultureInfo.InvariantCulture));

                    decimal taxInclusiveAmount = decimal.Parse(rootdata.cbcTaxInclusiveAmount, System.Globalization.CultureInfo.InvariantCulture);

                    // VAT amount converted to AED
                    rootdata.cbcTaxCurrencyExchangeTaxAmount = (taxAmount * exchangeRate).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);

                    // Invoice total including VAT converted to AED
                    rootdata.cbcAdditionalDocumentReferenceVatDocumentDescription = (taxInclusiveAmount * exchangeRate).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);

                    rootdata.cbcAdditionalDocumentReferenceVatDocumentTypeCode =
                        "aedtotal-incl-vat";
                }
                catch (Exception ex)
                {
                    // Foreign currency: the AED VAT (IBT-111) and BTAE-20 are mandatory, never report them as 0.00
                    if (!string.IsNullOrWhiteSpace(rootdata.cbcDocumentCurrencyCode) && !string.Equals(rootdata.cbcDocumentCurrencyCode.Trim(), "AED", StringComparison.OrdinalIgnoreCase))
                        throw new InvalidOperationException($"AED VAT amount could not be calculated for currency {rootdata.cbcDocumentCurrencyCode}: check the exchange rate (CurrencyExchangerate) and the tax amounts.", ex);
                    rootdata.cbcTaxCurrencyExchangeTaxAmount = "0.00";
                }

                var (profileExecutionId, flagErrors) = BuildInvoiceTypeAndFlags(
                        DocKind.Invoice,
                        lineItems?.Select(l => l?.cbcTaxType),
                        documentMaster.Sub_Format ?? DocSpecType,
                        rootdata.cbcBEndpointID,
                        hasInvoicePeriod: HasDate(rootdata.cbcStartDate) || HasDate(rootdata.cbcEndDate),
                        hasDeliveryAddress: AllFilled(rootdata.cbcDeliveryStreetName, rootdata.cbcDeliveryCityName, rootdata.cbcDeliveryCountrySubentity));

                if (flagErrors.Count > 0)
                {
                    throw new InvalidOperationException(string.Join(" | ", flagErrors));
                }

                XNamespace ns = mainNsValue;
                XNamespace cac = cacNsValue;
                XNamespace cbc = cbcNsValue;

                string issueDate = null;
                string issueTime = null;
                if (date.HasValue) (issueDate, issueTime) = GetIssueDateAndTime(date.Value);

                XElement invoice = new XElement(ns + elementName,
                    new XAttribute("xmlns", ns),
                    new XAttribute(XNamespace.Xmlns + "cac", cac),
                    new XAttribute(XNamespace.Xmlns + "cbc", cbc),
                    new XAttribute(XNamespace.Xmlns + "xsi", xsiNsValue),
                    new XAttribute(xsiNsValue + "schemaLocation", xsischemaLocationNsValue),
                    CreateRequiredTag(cbc, "CustomizationID", peppolProfiles.Customization_ID),
                    CreateRequiredTag(cbc, "ProfileID", peppolProfiles.Profile_ID),
                    CreateRequiredTag(cbc, "ProfileExecutionID", profileExecutionId),
                    CreateRequiredTag(cbc, "ID", rootdata.eInvoiceNumber),
                    CreateRequiredTag(cbc, "UUID", documentMaster.Aif_Document_Uuid?.ToString()),
                    CreateRequiredTag(cbc, "IssueDate", issueDate),
                    IsNotBlank(issueTime) ? CreateTagIfNotBlank(cbc, "IssueTime", issueTime) : null,
                    rootdata.cbcDueDate.HasValue && rootdata.cbcDueDate.Value != DateTime.MinValue ? new XElement(cbc + "DueDate",
                    rootdata.cbcDueDate.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)) : null,
                    CreateRequiredTag(cbc, "InvoiceTypeCode", rootdata.cbcInvoiceTypeCode),
                    CreateTagIfNotBlank(cbc, "Note", rootdata.InvoiceNote),
                    rootdata.cbcTaxPointDate.HasValue && rootdata.cbcTaxPointDate.Value != DateTime.MinValue ? new XElement(cbc + "TaxPointDate",
                        rootdata.cbcTaxPointDate.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)) : null,
                    CreateRequiredTag(cbc, "DocumentCurrencyCode", rootdata.cbcDocumentCurrencyCode),
                    IsNotBlank(rootdata.cbcDocumentCurrencyCode) && !string.Equals(rootdata.cbcDocumentCurrencyCode, "AED", StringComparison.OrdinalIgnoreCase) ?
                        new XElement(cbc + "TaxCurrencyCode", "AED") : null,
                    CreateTagIfNotBlank(cbc, "AccountingCost", rootdata.cbcAccountingCost),
                    CreateTagIfNotBlank(cbc, "BuyerReference", rootdata.cbcBuyerReference),
                    CreateInvoicePeriod(rootdata, cac, cbc),
                    CreateInvoiceOrderReference(rootdata, cac, cbc),
                    CreateInvoiceBillingReferences(rootdata, cac, cbc),
                    CreateInvoiceDocumentReferences(rootdata, cac, cbc),
                    CreateInvoiceAdditionalDocumentReferenceClass(rootdata, cac, cbc),
                    CreateInvoiceAdditionalDocumentReferenceCurrencyVat(rootdata, cac, cbc),
                    await CreateInvoiceAdditionalSupportingDocuments(externaldocuments, cac, cbc),
                    CreateInvoiceProjectReference(rootdata, cac, cbc),
                    CreateInvoiceSupplierParty(rootdata, cac, cbc),
                    CreateInvoiceCustomerParty(rootdata, cac, cbc),
                    CreateInvoicePayeeParty(rootdata, cac, cbc),
                    CreateInvoiceBuyerCustomerParty(rootdata, cac, cbc),
                    CreateInvoiceSellerSupplierParty(rootdata, cac, cbc),
                    //CreateInvoiceTaxRepresentativeParty(rootdata, cac, cbc),
                    //IsNotBlank(rootdata.cbcSellerCompanyID) ? CreateInvoiceTaxRepresentativeParty(rootdata, cac, cbc) : null,
                    CreateInvoiceTaxRepresentativeParty(rootdata, cac, cbc),
                    CreateInvoiceDelivery(rootdata, cac, cbc),
                    CreateInvoicePaymentElements(rootdata, cac, cbc),
                    await CreateInvoiceAllowanceCharges(rootdata, allowanceCharges, cac, cbc),
                    CreateInvoicePricingExchangeRate(rootdata, cac, cbc),
                    await CreateInvoiceTaxTotal(rootdata, taxTotal, lineItems, cac, cbc),
                    await CreateInvoiceTaxTotalCurrencyExchange(rootdata, cac, cbc),
                    await CreateInvoiceLegalMonetaryTotal(rootdata, cac, cbc),
                    await CreateInvoiceLines(rootdata, lineItems, allowanceCharges, ns, cac, cbc)
                );

                string outputDirectory = Path.GetDirectoryName(outputFilePath);
                if (IsNotBlank(outputDirectory)) Directory.CreateDirectory(outputDirectory);
                invoice.Save(outputFilePath);
                return outputFilePath;
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Error occurred while generating Invoice XML for InvoiceNumber={InvoiceNumber}, CountryCode={CountryCode}", rootdata?.eInvoiceNumber, CountryCode);
                return null;
            }
        }

    }
}
