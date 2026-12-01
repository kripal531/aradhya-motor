using System.Text;
using System.Xml;
using AradhyaMotor.Api.Dtos;
using AradhyaMotor.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AradhyaMotor.Api.Controllers;

[ApiController]
[Route("api/vehicles")]
public class VehiclesController(IVehicleService vehicles) : ControllerBase
{
    /// <summary>Public inventory: Available (and Reserved if enabled). Never Draft, archived or deleted.</summary>
    [HttpGet]
    public Task<PagedResult<VehicleSummaryDto>> Search([FromQuery] PublicVehicleQuery filter, CancellationToken ct)
        => vehicles.SearchPublicAsync(filter, ct);

    [HttpGet("featured")]
    public Task<IReadOnlyList<VehicleSummaryDto>> Featured([FromQuery] int limit = 6, CancellationToken ct = default)
        => vehicles.GetFeaturedAsync(limit, ct);

    [HttpGet("filters")]
    public Task<VehicleFilterOptionsDto> Filters(CancellationToken ct) => vehicles.GetFilterOptionsAsync(ct);

    [HttpGet("{idOrSlug}")]
    public Task<VehicleDetailDto> Get(string idOrSlug, CancellationToken ct) => vehicles.GetPublicAsync(idOrSlug, ct);
}

[ApiController]
[Route("api/business-settings")]
public class BusinessSettingsController(ISettingsService settings) : ControllerBase
{
    [HttpGet]
    [ResponseCache(Duration = 60)]
    public Task<PublicSettingsDto> Get(CancellationToken ct) => settings.GetPublicAsync(ct);
}

[ApiController]
[Route("api/enquiries")]
public class EnquiriesController(IEnquiryService enquiries) : ControllerBase
{
    [HttpPost]
    [EnableRateLimiting("enquiry")]
    public async Task<IActionResult> Create([FromBody] EnquiryCreateRequest req, CancellationToken ct)
    {
        await enquiries.CreateAsync(req, ct);
        // Same response for honeypot hits so bots learn nothing.
        return StatusCode(StatusCodes.Status201Created, new { message = "Thank you! We will contact you soon." });
    }
}

[ApiController]
public class SeoController(IVehicleService vehicles, IConfiguration config) : ControllerBase
{
    [HttpGet("/sitemap.xml")]
    [ResponseCache(Duration = 3600)]
    public async Task<IActionResult> Sitemap(CancellationToken ct)
    {
        var configured = config["Site:PublicBaseUrl"];
        var baseUrl = (string.IsNullOrWhiteSpace(configured) ? $"{Request.Scheme}://{Request.Host}" : configured).TrimEnd('/');
        var sb = new StringBuilder();
        using (var w = XmlWriter.Create(sb, new XmlWriterSettings { Indent = true, Encoding = Encoding.UTF8 }))
        {
            w.WriteStartDocument();
            w.WriteStartElement("urlset", "http://www.sitemaps.org/schemas/sitemap/0.9");
            void Url(string path, DateTime? mod = null)
            {
                w.WriteStartElement("url");
                w.WriteElementString("loc", baseUrl + path);
                if (mod.HasValue) w.WriteElementString("lastmod", mod.Value.ToString("yyyy-MM-dd"));
                w.WriteEndElement();
            }
            foreach (var p in new[] { "/", "/vehicles", "/about", "/contact", "/privacy", "/terms" }) Url(p);
            foreach (var (slug, updated) in await vehicles.GetSitemapEntriesAsync(ct)) Url($"/vehicles/{slug}", updated);
            w.WriteEndElement();
            w.WriteEndDocument();
        }
        return Content(sb.ToString().Replace("encoding=\"utf-16\"", "encoding=\"utf-8\""), "application/xml", Encoding.UTF8);
    }
}

