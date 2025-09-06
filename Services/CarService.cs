using CarInsurance.Api.Data;
using CarInsurance.Api.Dtos;
using CarInsurance.Api.Models;
using CarInsurance.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CarInsurance.Api.Services;

public class CarService : ICarService
{
    private readonly AppDbContext _db;

    public CarService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<CarDto>> ListCarsAsync()
    {
        return await _db.Cars.Include(c => c.Owner)
            .Select(c => new CarDto(c.Id, c.Vin, c.Make, c.Model, c.YearOfManufacture,
                                    c.OwnerId, c.Owner.Name, c.Owner.Email))
            .ToListAsync();
    }

    public async Task<bool> IsInsuranceValidAsync(long carId, DateOnly date)
    {
        var carExists = await _db.Cars.AnyAsync(c => c.Id == carId);
        if (!carExists) throw new KeyNotFoundException($"Car {carId} not found");

        return await _db.Policies.AnyAsync(p =>
            p.CarId == carId &&
            p.StartDate <= date &&
            p.EndDate >= date
        );
    }



    public async Task<ClaimDto> CreateClaimAsync(long carId, CreateClaimRequest request)
    {
        var carExists = await _db.Cars.AnyAsync(c => c.Id == carId);
        if (!carExists) throw new KeyNotFoundException($"Car {carId} not found");

        if (!DateOnly.TryParse(request.ClaimDate, out var claimDate))
            throw new ArgumentException("Invalid date format. Use YYYY-MM-DD.");

        if (request.Amount <= 0)
            throw new ArgumentException("Amount must be greater than zero.");

        if (string.IsNullOrWhiteSpace(request.Description))
            throw new ArgumentException("Description is required.");

        var claim = new Claim
        {
            CarId = carId,
            ClaimDate = claimDate,
            Description = request.Description.Trim(),
            Amount = request.Amount
        };

        _db.Claims.Add(claim);
        await _db.SaveChangesAsync();

        return new ClaimDto(claim.Id, claim.CarId, claim.ClaimDate.ToString("yyyy-MM-dd"), 
                           claim.Description, claim.Amount);
    }

    public async Task<CarHistoryResponse> GetCarHistoryAsync(long carId)
    {
        var carExists = await _db.Cars.AnyAsync(c => c.Id == carId);
        if (!carExists) throw new KeyNotFoundException($"Car {carId} not found");

        var events = new List<CarHistoryEvent>();

        // Get all insurance policies for this car
        var policies = await _db.Policies
            .Where(p => p.CarId == carId)
            .OrderBy(p => p.StartDate)
            .ToListAsync();

        foreach (var policy in policies)
        {
            events.Add(new CarHistoryEvent(
                Type: "Insurance Policy", 
                Date: policy.StartDate.ToString("yyyy-MM-dd"),
                Description: $"Insurance policy started with {policy.Provider}",
                EndDate: policy.EndDate.ToString("yyyy-MM-dd")
            ));
        }

        // Get all claims for this car
        var claims = await _db.Claims
            .Where(c => c.CarId == carId)
            .OrderBy(c => c.ClaimDate)
            .ToListAsync();

        foreach (var claim in claims)
        {
            events.Add(new CarHistoryEvent(
                Type: "Insurance Claim",
                Date: claim.ClaimDate.ToString("yyyy-MM-dd"),
                Description: claim.Description,
                Amount: claim.Amount
            ));
        }

        // Sort all events chronologically
        events = events.OrderBy(e => DateTime.Parse(e.Date)).ToList();

        return new CarHistoryResponse(carId, events);
    }
}
