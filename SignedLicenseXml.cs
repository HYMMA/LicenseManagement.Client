using System.Xml;
using System.Xml.Linq;
using LicenseManagement.Client.Models;

namespace LicenseManagement.Client;

/// <summary>
/// Reads the answer of <c>GET /api/license</c>. The server always signs it, so it is an XML document (XML-DSig), not JSON.
/// </summary>
internal static class SignedLicenseXml
{
    /// <exception cref="FormatException">The text is not a license document.</exception>
    public static License Parse(string xml)
    {
        XElement root;
        try
        {
            using var reader = XmlReader.Create(new StringReader(xml), new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
            root = XDocument.Load(reader).Root!;
        }
        catch (XmlException e)
        {
            throw new FormatException("The response is not a license document.", e);
        }

        if (root.Name.LocalName != "License" || Text(root, "Id") is not { } id)
            throw new FormatException("The response is not a license document.");

        return new License
        {
            Id = id,
            TrialEndDate = Date(root, "TrialEndDate") ?? default,
            Expires = Date(root, "Expires") ?? default,
            Receipt = Child(root, "Receipt") is { } receipt
                ? new Receipt
                {
                    Id = Text(receipt, "Id") ?? string.Empty,
                    Code = Text(receipt, "Code") ?? string.Empty,
                    Qty = Text(receipt, "Qty") is { } qty ? XmlConvert.ToInt32(qty) : 0,
                    Product = ProductOf(receipt),
                    BuyerEmail = Text(receipt, "BuyerEmail") ?? string.Empty,
                    Expires = Date(receipt, "Expires"),
                }
                : null,
            Product = ProductOf(root),
            Computer = Child(root, "Computer") is { } computer
                ? new Computer
                {
                    Id = Text(computer, "Id") ?? string.Empty,
                    MacAddress = Text(computer, "MacAddress") ?? string.Empty,
                    Name = Text(computer, "Name"),
                }
                : null,
            Metadata = MetadataOf(root),
            SignedXml = xml,
        };
    }

    private static Product? ProductOf(XElement parent) =>
        Child(parent, "Product") is { } product
            ? new Product
            {
                Id = Text(product, "Id") ?? string.Empty,
                Name = Text(product, "Name") ?? string.Empty,
                Features = Child(product, "Features")?.Elements().Select(e => e.Value).ToList(),
                Vendor = Child(product, "Vendor") is { } vendor ? new Vendor { Id = Text(vendor, "Id") ?? string.Empty, Name = Text(vendor, "Name") } : null,
            }
            : null;

    private static Dictionary<string, string>? MetadataOf(XElement root)
    {
        if (Child(root, "Metadata") is not { } metadata)
            return null;
        var entries = new Dictionary<string, string>();
        foreach (var entry in metadata.Elements())
            if ((string?)entry.Attribute("Key") is { } key)
                entries[key] = (string?)entry.Attribute("Value") ?? string.Empty;
        return entries;
    }

    // The element itself, never a nested one: the product, the computer and the receipt have an Id too. xsi:nil reads as absent.
    private static XElement? Child(XElement parent, string name) =>
        parent.Elements().FirstOrDefault(e => e.Name.LocalName == name
            && (string?)e.Attribute(XName.Get("nil", "http://www.w3.org/2001/XMLSchema-instance")) != "true");

    private static string? Text(XElement parent, string name) =>
        Child(parent, name)?.Value.Trim() is { Length: > 0 } text ? text : null;

    // The server writes UTC, with or without the Z.
    private static DateTime? Date(XElement parent, string name) =>
        Text(parent, name) is { } text ? XmlConvert.ToDateTime(text, XmlDateTimeSerializationMode.Utc) : null;
}
