using MYSPeppol.Models;
using System.Globalization;
using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace MYSPeppol.XMLGenerate
{
    /// <summary>
    /// Builds the Peppol PINT-MY (UBL 2.1) XML of an invoice LHDN has validated, following the samples in
    /// pint-my-resources (trn-invoice/example) and the LHDN / PINT-MY code mapping.
    /// </summary>
    public class PintMyXmlGenerator
    {
        private static readonly XNamespace Cac = "urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2";
        private static readonly XNamespace Cbc = "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2";
        private static readonly XNamespace InvoiceNs = "urn:oasis:names:specification:ubl:schema:xsd:Invoice-2";
        private static readonly XNamespace CreditNoteNs = "urn:oasis:names:specification:ubl:schema:xsd:CreditNote-2";
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        private const string Myr = "MYR";

        /// <summary>File name of the XML, e.g. INV_20260207_005_23.xml.</summary>
        public string GetFileName(Invoice invoice)
        {
            var invalid = Path.GetInvalidFileNameChars();
            string number = invoice.eInvoiceNumber ?? "Invoice";
            return new string(number.Select(c => invalid.Contains(c) || char.IsWhiteSpace(c) ? '_' : c).ToArray()) + "_" + invoice.Id + ".xml";
        }

        /// <summary>Builds the XML and writes it (UTF-8) to the folder. Returns the file path.</summary>
        public async Task<string> WriteXml(Invoice invoice, List<InvoiceLineItem> lines, List<InvoiceAllowanceCharge> allowanceCharges,
                                           string folder, CancellationToken cancellationToken)
        {
            var document = Build(invoice, lines, allowanceCharges);
            Directory.CreateDirectory(folder);
            string path = Path.Combine(folder, GetFileName(invoice));

            var settings = new XmlWriterSettings { Encoding = new UTF8Encoding(false), Indent = true, Async = true };
            await using (var stream = File.Create(path + ".tmp"))
            await using (var writer = XmlWriter.Create(stream, settings))
            {
                await document.SaveAsync(writer, cancellationToken);
            }
            File.Move(path + ".tmp", path, true);
            return path;
        }

        public XDocument Build(Invoice invoice, List<InvoiceLineItem> lines, List<InvoiceAllowanceCharge> allowanceCharges)
        {
            if (lines == null || lines.Count == 0)
                throw new InvalidOperationException("The invoice has no line items");
            if (string.IsNullOrWhiteSpace(invoice.IRBMUniqueIdentifierNumber))
                throw new InvalidOperationException("The invoice has no LHDN UUID (IRBMUniqueIdentifierNumber)");
            if (!invoice.eInvoiceDateTime.HasValue)
                throw new InvalidOperationException("The invoice has no issue date (eInvoiceDateTime)");

            var (isCreditNote, typeCode, selfBilled) = DocumentType(invoice.cbcInvoiceTypeCode);
            string cur = (invoice.cbcDocumentCurrencyCode ?? Myr).Trim().ToUpperInvariant();
            decimal? exchangeRate = Num(invoice.cbcCurrencyExchangeRate);
            bool foreign = cur != Myr;
            var docAc = (allowanceCharges ?? new()).Where(a => a.InvoiceItemLineId == 0).ToList();

            // Lines: tax category per line, document tax breakdown grouped by category and rate
            var calc = lines.Select(l => new
            {
                Line = l,
                Qty = Num(l.cbcBaseQuantity) ?? 1,
                Price = Num(l.cbcPrice) ?? 0,
                Net = Num(l.cbcInvoiceLineNetAmount) ?? Num(l.cbcSubtotal) ?? (Num(l.cbcBaseQuantity) ?? 1) * (Num(l.cbcPrice) ?? 0),
                Tax = Num(l.cbcTaxAmount) ?? 0,
                Rate = Num(l.cbcTaxRate),
                Cat = TaxCategory(l.cbcTaxType)
            }).ToList();

            var breakdown = calc.GroupBy(c => (c.Cat.Id, Rate: c.Cat.HasPercent ? c.Rate : null))
                .Select(g => new
                {
                    g.First().Cat,
                    g.Key.Rate,
                    Taxable = g.Sum(c => c.Net) + docAc.Where(a => TaxCategory(a.TaxCategory ?? g.First().Line.cbcTaxType).Id == g.Key.Id)
                                                       .Sum(a => (a.ChargeIndicator ? 1 : -1) * (Num(a.Amount) ?? 0)),
                    Tax = g.Sum(c => c.Tax),
                    Reason = g.Select(c => c.Line.cbcTaxExemptionDetails).FirstOrDefault(r => !string.IsNullOrWhiteSpace(r))
                }).ToList();

            // Totals: the stored (LHDN validated) amounts, computed when not stored
            decimal allowances = docAc.Where(a => !a.ChargeIndicator).Sum(a => Num(a.Amount) ?? 0);
            decimal charges = docAc.Where(a => a.ChargeIndicator).Sum(a => Num(a.Amount) ?? 0);
            decimal taxTotal = breakdown.Sum(b => b.Tax);
            decimal prepaid = Num(invoice.PrePaidAmount) ?? 0;
            decimal rounding = Num(invoice.PayableRoundingAmount) ?? 0;
            decimal lineExt = Num(invoice.cbcLineExtensionAmount) ?? calc.Sum(c => c.Net);
            decimal taxExcl = Num(invoice.cbcTaxExclusiveAmount) ?? lineExt - allowances + charges;
            decimal taxIncl = Num(invoice.cbcTaxInclusiveAmount) ?? taxExcl + taxTotal;
            decimal payable = Num(invoice.cbcPayableAmount) ?? taxIncl - prepaid + rounding;

            XNamespace ns = isCreditNote ? CreditNoteNs : InvoiceNs;
            var root = new XElement(ns + (isCreditNote ? "CreditNote" : "Invoice"),
                new XAttribute(XNamespace.Xmlns + "ubl", ns.NamespaceName),
                new XAttribute(XNamespace.Xmlns + "cac", Cac.NamespaceName),
                new XAttribute(XNamespace.Xmlns + "cbc", Cbc.NamespaceName),
                E("CustomizationID", selfBilled ? "urn:peppol:pint:selfbilling-1@my-1" : "urn:peppol:pint:billing-1@my-1"),
                E("ProfileID", selfBilled ? "urn:peppol:bis:selfbilling" : "urn:peppol:bis:billing"),
                E("ID", invoice.eInvoiceNumber ?? throw new InvalidOperationException("The invoice has no e-invoice number")),
                E("IssueDate", invoice.eInvoiceDateTime.Value.ToString("yyyy-MM-dd", Inv)),
                E("IssueTime", invoice.eInvoiceDateTime.Value.ToString("HH:mm:ss", Inv)),
                E(isCreditNote ? "CreditNoteTypeCode" : "InvoiceTypeCode", typeCode),
                E("DocumentCurrencyCode", cur),
                foreign ? E("TaxCurrencyCode", Myr) : null);

            // Original document of a credit / debit / refund note (every LHDN type except 01 and 11)
            if (TwoDigit(invoice.cbcInvoiceTypeCode) is not (null or "01" or "11") && Has(invoice.SourceInvoıceNumber))
                root.Add(new XElement(Cac + "BillingReference", new XElement(Cac + "InvoiceDocumentReference", E("ID", invoice.SourceInvoıceNumber))));

            // LHDN validation result (DocumentTypeCode 938)
            root.Add(new XElement(Cac + "AdditionalDocumentReference",
                E("ID", invoice.IRBMUniqueIdentifierNumber),
                E("DocumentTypeCode", "938"),
                Opt("URI", invoice.ValidationLink) is XElement uri ? new XElement(Cac + "Attachment", new XElement(Cac + "ExternalReference", uri)) : null,
                invoice.cbcIRBMValidationDate.HasValue
                    ? new XElement(Cac + "ResultOfVerification",
                        E("ValidationDate", invoice.cbcIRBMValidationDate.Value.ToString("yyyy-MM-dd", Inv)),
                        E("ValidationTime", invoice.cbcIRBMValidationDate.Value.ToString("HH:mm:ss", Inv)))
                    : null));

            // Supplier
            string? sellerReg = Registration(invoice.cbcSCategory, invoice.cbcSBRNNumber, invoice.cbcSNRIC);
            string? sellerId = Has(sellerReg) ? sellerReg : invoice.cbcSellerVATID;
            root.Add(new XElement(Cac + "AccountingSupplierParty", new XElement(Cac + "Party",
                PeppolId(sellerId),
                Has(invoice.cbcMSICCode)
                    ? new XElement(Cbc + "IndustryClassificationCode",
                        Has(invoice.cbcBusinessActivityDesc) ? new XAttribute("name", invoice.cbcBusinessActivityDesc!) : null, invoice.cbcMSICCode)
                    : null,
                PartyIdentification(sellerId),
                new XElement(Cac + "PartyName", E("Name", invoice.cbcSellerName)),
                Address(invoice.cbcSStreetName, invoice.cbcSAdditionalStreetName1, invoice.cbcSAdditionalStreetName2, invoice.cbcSCityName,
                        invoice.cbcSPostalZone, invoice.cbcSCountrySubentity, invoice.cbcSCountryIdentificationCode),
                Has(invoice.cbcSellerVATID) ? TaxScheme(invoice.cbcSellerVATID!, "GST") : null,
                Has(invoice.cbcSellerSSTRegistrationNumber) ? TaxScheme(invoice.cbcSellerSSTRegistrationNumber!, "VAT") : null,
                Has(invoice.cbcSellerTourismTaxRegistrationNumber) ? TaxScheme(invoice.cbcSellerTourismTaxRegistrationNumber!, "AAL") : null,
                new XElement(Cac + "PartyLegalEntity", E("RegistrationName", invoice.cbcSellerName), Opt("CompanyID", sellerReg)),
                Contact(invoice.cbcSellerTelephone, invoice.cbcSellerElectronicMail))));

            // Buyer: one PartyTaxScheme only, the SST number if registered (TIN then as identifier), else the TIN
            string? buyerReg = Registration(invoice.cbcBCategory, invoice.cbcBBRNNumber, invoice.cbcBNRIC);
            string? buyerId = Has(buyerReg) ? buyerReg : invoice.cbcBuyerVATID;
            bool buyerSst = Has(invoice.cbcBSSTRegistrationNumber);
            root.Add(new XElement(Cac + "AccountingCustomerParty", new XElement(Cac + "Party",
                PeppolId(buyerId),
                PartyIdentification(buyerId),
                buyerSst && Has(invoice.cbcBuyerVATID)
                    ? new XElement(Cac + "PartyIdentification", new XElement(Cbc + "ID", new XAttribute("schemeName", "TIN"), invoice.cbcBuyerVATID)) : null,
                new XElement(Cac + "PartyName", E("Name", invoice.cbcBuyerName)),
                Address(invoice.cbcBStreetName, invoice.cbcBAdditionalStreetName1, invoice.cbcBAdditionalStreetName2, invoice.cbcBCityName,
                        invoice.cbcBPostalZone, invoice.cbcBCountrySubentity, invoice.cbcBCountryIdentificationCode),
                buyerSst ? TaxScheme(invoice.cbcBSSTRegistrationNumber!, "VAT") : Has(invoice.cbcBuyerVATID) ? TaxScheme(invoice.cbcBuyerVATID!, "GST") : null,
                new XElement(Cac + "PartyLegalEntity", E("RegistrationName", invoice.cbcBuyerName), Opt("CompanyID", buyerReg)),
                Contact(invoice.cbcBuyerTelephone, invoice.cbcBuyerElectronicMail))));

            // Payment
            var means = PaymentMeans(invoice.PaymentMode);
            if (means.HasValue)
                root.Add(new XElement(Cac + "PaymentMeans",
                    new XElement(Cbc + "PaymentMeansCode", new XAttribute("name", means.Value.Name), means.Value.Code),
                    Has(invoice.cbcSupplierBankAccountNumber)
                        ? new XElement(Cac + "PayeeFinancialAccount", E("ID", invoice.cbcSupplierBankAccountNumber)) : null));
            if (Has(invoice.cacPaymentTerms))
                root.Add(new XElement(Cac + "PaymentTerms", E("Note", invoice.cacPaymentTerms)));
            if (!isCreditNote && prepaid > 0)
                root.Add(new XElement(Cac + "PrepaidPayment",
                    Amount("PaidAmount", prepaid, cur),
                    Opt("ReceivedDate", invoice.cbcPaidDate?.ToString("yyyy-MM-dd", Inv)),
                    Opt("PaidTime", invoice.cbcPaidTime)));

            // Exchange rate: before AllowanceCharge in a credit note, after it in an invoice (UBL 2.1 order)
            XElement? exchange = foreign && exchangeRate > 0
                ? new XElement(Cac + "TaxExchangeRate", E("SourceCurrencyCode", cur), E("TargetCurrencyCode", Myr),
                               E("CalculationRate", exchangeRate.Value.ToString("0.######", Inv)))
                : null;
            if (isCreditNote) root.Add(exchange);
            foreach (var a in docAc)
            {
                var cat = TaxCategory(a.TaxCategory ?? lines[0].cbcTaxType);
                root.Add(new XElement(Cac + "AllowanceCharge",
                    E("ChargeIndicator", a.ChargeIndicator ? "true" : "false"),
                    Opt("AllowanceChargeReasonCode", a.AllowanceChargeReasonCode),
                    E("AllowanceChargeReason", Has(a.AllowanceChargeReason) ? a.AllowanceChargeReason : a.ChargeIndicator ? "Charge" : "Discount"),
                    Amount("Amount", Num(a.Amount) ?? 0, cur),
                    TaxCategoryElement("TaxCategory", cat, calc.FirstOrDefault(c => c.Cat.Id == cat.Id)?.Rate, null)));
            }
            if (!isCreditNote) root.Add(exchange);

            // Tax and totals (a foreign currency document also has the tax total in MYR)
            root.Add(new XElement(Cac + "TaxTotal", Amount("TaxAmount", taxTotal, cur),
                breakdown.Select(b => new XElement(Cac + "TaxSubtotal",
                    Amount("TaxableAmount", b.Taxable, cur),
                    Amount("TaxAmount", b.Tax, cur),
                    TaxCategoryElement("TaxCategory", b.Cat, b.Rate, b.Reason)))));
            if (foreign && exchangeRate > 0)
                root.Add(new XElement(Cac + "TaxTotal", Amount("TaxAmount", taxTotal * exchangeRate.Value, Myr)));

            root.Add(new XElement(Cac + "LegalMonetaryTotal",
                Amount("LineExtensionAmount", lineExt, cur),
                Amount("TaxExclusiveAmount", taxExcl, cur),
                Amount("TaxInclusiveAmount", taxIncl, cur),
                docAc.Any(a => !a.ChargeIndicator) ? Amount("AllowanceTotalAmount", allowances, cur) : null,
                docAc.Any(a => a.ChargeIndicator) ? Amount("ChargeTotalAmount", charges, cur) : null,
                prepaid != 0 ? Amount("PrepaidAmount", prepaid, cur) : null,
                rounding != 0 ? Amount("PayableRoundingAmount", rounding, cur) : null,
                Amount("PayableAmount", payable, cur)));

            // Lines
            int index = 0;
            foreach (var c in calc)
            {
                var l = c.Line;
                string unit = Has(l.cbcMeasure) ? l.cbcMeasure!.Trim() : "C62";
                root.Add(new XElement(Cac + (isCreditNote ? "CreditNoteLine" : "InvoiceLine"),
                    E("ID", (++index).ToString(Inv)),
                    new XElement(Cbc + (isCreditNote ? "CreditedQuantity" : "InvoicedQuantity"), new XAttribute("unitCode", unit), c.Qty.ToString("0.######", Inv)),
                    Amount("LineExtensionAmount", c.Net, cur),
                    new XElement(Cac + "TaxTotal", Amount("TaxAmount", c.Tax, cur),
                        new XElement(Cac + "TaxSubtotal",
                            Amount("TaxableAmount", c.Net, cur),
                            Amount("TaxAmount", c.Tax, cur),
                            c.Cat.Id == "TTX" ? new XElement(Cbc + "BaseUnitMeasure", new XAttribute("unitCode", unit), c.Qty.ToString("0.######", Inv)) : null,
                            c.Cat.Id == "TTX" && c.Rate.HasValue ? Amount("PerUnitAmount", c.Rate.Value, cur) : null,
                            TaxCategoryElement("TaxCategory", c.Cat, c.Rate, l.cbcTaxExemptionDetails))),
                    new XElement(Cac + "Item",
                        Opt("Description", l.cbcDescription),
                        E("Name", Has(l.cbcDescription) ? l.cbcDescription : Has(l.ProductId) ? l.ProductId : "Item " + index),
                        Has(l.ProductId) ? new XElement(Cac + "SellersItemIdentification", E("ID", l.ProductId)) : null,
                        Has(l.cbcIDItemCountryOfOrigin) ? new XElement(Cac + "OriginCountry", E("IdentificationCode", Country(l.cbcIDItemCountryOfOrigin))) : null,
                        (l.cbcItemClassificationCode ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                            .Select(code => new XElement(Cac + "CommodityClassification",
                                new XElement(Cbc + "ItemClassificationCode",
                                    new XAttribute("listID", l.cbcItemClassificationClass?.Trim().ToUpperInvariant() == "PTC" ? "HS" : "CG"), code))),
                        TaxCategoryElement("ClassifiedTaxCategory", c.Cat, c.Rate, l.cbcTaxExemptionDetails)),
                    new XElement(Cac + "Price", new XElement(Cbc + "PriceAmount", new XAttribute("currencyID", cur), c.Price.ToString("0.00####", Inv))),
                    Num(l.cbcSubtotal).HasValue ? new XElement(Cac + "ItemPriceExtension", Amount("Amount", Num(l.cbcSubtotal)!.Value, cur)) : null));
            }

            return new XDocument(new XDeclaration("1.0", "UTF-8", null), root);
        }

        #region LHDN -> PINT-MY codes

        private static string? TwoDigit(string? code) =>
            string.IsNullOrWhiteSpace(code) ? null : code.Trim().Length == 1 && char.IsDigit(code.Trim()[0]) ? "0" + code.Trim() : code.Trim();

        /// <summary>01 380, 02 381 (credit note), 03 383, 04 381 (credit note), 11 389, 12 261 (credit note), 13 389, 14 261 (credit note).</summary>
        private static (bool IsCreditNote, string TypeCode, bool SelfBilled) DocumentType(string? lhdn) => TwoDigit(lhdn) switch
        {
            "01" or null => (false, "380", false),
            "02" or "04" => (true, "381", false),
            "03" => (false, "383", false),
            "11" or "13" => (false, "389", true),
            "12" or "14" => (true, "261", true),
            var other => throw new NotSupportedException($"Unknown LHDN e-invoice type code '{other}'")
        };

        private sealed record TaxCat(string Id, string Scheme)
        {
            public bool HasPercent => Id != "O" && Id != "TTX";
        }

        /// <summary>01 SA, 02 SE, 03 TTX (scheme AAL), 04 HVG, 05 LVG, 06 O, E E.</summary>
        private static TaxCat TaxCategory(string? lhdn) => TwoDigit(lhdn)?.ToUpperInvariant() switch
        {
            "01" => new("SA", "VAT"),
            "02" => new("SE", "VAT"),
            "03" => new("TTX", "AAL"),
            "04" => new("HVG", "VAT"),
            "05" => new("LVG", "VAT"),
            "06" or null => new("O", "VAT"),
            "E" => new("E", "VAT"),
            var other => throw new NotSupportedException($"Unknown LHDN tax type '{other}'")
        };

        private static (string Code, string Name)? PaymentMeans(string? lhdn) => TwoDigit(lhdn) switch
        {
            "01" => ("10", "Cash"),
            "02" => ("20", "Cheque"),
            "03" => ("30", "Bank Transfer"),
            "04" => ("54", "Credit Card"),
            "05" => ("55", "Debit Card"),
            "06" => ("68", "e-Wallet / Digital Wallet"),
            "07" => ("45", "Digital Bank"),
            "08" => ("ZZZ", "Others"),
            _ => null
        };

        private static readonly string[] States =
        {
            "Johor", "Kedah", "Kelantan", "Melaka", "Negeri Sembilan", "Pahang", "Pulau Pinang", "Perak", "Perlis", "Selangor",
            "Terengganu", "Sabah", "Sarawak", "Wilayah Persekutuan Kuala Lumpur", "Wilayah Persekutuan Labuan",
            "Wilayah Persekutuan Putrajaya", "Not Applicable"
        };

        /// <summary>LHDN state code 01-17 -> state name.</summary>
        private static string? State(string? code) =>
            int.TryParse(code, out int n) && n >= 1 && n <= States.Length ? States[n - 1] : code;

        /// <summary>ISO 3166 alpha-3 (LHDN) -> alpha-2 (PINT-MY).</summary>
        private static string Country(string? alpha3)
        {
            if (string.IsNullOrWhiteSpace(alpha3)) return "MY";
            alpha3 = alpha3.Trim().ToUpperInvariant();
            if (alpha3.Length == 2) return alpha3;
            if (alpha3 == "MYS") return "MY";
            foreach (var culture in CultureInfo.GetCultures(CultureTypes.SpecificCultures))
            {
                var region = new RegionInfo(culture.Name);
                if (region.ThreeLetterISORegionName == alpha3) return region.TwoLetterISORegionName;
            }
            return alpha3;
        }

        #endregion

        #region Element helpers

        private static bool Has(string? value) =>
            !string.IsNullOrWhiteSpace(value) && !value.Trim().Equals("NA", StringComparison.OrdinalIgnoreCase);

        /// <summary>BRN for category BRN, otherwise the NRIC / passport number.</summary>
        private static string? Registration(string? category, string? brn, string? nric)
        {
            bool isBrn = string.IsNullOrWhiteSpace(category) || category.Trim().Equals("BRN", StringComparison.OrdinalIgnoreCase);
            // Falls back to the stored value even when it is "NA" (LHDN's value for no registration number)
            return isBrn ? (Has(brn) ? brn : Has(nric) ? nric : brn) : (Has(nric) ? nric : Has(brn) ? brn : nric);
        }

        private static XElement E(string name, string? value) => new(Cbc + name, value ?? string.Empty);

        private static XElement? Opt(string name, string? value) => string.IsNullOrWhiteSpace(value) ? null : new XElement(Cbc + name, value.Trim());

        private static XElement Amount(string name, decimal value, string currency) =>
            new(Cbc + name, new XAttribute("currencyID", currency), Math.Round(value, 2, MidpointRounding.AwayFromZero).ToString("0.00", Inv));

        private static decimal? Num(string? value) => decimal.TryParse(value?.Trim(), NumberStyles.Number, Inv, out var d) ? d : null;

        /// <summary>Peppol participant (scheme 0230 = Malaysia): the registration number, as in the PINT-MY samples.</summary>
        private static XElement? PeppolId(string? id) =>
            Has(id) ? new XElement(Cbc + "EndpointID", new XAttribute("schemeID", "0230"), id) : null;

        private static XElement? PartyIdentification(string? id) =>
            Has(id) ? new XElement(Cac + "PartyIdentification", new XElement(Cbc + "ID", new XAttribute("schemeID", "0230"), id)) : null;

        private static XElement TaxScheme(string companyId, string scheme) =>
            new(Cac + "PartyTaxScheme", E("CompanyID", companyId), new XElement(Cac + "TaxScheme", E("ID", scheme)));

        private static XElement Address(string? street, string? additional1, string? additional2, string? city, string? postal, string? state, string? country) =>
            new(Cac + "PostalAddress",
                Opt("StreetName", street),
                Opt("AdditionalStreetName", additional1),
                Opt("CityName", city),
                Opt("PostalZone", postal),
                Opt("CountrySubentity", State(state)),
                Has(additional2) ? new XElement(Cac + "AddressLine", E("Line", additional2)) : null,
                new XElement(Cac + "Country", E("IdentificationCode", Country(country))));

        private static XElement? Contact(string? telephone, string? email) =>
            Has(telephone) || Has(email) ? new XElement(Cac + "Contact", Opt("Telephone", telephone), Opt("ElectronicMail", email)) : null;

        /// <summary>ID, Percent (not for O and TTX), exemption reason (E only), TaxScheme.</summary>
        private static XElement TaxCategoryElement(string name, TaxCat cat, decimal? rate, string? exemptionReason) =>
            new(Cac + name,
                E("ID", cat.Id),
                cat.HasPercent ? E("Percent", (rate ?? 0).ToString("0.##", Inv)) : null,
                cat.Id == "E" && Has(exemptionReason) ? E("TaxExemptionReason", exemptionReason) : null,
                new XElement(Cac + "TaxScheme", E("ID", cat.Scheme)));

        #endregion
    }
}
