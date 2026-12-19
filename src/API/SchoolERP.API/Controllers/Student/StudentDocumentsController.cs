using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolERP.Application.Features.Student.Commands.StudentDocument.BulkDeleteStudentDocument;
using SchoolERP.Application.Features.Student.Commands.StudentDocument.BulkPatchStudentDocument;
using SchoolERP.Application.Features.Student.Commands.StudentDocument.BulkUpdateStudentDocument;
using SchoolERP.Application.Features.Student.Commands.StudentDocument.CreateStudentDocument;
using SchoolERP.Application.Features.Student.Commands.StudentDocument.DeleteStudentDocument;
using SchoolERP.Application.Features.Student.Commands.StudentDocument.PatchStudentDocument;
using SchoolERP.Application.Features.Student.Commands.StudentDocument.RestoreStudentDocument;
using SchoolERP.Application.Features.Student.Commands.StudentDocument.UpdateStudentDocument;
using SchoolERP.Application.Features.Student.DTOs;
using SchoolERP.Application.Features.Student.Queries.StudentDocument.GetStudentDocumentById;
using SchoolERP.Application.Features.Student.Queries.StudentDocument.GetStudentDocuments;
using SchoolERP.Application.Features.Student.Queries.StudentDocument.GetStudentDocumentsLight;

namespace SchoolERP.API.Controllers.Student;

[AllowAnonymous] // TODO: Replace with [Authorize] after manual testing
[Route("api/student-documents")]
public class StudentDocumentsController : BaseApiController
{
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] GetStudentDocumentsQuery query, CancellationToken ct)
    {
        var result = await Mediator.Send(query, ct);
        return HandleResult(result);
    }

    [HttpGet("light")]
    public async Task<IActionResult> GetLight([FromQuery] GetStudentDocumentsLightQuery query, CancellationToken ct)
    {
        var result = await Mediator.Send(query, ct);
        return HandleResult(result);
    }

    [HttpGet("{id:long}")]
    public async Task<IActionResult> GetById(long id, CancellationToken ct)
    {
        var result = await Mediator.Send(new GetStudentDocumentByIdQuery(id), ct);
        return HandleResult(result);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateStudentDocumentRequest request, CancellationToken ct)
    {
        var result = await Mediator.Send(new CreateStudentDocumentCommand(request), ct);
        return HandleResult(result);
    }

    [HttpPut("{id:long}")]
    public async Task<IActionResult> Update(long id, [FromBody] UpdateStudentDocumentRequest request, CancellationToken ct)
    {
        if (id != request.Id)
            return BadRequest(new { success = false, error = "Route id does not match request id." });

        var result = await Mediator.Send(new UpdateStudentDocumentCommand(request), ct);
        return HandleResult(result);
    }

    [HttpPatch("{id:long}")]
    public async Task<IActionResult> Patch(long id, [FromBody] PatchStudentDocumentRequest request, CancellationToken ct)
    {
        if (id != request.Id)
            return BadRequest(new { success = false, error = "Route id does not match request id." });

        var result = await Mediator.Send(new PatchStudentDocumentCommand(request), ct);
        return HandleResult(result);
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id, CancellationToken ct)
    {
        var result = await Mediator.Send(new DeleteStudentDocumentCommand(id), ct);
        return HandleResult(result);
    }

    [HttpPost("{id:long}/restore")]
    public async Task<IActionResult> Restore(long id, CancellationToken ct)
    {
        var result = await Mediator.Send(new RestoreStudentDocumentCommand(id), ct);
        return HandleResult(result);
    }

    [HttpPut("bulk")]
    public async Task<IActionResult> BulkUpdate([FromBody] BulkUpdateStudentDocumentRequest request, CancellationToken ct)
    {
        var result = await Mediator.Send(new BulkUpdateStudentDocumentCommand(request), ct);
        return HandleResult(result);
    }

    [HttpPatch("bulk")]
    public async Task<IActionResult> BulkPatch([FromBody] BulkPatchStudentDocumentRequest request, CancellationToken ct)
    {
        var result = await Mediator.Send(new BulkPatchStudentDocumentCommand(request), ct);
        return HandleResult(result);
    }

    // If BulkDeleteStudentDocumentCommand expects a Request DTO instead of List<long>, adjust parameter here.
    [HttpDelete("bulk")]
    public async Task<IActionResult> BulkDelete([FromBody] BulkDeleteStudentDocumentRequest request, CancellationToken ct)
    {
        var result = await Mediator.Send(new BulkDeleteStudentDocumentCommand(request), ct);
        return HandleResult(result);
    }
}