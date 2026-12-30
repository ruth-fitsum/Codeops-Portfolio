using ClinicScheduling.Api.Common;
using ClinicScheduling.Api.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicScheduling.Api.Controllers;

[ApiController]
[Route("api/v1/slots")]
public sealed class SlotsController(ISlotService slotService) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(PagedResult<SlotResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorPayload), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetOpenSlots(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken ct = default)
    {
        var result = await slotService.GetOpenSlotsAsync(page, pageSize, ct);
        return result.ToResponse(this);
    }

    [HttpPost]
    [AllowAnonymous]
    [ProducesResponseType(typeof(SlotResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiErrorPayload), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorPayload), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiErrorPayload), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CreateSlot(
        [FromBody] CreateSlotRequest request,
        CancellationToken ct = default)
    {
        var result = await slotService.CreateSlotAsync(request, ct);
        return result.ToCreatedResponse(this, $"/api/v1/slots/{result.Value?.Id}");
    }
}

[ApiController]
[Route("api/v1/appointments")]
public sealed class AppointmentsController(IAppointmentService appointmentService) : ControllerBase
{
    [HttpPost]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AppointmentResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiErrorPayload), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorPayload), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiErrorPayload), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiErrorPayload), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> BookAppointment(
        [FromBody] BookAppointmentRequest request,
        CancellationToken ct = default)
    {
        var result = await appointmentService.BookAppointmentAsync(request, ct);
        return result.ToCreatedResponse(this, $"/api/v1/appointments/{result.Value?.Id}");
    }

    [HttpPatch("{id:int}/status")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AppointmentTransitionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorPayload), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorPayload), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiErrorPayload), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> TransitionStatus(
        [FromRoute] int id,
        [FromBody] TransitionAppointmentRequest request,
        CancellationToken ct = default)
    {
        var result = await appointmentService.TransitionAsync(id, request, ct);
        return result.ToResponse(this);
    }

    [HttpPost("{id:int}/note")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ConsultationNoteResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiErrorPayload), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorPayload), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiErrorPayload), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateNote(
        [FromRoute] int id,
        [FromBody] CreateConsultationNoteRequest request,
        CancellationToken ct = default)
    {
        var result = await appointmentService.CreateNoteAsync(id, request, ct);
        return result.ToCreatedResponse(this, $"/api/v1/appointments/{id}/note");
    }
}
