using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolERP.Application.Common.DTOs;
using SchoolERP.Application.Features.Student.Commands.StudentEnrollment.BulkDeleteStudentEnrollment;
using SchoolERP.Application.Features.Student.Commands.StudentEnrollment.BulkPatchStudentEnrollment;
using SchoolERP.Application.Features.Student.Commands.StudentEnrollment.BulkUpdateStudentEnrollment;
using SchoolERP.Application.Features.Student.Commands.StudentEnrollment.CreateStudentEnrollment;
using SchoolERP.Application.Features.Student.Commands.StudentEnrollment.DeleteStudentEnrollment;
using SchoolERP.Application.Features.Student.Commands.StudentEnrollment.PatchStudentEnrollment;
using SchoolERP.Application.Features.Student.Commands.StudentEnrollment.RestoreStudentEnrollment;
using SchoolERP.Application.Features.Student.Commands.StudentEnrollment.UpdateStudentEnrollment;
using SchoolERP.Application.Features.Student.DTOs;
using SchoolERP.Application.Features.Student.Queries.StudentEnrollment.ExportStudentEnrollments;
using SchoolERP.Application.Features.Student.Queries.StudentEnrollment.GetStudentEnrollmentById;
using SchoolERP.Application.Features.Student.Queries.StudentEnrollment.GetStudentEnrollments;
using SchoolERP.Application.Features.Student.Queries.StudentEnrollment.GetStudentEnrollmentsLight;

namespace SchoolERP.API.Controllers.Student;

[AllowAnonymous] // TODO: Replace with [Authorize] after manual testing
[Route("api/student-enrollments")]
public class StudentEnrollmentsController : BaseApiController
{
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] PagedRequest request, CancellationToken ct)
    {
        var result = await Mediator.Send(new GetStudentEnrollmentsQuery(request), ct);
        return HandleResult(result);
    }

    [HttpGet("light")]
    public async Task<IActionResult> GetLight([FromQuery] GetStudentEnrollmentsLightQuery query, CancellationToken ct)
    {
        var result = await Mediator.Send(query, ct);
        return HandleResult(result);
    }

    [HttpGet("export")]
    public async Task<IActionResult> Export([FromQuery] ExportStudentEnrollmentsQuery query, CancellationToken ct)
    {
        var result = await Mediator.Send(query, ct);
        if (result.IsFailure)
            return HandleResult(result);

        return File(
            result.Value,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"student-enrollments-{DateTime.UtcNow:yyyyMMddHHmmss}.xlsx");
    }

    [HttpGet("{id:long}")]
    public async Task<IActionResult> GetById(long id, CancellationToken ct)
    {
        var result = await Mediator.Send(new GetStudentEnrollmentByIdQuery(id), ct);
        return HandleResult(result);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateStudentEnrollmentRequest request, CancellationToken ct)
    {
        var result = await Mediator.Send(new CreateStudentEnrollmentCommand(request), ct);
        return HandleResult(result);
    }

    [HttpPut("{id:long}")]
    public async Task<IActionResult> Update(long id, [FromBody] UpdateStudentEnrollmentRequest request, CancellationToken ct)
    {
        if (id != request.Id)
            return BadRequest(new { success = false, error = "Route id does not match request id." });

        var result = await Mediator.Send(new UpdateStudentEnrollmentCommand(request), ct);
        return HandleResult(result);
    }

    [HttpPatch("{id:long}")]
    public async Task<IActionResult> Patch(long id, [FromBody] PatchStudentEnrollmentRequest request, CancellationToken ct)
    {
        if (id != request.Id)
            return BadRequest(new { success = false, error = "Route id does not match request id." });

        var result = await Mediator.Send(new PatchStudentEnrollmentCommand(request), ct);
        return HandleResult(result);
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id, CancellationToken ct)
    {
        var result = await Mediator.Send(new DeleteStudentEnrollmentCommand(id), ct);
        return HandleResult(result);
    }

    [HttpPost("{id:long}/restore")]
    public async Task<IActionResult> Restore(long id, CancellationToken ct)
    {
        var result = await Mediator.Send(new RestoreStudentEnrollmentCommand(id), ct);
        return HandleResult(result);
    }

    [HttpPut("bulk")]
    public async Task<IActionResult> BulkUpdate([FromBody] BulkUpdateStudentEnrollmentRequest request, CancellationToken ct)
    {
        var result = await Mediator.Send(new BulkUpdateStudentEnrollmentCommand(request), ct);
        return HandleResult(result);
    }

    [HttpPatch("bulk")]
    public async Task<IActionResult> BulkPatch([FromBody] BulkPatchStudentEnrollmentRequest request, CancellationToken ct)
    {
        var result = await Mediator.Send(new BulkPatchStudentEnrollmentCommand(request), ct);
        return HandleResult(result);
    }

    // If BulkDeleteStudentEnrollmentCommand expects BulkDeleteStudentEnrollmentRequest, uncomment below:
    //[HttpDelete("bulk")]
    //public async Task<IActionResult> BulkDelete([FromBody] BulkDeleteStudentEnrollmentRequest request, CancellationToken ct)
    //{
    //    var result = await Mediator.Send(new BulkDeleteStudentEnrollmentCommand(request), ct);
    //    return HandleResult(result);
    //}
}