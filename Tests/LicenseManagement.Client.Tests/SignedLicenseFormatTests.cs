using System.Net;
using System.Text;
using LicenseManagement.Client.Exceptions;
using Microsoft.Extensions.Options;

namespace LicenseManagement.Client.Tests;

/// <summary>GetSignedLicenseAsync: the license file as it was signed, in the format the software reads.</summary>
public class SignedLicenseFormatTests
{
    private const string Jws = "eyJhbGciOiJSUzI1NiJ9.eyJJZCI6IkxJQ18xIn0.c2ln-_";
    private const string Xml = "<License><Id>LIC_1</Id></License>";

    private sealed class Stub(HttpResponseMessage answer) : HttpMessageHandler
    {
        public Uri? Asked { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Asked = request.RequestUri;
            answer.RequestMessage = request;
            return Task.FromResult(answer);
        }
    }

    private static (LicenseManagementClient Client, Stub Server) Answering(string body, HttpStatusCode status = HttpStatusCode.OK)
    {
        var server = new Stub(new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "text/plain") });
        return (new(new HttpClient(server), Options.Create(new LicenseManagementClientOptions { BaseUrl = "https://example.test/api", ApiKey = "k" })), server);
    }

    [Theory]
    [InlineData(SignedLicenseFormat.Xml, "xml", Xml)]
    [InlineData(SignedLicenseFormat.Jws, "jws", Jws)]
    [InlineData(SignedLicenseFormat.Es256, "es256", Jws)]
    [InlineData(SignedLicenseFormat.EdDsa, "eddsa", Jws)]
    public async Task Asks_for_the_format_and_returns_the_file_unchanged(SignedLicenseFormat format, string name, string file)
    {
        var (client, server) = Answering(file);

        Assert.Equal(file, await client.GetSignedLicenseAsync("PRD_1", "PC_1", format));
        // No validDays: the server's default applies.
        Assert.Equal($"https://example.test/api/license?product=PRD_1&computer=PC_1&format={name}", server.Asked!.ToString());
    }

    [Fact]
    public async Task Asks_for_the_days_given()
    {
        var (client, server) = Answering(Jws);

        await client.GetSignedLicenseAsync("PRD_1", "PC_1", SignedLicenseFormat.Jws, validDays: 5);

        Assert.EndsWith("&format=jws&validDays=5", server.Asked!.Query);
    }

    /// <summary>A server that does not know the format answers with XML: never handed on as a JWS, nor the reverse.</summary>
    [Theory]
    [InlineData(SignedLicenseFormat.Jws, Xml)]
    [InlineData(SignedLicenseFormat.Jws, "")]
    [InlineData(SignedLicenseFormat.Jws, "a.b")]
    [InlineData(SignedLicenseFormat.Jws, "a..c")]
    [InlineData(SignedLicenseFormat.Jws, "\"a.b.c\"")]
    [InlineData(SignedLicenseFormat.Es256, "<a.b.c>")]
    [InlineData(SignedLicenseFormat.Xml, Jws)]
    [InlineData(SignedLicenseFormat.Xml, "<html></html>")]
    [InlineData(SignedLicenseFormat.Xml, "")]
    public async Task Another_answer_is_refused(SignedLicenseFormat format, string body) =>
        await Assert.ThrowsAsync<LicenseManagementException>(() => Answering(body).Client.GetSignedLicenseAsync("PRD_1", "PC_1", format));

    [Fact]
    public async Task A_server_error_is_thrown_with_its_status()
    {
        var e = await Assert.ThrowsAsync<LicenseManagementException>(() =>
            Answering("", HttpStatusCode.NotFound).Client.GetSignedLicenseAsync("PRD_1", "PC_1", SignedLicenseFormat.Jws));

        Assert.Equal(HttpStatusCode.NotFound, e.StatusCode);
    }

    [Fact]
    public async Task A_format_or_a_number_of_days_that_cannot_be_is_refused_before_asking()
    {
        var (client, server) = Answering(Jws);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.GetSignedLicenseAsync("PRD_1", "PC_1", (SignedLicenseFormat)9));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.GetSignedLicenseAsync("PRD_1", "PC_1", SignedLicenseFormat.Jws, validDays: 0));
        Assert.Null(server.Asked);
    }
}
