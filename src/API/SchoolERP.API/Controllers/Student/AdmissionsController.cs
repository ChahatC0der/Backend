using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolERP.Application.Features.Student.Commands.Admission.CancelAdmission;
using SchoolERP.Application.Features.Student.Commands.Admission.CollectAdmissionFee;
using SchoolERP.Application.Features.Student.Commands.Admission.CreateAdmission;
using SchoolERP.Application.Features.Student.Commands.Admission.DeleteAdmission;
using SchoolERP.Application.Features.Student.Commands.Admission.EnrollNow;
using SchoolERP.Application.Features.Student.Commands.Admission.PatchAdmission;
using SchoolERP.Application.Features.Student.Commands.Admission.RestoreAdmission;
using SchoolERP.Application.Features.Student.Commands.Admission.UpdateAdmission;
using SchoolERP.Application.Features.Student.Commands.Admission.WaiveAdmissionFee;
using SchoolERP.Application.Features.Student.DTOs;
using SchoolERP.Application.Features.Student.Queries.Admission.ExportAdmissions;
using SchoolERP.Application.Features.Student.Queries.Admission.GetAdmissionById;
using SchoolERP.Application.Features.Student.Queries.Admission.GetAdmissions;
using SchoolERP.Application.Features.Student.Queries.Admission.GetAdmissionsLight;

namespace SchoolERP.API.Controllers.Student;

[AllowAnonymous] // TODO: Replace with [Authorize] after manual testing
[Route("api/admissions")]
public class AdmissionsController : BaseApiController
{
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] GetAdmissionsQuery query, CancellationToken ct)
    {
        var result = await Mediator.Send(query, ct);
        return HandleResult(result);
    }

    [HttpGet("light")]
    public async Task<IActionResult> GetLight([FromQuery] GetAdmissionsLightQuery query, CancellationToken ct)
    {
        var result = await Mediator.Send(query, ct);
        return HandleResult(result);
    }

    [HttpGet("export")]
    public async Task<IActionResult> Export([FromQuery] ExportAdmissionsQuery query, CancellationToken ct)
    {
        var result = await Mediator.Send(query, ct);
        if (result.IsFailure)
            return HandleResult(result);

        // Match RegistrationsController Export if result.Value is a wrapper DTO instead of byte[]
        return File(
            result.Value,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"admissions-{DateTime.UtcNow:yyyyMMddHHmmss}.xlsx");
    }

    [HttpGet("{id:long}")]
    public async Task<IActionResult> GetById(long id, CancellationToken ct)
    {
        var result = await Mediator.Send(new GetAdmissionByIdQuery(id), ct);
        return HandleResult(result);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateAdmissionRequest request, CancellationToken ct)
    {
        var result = await Mediator.Send(new CreateAdmissionCommand(request), ct);
        return HandleResult(result);
    }

    [HttpPut("{id:long}")]
    public async Task<IActionResult> Update(long id, [FromBody] UpdateAdmissionRequest request, CancellationToken ct)
    {
        if (id != request.Id)
            return BadRequest(new { success = false, error = "Route id does not match request id." });

        var result = await Mediator.Send(new UpdateAdmissionCommand(request), ct);
        return HandleResult(result);
    }

    [HttpPatch("{id:long}")]
    public async Task<IActionResult> Patch(long id, [FromBody] PatchAdmissionRequest request, CancellationToken ct)
    {
        if (id != request.Id)
            return BadRequest(new { success = false, error = "Route id does not match request id." });

        var result = await Mediator.Send(new PatchAdmissionCommand(request), ct);
        return HandleResult(result);
    }

    [HttpPost("{id:long}/collect-fee")]
    public async Task<IActionResult> CollectFee(long id, [FromBody] CollectAdmissionFeeRequest request, CancellationToken ct)
    {
        if (id != request.Id)
            return BadRequest(new { success = false, error = "Route id does not match request id." });

        var result = await Mediator.Send(new CollectAdmissionFeeCommand(request), ct);
        return HandleResult(result);
    }

    [HttpPost("{id:long}/waive-fee")]
    public async Task<IActionResult> WaiveFee(long id, [FromBody] WaiveAdmissionFeeRequest request, CancellationToken ct)
    {
        if (id != request.Id)
            return BadRequest(new { success = false, error = "Route id does not match request id." });

        var result = await Mediator.Send(new WaiveAdmissionFeeCommand(request), ct);
        return HandleResult(result);
    }

    [HttpPost("{id:long}/enroll")]
    public async Task<IActionResult> EnrollNow(long id, [FromBody] EnrollNowRequest request, CancellationToken ct)
    {
        if (id != request.Id)
            return BadRequest(new { success = false, error = "Route id does not match request id." });

        var result = await Mediator.Send(new EnrollNowCommand(request), ct);
        return HandleResult(result);
    }

    [HttpPost("{id:long}/cancel")]
    public async Task<IActionResult> Cancel(long id, [FromBody] CancelAdmissionRequest request, CancellationToken ct)
    {
        if (id != request.Id)
            return BadRequest(new { success = false, error = "Route id does not match request id." });

        var result = await Mediator.Send(new CancelAdmissionCommand(request), ct);
        return HandleResult(result);
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id, CancellationToken ct)
    {
        var result = await Mediator.Send(new DeleteAdmissionCommand(id), ct);
        return HandleResult(result);
    }

    [HttpPost("{id:long}/restore")]
    public async Task<IActionResult> Restore(long id, CancellationToken ct)
    {
        var result = await Mediator.Send(new RestoreAdmissionCommand(id), ct);
        return HandleResult(result);
    }
}