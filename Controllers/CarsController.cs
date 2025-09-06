using CarInsurance.Api.Dtos;
using CarInsurance.Api.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace CarInsurance.Api.Controllers;

[ApiController]
[Route("api")]
public class CarsController : ControllerBase
{
    private readonly ICarService _service;

    public CarsController(ICarService service)
    {
        _service = service;
    }

    [HttpGet("cars")]
    public async Task<ActionResult<List<CarDto>>> GetCars()
        => Ok(await _service.ListCarsAsync());

    [HttpGet("cars/{carId:long}/insurance-valid")]
    public async Task<ActionResult<InsuranceValidityResponse>> IsInsuranceValid(long carId, [FromQuery] string date)
    {
        // Validate date parameter exists
        if (string.IsNullOrWhiteSpace(date))
            return BadRequest("Date parameter is required.");

        // Validate date format and reject impossible dates
        if (!DateOnly.TryParse(date, out var parsed))
            return BadRequest("Invalid date format. Use YYYY-MM-DD.");

        // Validate date is within reasonable bounds
        var minDate = new DateOnly(1900, 1, 1);
        var maxDate = new DateOnly(2100, 12, 31);
        
        if (parsed < minDate || parsed > maxDate)
            return BadRequest($"Date must be between {minDate:yyyy-MM-dd} and {maxDate:yyyy-MM-dd}.");

        // Validate carId is positive
        if (carId <= 0)
            return BadRequest("Car ID must be a positive number.");

        try
        {
            var valid = await _service.IsInsuranceValidAsync(carId, parsed);
            return Ok(new InsuranceValidityResponse(carId, parsed.ToString("yyyy-MM-dd"), valid));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "An error occurred while checking insurance validity.", details = ex.Message });
        }
    }

    [HttpPost("cars/{carId:long}/claims")]
    public async Task<ActionResult<ClaimDto>> CreateClaim(long carId, [FromBody] CreateClaimRequest request)
    {
        try
        {
            var claim = await _service.CreateClaimAsync(carId, request);
            return CreatedAtAction(nameof(CreateClaim), new { carId = claim.CarId }, claim);
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpGet("cars/{carId:long}/history")]
    public async Task<ActionResult<CarHistoryResponse>> GetCarHistory(long carId)
    {
        try
        {
            var history = await _service.GetCarHistoryAsync(carId);
            return Ok(history);
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
    }

}
