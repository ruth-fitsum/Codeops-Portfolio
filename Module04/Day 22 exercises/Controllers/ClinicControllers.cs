using ClinicScheduling.Api.Common;
using ClinicScheduling.Api.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicScheduling.Api.Controllers;

// Controllers reference only Contracts DTOs and Common types — zero entity type names.
[ApiController]
[Route("api/v1/slots")]
public sealed class SlotsController(ISlotService slotService) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(PagedResult<SlotResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Error), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ListOpenSlots(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var result = await slotService.ListOpenSlotsAsync(page, pageSize, ct);
        return result.IsSuccess ? Ok(result.Value) : ToErrorResponse(result.Error!);
    }

    [HttpPost]
    [ProducesResponseType(typeof(SlotResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(Error), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(Error), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> CreateSlot(
        [FromBody] CreateSlotRequest request,
        CancellationToken ct = default)
    {
        var result = await slotService.CreateSlotAsync(request, ct);
        return result.IsSuccess
            ? Created($"/api/v1/slots/{result.Value!.Id}", result.Value)
            : ToErrorResponse(result.Error!);
    }

    private IActionResult ToErrorResponse(Error error) => error.Code switch
    {
        "ERR_VALIDATION" => BadRequest(error),
        "ERR_FORBIDDEN" => StatusCode(StatusCodes.Status403Forbidden, error),
        "ERR_NOT_FOUND" => NotFound(error),
        "ERR_CONFLICT" => Conflict(error),
        _ => BadRequest(error)
    };
}

[ApiController]
[Route("api/v1/appointments")]
public sealed class AppointmentsController(IAppointmentService appointmentService) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(AppointmentResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(Error), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(Error), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(Error), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(Error), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> BookAppointment(
        [FromBody] BookAppointmentRequest request,
        CancellationToken ct = default)
    {
        var result = await appointmentService.BookAppointmentAsync(request, ct);
        return result.IsSuccess
            ? Created($"/api/v1/appointments/{result.Value!.Id}", result.Value)
            : ToErrorResponse(result.Error!);
    }

    [HttpPost("{id:int}/note")]
    [ProducesResponseType(typeof(ConsultationNoteResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(Error), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(Error), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(Error), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(Error), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> AddNote(
        [FromRoute] int id,
        [FromBody] CompleteConsultationNoteRequest request,
        CancellationToken ct = default)
    {
        var result = await appointmentService.AddNoteAsync(id, request, ct);
        return result.IsSuccess
            ? Created($"/api/v1/appointments/{id}/note", result.Value)
            : ToErrorResponse(result.Error!);
    }

    private IActionResult ToErrorResponse(Error error) => error.Code switch
    {
        "ERR_VALIDATION" => BadRequest(error),
        "ERR_FORBIDDEN" => StatusCode(StatusCodes.Status403Forbidden, error),
        "ERR_NOT_FOUND" => NotFound(error),
        "ERR_CONFLICT" => Conflict(error),
        _ => BadRequest(error)
    };
}
