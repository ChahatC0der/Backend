using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolERP.Application.Features.Student.Commands.Student.BulkDeleteStudent;
using SchoolERP.Application.Features.Student.Commands.Student.BulkPatchStudent;
using SchoolERP.Application.Features.Student.Commands.Student.BulkUpdateStudent;
using SchoolERP.Application.Features.Student.Commands.Student.CreateStudent;
using SchoolERP.Application.Features.Student.Commands.Student.DeleteStudent;
using SchoolERP.Application.Features.Student.Commands.Student.PatchStudent;
using SchoolERP.Application.Features.Student.Commands.Student.RestoreStudent;
using SchoolERP.Application.Features.Student.Commands.Student.UpdateStudent;
using SchoolERP.Application.Features.Student.DTOs;
using SchoolERP.Application.Features.Student.Queries.Student.ExportStudents;
using SchoolERP.Application.Features.Student.Queries.Student.GetStudentById;
using SchoolERP.Application.Features.Student.Queries.Student.GetStudents;
using SchoolERP.Application.Features.Student.Queries.Student.GetStudentsLight;

namespace SchoolERP.API.Controllers.Student;

[AllowAnonymous] // TODO: Replace with [Authorize] after manual testing
[Route("api/students")]
public class StudentsController : BaseApiController
{
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] GetStudentsQuery query, CancellationToken ct)
    {
        var result = await Mediator.Send(query, ct);
        return HandleResult(result);
    }

    [HttpGet("light")]
    public async Task<IActionResult> GetLight([FromQuery] GetStudentsLightQuery query, CancellationToken ct)
    {
        var result = await Mediator.Send(query, ct);
        return HandleResult(result);
    }

    [HttpGet("export")]
    public async Task<IActionResult> Export([FromQuery] ExportStudentsQuery query, CancellationToken ct)
    {
        var result = await Mediator.Send(query, ct);
        if (result.IsFailure)
            return HandleResult(result);

        return File(
            result.Value,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"students-{DateTime.UtcNow:yyyyMMddHHmmss}.xlsx");
    }

    [HttpGet("{id:long}")]
    public async Task<IActionResult> GetById(long id, CancellationToken ct)
    {
        var result = await Mediator.Send(new GetStudentByIdQuery(id), ct);
        return HandleResult(result);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateStudentRequest request, CancellationToken ct)
    {
        var result = await Mediator.Send(new CreateStudentCommand(request), ct);
        return HandleResult(result);
    }

    [HttpPut("{id:long}")]
    public async Task<IActionResult> Update(long id, [FromBody] UpdateStudentRequest request, CancellationToken ct)
    {
        if (id != request.Id)
            return BadRequest(new { success = false, error = "Route id does not match request id." });

        var result = await Mediator.Send(new UpdateStudentCommand(request), ct);
        return HandleResult(result);
    }

    [HttpPatch("{id:long}")]
    public async Task<IActionResult> Patch(long id, [FromBody] PatchStudentRequest request, CancellationToken ct)
    {
        if (id != request.Id)
            return BadRequest(new { success = false, error = "Route id does not match request id." });

        var result = await Mediator.Send(new PatchStudentCommand(request), ct);
        return HandleResult(result);
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id, CancellationToken ct)
    {
        var result = await Mediator.Send(new DeleteStudentCommand(id), ct);
        return HandleResult(result);
    }

    [HttpPost("{id:long}/restore")]
    public async Task<IActionResult> Restore(long id, CancellationToken ct)
    {
        var result = await Mediator.Send(new RestoreStudentCommand(id), ct);
        return HandleResult(result);
    }

    [HttpPut("bulk")]
    public async Task<IActionResult> BulkUpdate([FromBody] BulkUpdateStudentRequest request, CancellationToken ct)
    {
        var result = await Mediator.Send(new BulkUpdateStudentCommand(request), ct);
        return HandleResult(result);
    }

    [HttpPatch("bulk")]
    public async Task<IActionResult> BulkPatch([FromBody] BulkPatchStudentRequest request, CancellationToken ct)
    {
        var result = await Mediator.Send(new BulkPatchStudentCommand(request), ct);
        return HandleResult(result);
    }

    // If BulkDeleteStudentCommand takes BulkDeleteStudentRequest instead of List<long>, swap parameter here.
    [HttpDelete("bulk")]
    public async Task<IActionResult> BulkDelete([FromBody] BulkDeleteStudentRequest request, CancellationToken ct)
    {
        var result = await Mediator.Send(new BulkDeleteStudentCommand(request), ct);
        return HandleResult(result);
    }
}