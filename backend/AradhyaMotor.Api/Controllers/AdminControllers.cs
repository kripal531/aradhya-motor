using AradhyaMotor.Api.Data;
using AradhyaMotor.Api.Domain;
using AradhyaMotor.Api.Dtos;
using AradhyaMotor.Api.Infrastructure;
using AradhyaMotor.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace AradhyaMotor.Api.Controllers;

/// <summary>Every admin controller inherits server-side Admin-role authorization.</summary>
[ApiController]
[Authorize(Roles = Roles.Admin)]
public abstract class AdminControllerBase : ControllerBase
{
    protected int AdminId => User.GetAdminId() ?? throw new AppException(StatusCodes.Status401Unauthorized, "Not signed in.");
}

[Route("api/admin/auth")]
public class AdminAuthController(IAuthService auth) : AdminControllerBase
{
    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting("login")]
    public async Task<ActionResult<AdminMeDto>> Login([FromBody] LoginRequest req, CancellationToken ct)
    {
        var me = await auth.SignInAsync(HttpContext, req.UserName, req.Password, ct);
        if (me is null)
            return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Incorrect username or password.");
        return me;
    }

    [HttpPost("logout")]
    [AllowAnonymous]
    public async Task<IActionResult> Logout()
    {
        await auth.SignOutAsync(HttpContext);
        return NoContent();
    }

    [HttpGet("me")]
    public Task<AdminMeDto> Me(CancellationToken ct) => auth.GetMeAsync(AdminId, ct);

    [HttpPost("change-password")]
    [EnableRateLimiting("login")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest req, CancellationToken ct)
    {
        await auth.ChangePasswordAsync(HttpContext, AdminId, req, ct);
        return NoContent();
    }
}

[Route("api/admin/vehicles")]
public class AdminVehiclesController(IVehicleService vehicles) : AdminControllerBase
{
    [HttpGet]
    public Task<PagedResult<VehicleSummaryDto>> Search([FromQuery] AdminVehicleQuery filter, CancellationToken ct)
        => vehicles.SearchAdminAsync(filter, ct);

    [HttpGet("{id:int}")]
    public Task<AdminVehicleDto> Get(int id, CancellationToken ct) => vehicles.GetAdminAsync(id, ct);

    [HttpPost]
    public async Task<ActionResult<AdminVehicleDto>> Create([FromBody] VehicleUpsertRequest req, CancellationToken ct)
    {
        var v = await vehicles.CreateAsync(req, AdminId, ct);
        return CreatedAtAction(nameof(Get), new { id = v.Id }, v);
    }

    [HttpPut("{id:int}")]
    public Task<AdminVehicleDto> Update(int id, [FromBody] VehicleUpsertRequest req, CancellationToken ct)
        => vehicles.UpdateAsync(id, req, AdminId, ct);

    [HttpPatch("{id:int}/status")]
    public Task<AdminVehicleDto> ChangeStatus(int id, [FromBody] StatusChangeRequest req, CancellationToken ct)
        => vehicles.ChangeStatusAsync(id, req.Status!.Value, req.Notes, AdminId, ct);

    [HttpPatch("{id:int}/archive")]
    public Task<AdminVehicleDto> Archive(int id, CancellationToken ct) => vehicles.SetArchivedAsync(id, true, AdminId, ct);

    [HttpPatch("{id:int}/restore")]
    public Task<AdminVehicleDto> Restore(int id, CancellationToken ct) => vehicles.SetArchivedAsync(id, false, AdminId, ct);

    /// <summary>Soft delete: hidden everywhere, but the record, photos and history are kept.</summary>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await vehicles.SoftDeleteAsync(id, AdminId, ct);
        return NoContent();
    }

    [HttpGet("{id:int}/history")]
    public Task<IReadOnlyList<StatusHistoryDto>> History(int id, CancellationToken ct) => vehicles.GetHistoryAsync(id, ct);

    [HttpPost("{id:int}/images")]
    [RequestSizeLimit(110 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 110 * 1024 * 1024)]
    public Task<IReadOnlyList<ImageDto>> UploadImages(int id, CancellationToken ct)
        => vehicles.AddImagesAsync(id, Request.Form.Files, AdminId, ct);

    [HttpDelete("{id:int}/images/{imageId:int}")]
    public Task<IReadOnlyList<ImageDto>> DeleteImage(int id, int imageId, CancellationToken ct)
        => vehicles.DeleteImageAsync(id, imageId, AdminId, ct);

    [HttpPatch("{id:int}/images/reorder")]
    public Task<IReadOnlyList<ImageDto>> Reorder(int id, [FromBody] ReorderImagesRequest req, CancellationToken ct)
        => vehicles.ReorderImagesAsync(id, req.ImageIds, AdminId, ct);

    [HttpPatch("{id:int}/images/{imageId:int}/cover")]
    public Task<IReadOnlyList<ImageDto>> SetCover(int id, int imageId, CancellationToken ct)
        => vehicles.SetCoverAsync(id, imageId, AdminId, ct);
}

[Route("api/admin/enquiries")]
public class AdminEnquiriesController(IEnquiryService enquiries) : AdminControllerBase
{
    [HttpGet]
    public Task<PagedResult<EnquiryDto>> Search([FromQuery] EnquiryQuery filter, CancellationToken ct) => enquiries.SearchAsync(filter, ct);

    [HttpPatch("{id:int}")]
    public Task<EnquiryDto> Update(int id, [FromBody] EnquiryUpdateRequest req, CancellationToken ct)
        => enquiries.UpdateAsync(id, req, AdminId, ct);
}

[Route("api/admin/business-settings")]
public class AdminSettingsController(ISettingsService settings) : AdminControllerBase
{
    [HttpGet]
    public Task<BusinessSettings> Get(CancellationToken ct) => settings.GetEntityAsync(ct);

    [HttpPut]
    public Task<BusinessSettings> Update([FromBody] BusinessSettingsUpdateRequest req, CancellationToken ct)
        => settings.UpdateAsync(req, AdminId, ct);
}

[Route("api/admin")]
public class AdminDashboardController(IVehicleService vehicles, AppDbContext db) : AdminControllerBase
{
    [HttpGet("dashboard")]
    public async Task<DashboardDto> Dashboard(CancellationToken ct)
    {
        var counts = await vehicles.GetCountsAsync(ct);
        var recent = await vehicles.SearchAdminAsync(new AdminVehicleQuery { Sort = "updated", PageSize = 6, Scope = "all" }, ct);
        var activity = await ActivityQuery().Take(10).ToListAsync(ct);
        return new DashboardDto(counts, recent.Items, activity);
    }

    [HttpGet("activity")]
    public async Task<PagedResult<ActivityDto>> Activity([FromQuery] int page = 1, [FromQuery] int pageSize = 30, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var total = await db.ActivityLogs.CountAsync(ct);
        var items = await ActivityQuery().Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return new PagedResult<ActivityDto>(items, page, pageSize, total);
    }

    private IQueryable<ActivityDto> ActivityQuery() => db.ActivityLogs.AsNoTracking()
        .OrderByDescending(a => a.CreatedAt).ThenByDescending(a => a.Id)
        .Select(a => new ActivityDto(a.Id, a.AdminUser != null ? a.AdminUser.UserName : null, a.Action, a.EntityType, a.EntityId, a.Details, a.CreatedAt));
}

