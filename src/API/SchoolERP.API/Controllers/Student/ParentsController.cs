using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolERP.Application.Common.DTOs;
using SchoolERP.Application.Features.Student.Commands.Parent.BulkDeleteParent;
using SchoolERP.Application.Features.Student.Commands.Parent.BulkPatchParent;
using SchoolERP.Application.Features.Student.Commands.Parent.BulkUpdateParent;
using SchoolERP.Application.Features.Student.Commands.Parent.CreateParent;
using SchoolERP.Application.Features.Student.Commands.Parent.DeleteParent;
using SchoolERP.Application.Features.Student.Commands.Parent.PatchParent;
using SchoolERP.Application.Features.Student.Commands.Parent.RestoreParent;
using SchoolERP.Application.Features.Student.Commands.Parent.UpdateParent;
using SchoolERP.Application.Features.Student.DTOs;
using SchoolERP.Application.Features.Student.Queries.Parent.ExportParents;
using SchoolERP.Application.Features.Student.Queries.Parent.GetParentById;
using SchoolERP.Application.Features.Student.Queries.Parent.GetParents;
using SchoolERP.Application.Features.Student.Queries.Parent.GetParentsLight;

namespace SchoolERP.API.Controllers.Student;

[AllowAnonymous] // TODO: Replace with [Authorize] after manual testing
[Route("api/parents")]
public class ParentsController : BaseApiController
{
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] PagedRequest request, CancellationToken ct)
    {
        var result = await Mediator.Send(new GetParentsQuery(request), ct);
        return HandleResult(result);
    }

    [HttpGet("light")]
    public async Task<IActionResult> GetLight([FromQuery] GetParentsLightQuery query, CancellationToken ct)
    {
        var result = await Mediator.Send(query, ct);
        return HandleResult(result);
    }

    [HttpGet("export")]
    public async Task<IActionResult> Export([FromQuery] ExportParentsQuery query, CancellationToken ct)
    {
        var result = await Mediator.Send(query, ct);
        if (result.IsFailure)
            return HandleResult(result);

        return File(
            result.Value,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"parents-{DateTime.UtcNow:yyyyMMddHHmmss}.xlsx");
    }

    [HttpGet("{id:long}")]
    public async Task<IActionResult> GetById(long id, CancellationToken ct)
    {
        var result = await Mediator.Send(new GetParentByIdQuery(id), ct);
        return HandleResult(result);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateParentRequest request, CancellationToken ct)
    {
        var result = await Mediator.Send(new CreateParentCommand(request), ct);
        return HandleResult(result);
    }

    [HttpPut("{id:long}")]
    public async Task<IActionResult> Update(long id, [FromBody] UpdateParentRequest request, CancellationToken ct)
    {
        if (id != request.Id)
            return BadRequest(new { success = false, error = "Route id does not match request id." });

        var result = await Mediator.Send(new UpdateParentCommand(request), ct);
        return HandleResult(result);
    }

    [HttpPatch("{id:long}")]
    public async Task<IActionResult> Patch(long id, [FromBody] PatchParentRequest request, CancellationToken ct)
    {
        if (id != request.Id)
            return BadRequest(new { success = false, error = "Route id does not match request id." });

        var result = await Mediator.Send(new PatchParentCommand(request), ct);
        return HandleResult(result);
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id, CancellationToken ct)
    {
        var result = await Mediator.Send(new DeleteParentCommand(id), ct);
        return HandleResult(result);
    }

    [HttpPost("{id:long}/restore")]
    public async Task<IActionResult> Restore(long id, CancellationToken ct)
    {
        var result = await Mediator.Send(new RestoreParentCommand(id), ct);
        return HandleResult(result);
    }

    [HttpPut("bulk")]
    public async Task<IActionResult> BulkUpdate([FromBody] BulkUpdateParentRequest request, CancellationToken ct)
    {
        var result = await Mediator.Send(new BulkUpdateParentCommand(request), ct);
        return HandleResult(result);
    }

    [HttpPatch("bulk")]
    public async Task<IActionResult> BulkPatch([FromBody] BulkPatchParentRequest request, CancellationToken ct)
    {
        var result = await Mediator.Send(new BulkPatchParentCommand(request), ct);
        return HandleResult(result);
    }

    // If BulkDeleteParentCommand expects BulkDeleteParentRequest, uncomment below:
    //[HttpDelete("bulk")]
    //public async Task<IActionResult> BulkDelete([FromBody] BulkDeleteParentRequest request, CancellationToken ct)
    //{
    //    var result = await Mediator.Send(new BulkDeleteParentCommand(request), ct);
    //    return HandleResult(result);
    //}
}