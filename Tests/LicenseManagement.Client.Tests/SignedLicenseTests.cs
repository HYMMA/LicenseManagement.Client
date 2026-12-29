using System.Net;
using System.Text;
using LicenseManagement.Client.Exceptions;
using LicenseManagement.Client.Requests;
using Microsoft.Extensions.Options;

namespace LicenseManagement.Client.Tests;

/// <summary><c>GET /api/license</c> answers with a signed XML document, never JSON.</summary>
public class SignedLicenseTests
{
    // As the server serialises LicenseGetApiModel: several elements carry an Id, and the receipt code is redacted.
    private const string Document = """
        <License xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance">
          <Created>2026-12-01T00:00:00</Created>
          <Product><Id>PRD_1</Id><Features><string>nest</string></Features><Name>Nesting</Name><Vendor><Id>VDR_1</Id></Vendor></Product>
          <Id>LIC_1</Id>
          <Status>Valid</Status>
          <TrialEndDate>2026-12-08T10:00:00</TrialEndDate>
          <FirstPaidOn xsi:nil="true" />
          <Expires>2027-03-01T10:00:00Z</Expires>
          <Receipt><Id>RCP_1</Id><Code /><Qty>3</Qty><BuyerEmail>a@b.test</BuyerEmail><Expires>2027-12-01T00:00:00</Expires></Receipt>
          <Computer><Id>PC_1</Id><MacAddress>ABC</MacAddress><Name>DRAFT-07</Name></Computer>
          <Metadata><Entry Key="site" Value="Hobart" /></Metadata>
          <Signature xmlns="http://www.w3.org/2000/09/xmldsig#"><SignatureValue>x=</SignatureValue></Signature>
        </License>
        """;

    private sealed class Stub(Func<HttpRequestMessage, HttpResponseMessage> answer) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => Task.FromResult(answer(request));
    }

    private static LicenseManagementClient Client(Func<HttpRequestMessage, HttpResponseMessage> answer) =>
        new(new HttpClient(new Stub(answer)), Options.Create(new LicenseManagementClientOptions { BaseUrl = "https://example.test/api", ApiKey = "k" }));

    private static HttpResponseMessage Ok(string body, string type = "application/xml") =>
        new(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, type) };

    [Fact]
    public async Task GetLicense_reads_the_signed_document()
    {
        var license = await Client(_ => Ok(Document)).GetLicenseAsync("PRD_1", "PC_1");

        Assert.NotNull(license);
        Assert.Equal(("LIC_1", "PRD_1", "PC_1", "RCP_1"), (license!.Id, license.Product!.Id, license.Computer!.Id, license.Receipt!.Id));
        Assert.Equal(("DRAFT-07", 3, "VDR_1"), (license.Computer.Name, license.Receipt.Qty, license.Product.Vendor!.Id));
        Assert.Equal(["nest"], license.Product.Features!);
        Assert.Equal("Hobart", license.Metadata!["site"]);
        Assert.Equal(new DateTime(2026, 12, 8, 10, 0, 0, DateTimeKind.Utc), license.TrialEndDate);
        Assert.Equal(DateTimeKind.Utc, license.Expires.Kind);
        Assert.Equal(Document, license.SignedXml); // byte for byte: the signature covers it
    }

    [Fact]
    public async Task GetLicense_without_a_receipt_is_a_trial()
    {
        var license = await Client(_ => Ok("<License><Id>LIC_2</Id></License>")).GetLicenseAsync("PRD_1", "PC_1");

        Assert.True(license!.IsTrial);
    }

    [Fact]
    public async Task GetLicense_is_null_when_the_computer_has_none() =>
        Assert.Null(await Client(_ => new HttpResponseMessage(HttpStatusCode.NoContent)).GetLicenseAsync("PRD_1", "PC_1"));

    [Fact]
    public async Task CreateLicense_reads_the_document_it_is_sent_to()
    {
        var license = await Client(request =>
        {
            if (request.Method == HttpMethod.Get)
                return Ok(Document);
            var created = new HttpResponseMessage(HttpStatusCode.Created);
            created.Headers.Location = new Uri("https://example.test/api/license?product=PRD_1&computer=PC_1");
            return created;
        }).CreateLicenseAsync(new CreateLicenseRequest { Product = "PRD_1", Computer = "PC_1" });

        Assert.Equal("LIC_1", license.Id);
    }

    [Theory]
    [InlineData("<html><body><Id>1</Id></body></html>")]
    [InlineData("<html><p>Down<br></html>")]
    [InlineData("<!DOCTYPE x [<!ENTITY e \"y\">]><License><Id>&e;</Id></License>")]
    public async Task Another_document_is_refused(string body) =>
        await Assert.ThrowsAsync<LicenseManagementException>(() => Client(_ => Ok(body)).GetLicenseAsync("PRD_1", "PC_1"));

    [Fact]
    public async Task A_JSON_license_still_reads() =>
        Assert.Equal("LIC_3", (await Client(_ => Ok("{\"id\":\"LIC_3\"}", "application/json")).GetLicenseAsync("PRD_1", "PC_1"))!.Id);
}
