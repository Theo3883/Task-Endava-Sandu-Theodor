using CarInsurance.Api.Data;
using CarInsurance.Api.Dtos;
using CarInsurance.Api.Models;
using CarInsurance.Api.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace CarInsurance.Api.Tests;

public class CarServiceTests : IDisposable
{
    private readonly AppDbContext _context;
    private readonly CarService _carService;

    public CarServiceTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new AppDbContext(options);
        _carService = new CarService(_context);

        SeedTestData();
    }

    public void Dispose()
    {
        _context.Dispose();
    }

    private void SeedTestData()
    {
        var owner1 = new Owner { Id = 1, Name = "John Doe", Email = "john@example.com" };
        var owner2 = new Owner { Id = 2, Name = "Jane Smith", Email = "jane@example.com" };

        var car1 = new Car { Id = 1, Vin = "VIN123", Make = "Toyota", Model = "Camry", YearOfManufacture = 2020, OwnerId = 1, Owner = owner1 };
        var car2 = new Car { Id = 2, Vin = "VIN456", Make = "Honda", Model = "Civic", YearOfManufacture = 2021, OwnerId = 2, Owner = owner2 };

        var policy1 = new InsurancePolicy { Id = 1, CarId = 1, Provider = "State Farm", StartDate = new DateOnly(2024, 1, 1), EndDate = new DateOnly(2024, 12, 31) };
        var policy2 = new InsurancePolicy { Id = 2, CarId = 2, Provider = "Geico", StartDate = new DateOnly(2024, 6, 1), EndDate = new DateOnly(2024, 11, 30) };

        var claim1 = new Claim { Id = 1, CarId = 1, ClaimDate = new DateOnly(2024, 3, 15), Description = "Minor accident", Amount = 1500.00m };

        _context.Owners.AddRange(owner1, owner2);
        _context.Cars.AddRange(car1, car2);
        _context.Policies.AddRange(policy1, policy2);
        _context.Claims.Add(claim1);
        _context.SaveChanges();
    }

    [Fact]
    public async Task ListCarsAsync_ShouldReturnAllCarsWithOwnerInfo()
    {
        // Act
        var result = await _carService.ListCarsAsync();

        // Assert
        Assert.Equal(2, result.Count);
        
        var car1 = result.First(c => c.Vin == "VIN123");
        Assert.Equal("Toyota", car1.Make);
        Assert.Equal("Camry", car1.Model);
        Assert.Equal("John Doe", car1.OwnerName);
        Assert.Equal("john@example.com", car1.OwnerEmail);

        var car2 = result.First(c => c.Vin == "VIN456");
        Assert.Equal("Honda", car2.Make);
        Assert.Equal("Civic", car2.Model);
        Assert.Equal("Jane Smith", car2.OwnerName);
        Assert.Equal("jane@example.com", car2.OwnerEmail);
    }

    [Theory]
    [InlineData(1, "2024-06-15", true)]  // Valid insurance period
    [InlineData(1, "2024-01-01", true)]  // Start date boundary
    [InlineData(1, "2024-12-31", true)]  // End date boundary
    [InlineData(1, "2023-12-31", false)] // Before coverage
    [InlineData(1, "2025-01-01", false)] // After coverage
    [InlineData(2, "2024-08-15", true)]  // Car 2 valid period
    [InlineData(2, "2024-05-31", false)] // Before car 2 coverage
    public async Task IsInsuranceValidAsync_ShouldReturnCorrectValidity(long carId, string dateString, bool expected)
    {
        // Arrange
        var date = DateOnly.Parse(dateString);

        // Act
        var result = await _carService.IsInsuranceValidAsync(carId, date);

        // Assert
        Assert.Equal(expected, result);
    }

    [Fact]
    public async Task IsInsuranceValidAsync_WithInvalidCarId_ShouldThrowKeyNotFoundException()
    {
        // Arrange
        var invalidCarId = 999L;
        var date = new DateOnly(2024, 6, 15);

        // Act & Assert
        await Assert.ThrowsAsync<KeyNotFoundException>(() => 
            _carService.IsInsuranceValidAsync(invalidCarId, date));
    }

    [Fact]
    public async Task CreateClaimAsync_WithValidData_ShouldCreateClaim()
    {
        // Arrange
        var request = new CreateClaimRequest("2024-04-15", "Hail damage", 2000.00m);
        var carId = 1L;

        // Act
        var result = await _carService.CreateClaimAsync(carId, request);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(carId, result.CarId);
        Assert.Equal("2024-04-15", result.ClaimDate);
        Assert.Equal("Hail damage", result.Description);
        Assert.Equal(2000.00m, result.Amount);

        // Verify claim was saved to database
        var savedClaim = await _context.Claims.FirstOrDefaultAsync(c => c.Id == result.Id);
        Assert.NotNull(savedClaim);
        Assert.Equal("Hail damage", savedClaim.Description);
    }

    [Fact]
    public async Task CreateClaimAsync_WithInvalidCarId_ShouldThrowKeyNotFoundException()
    {
        // Arrange
        var request = new CreateClaimRequest("2024-04-15", "Test claim", 1000.00m);
        var invalidCarId = 999L;

        // Act & Assert
        await Assert.ThrowsAsync<KeyNotFoundException>(() => 
            _carService.CreateClaimAsync(invalidCarId, request));
    }

    [Theory]
    [InlineData("invalid-date", "Valid description", 1000.00)]
    [InlineData("2024-04-15", "", 1000.00)]
    [InlineData("2024-04-15", "   ", 1000.00)]
    [InlineData("2024-04-15", "Valid description", 0)]
    [InlineData("2024-04-15", "Valid description", -100)]
    public async Task CreateClaimAsync_WithInvalidData_ShouldThrowArgumentException(string date, string description, decimal amount)
    {
        // Arrange
        var request = new CreateClaimRequest(date, description, amount);
        var carId = 1L;

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(() => 
            _carService.CreateClaimAsync(carId, request));
    }

    [Fact]
    public async Task GetCarHistoryAsync_ShouldReturnChronologicalHistory()
    {
        // Act
        var result = await _carService.GetCarHistoryAsync(1L);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(1L, result.CarId);
        Assert.Equal(2, result.Events.Count);

        // Events should be in chronological order
        var events = result.Events.OrderBy(e => DateTime.Parse(e.Date)).ToList();
        
        // First event should be the policy start
        var policyEvent = events[0];
        Assert.Equal("Insurance Policy", policyEvent.Type);
        Assert.Equal("2024-01-01", policyEvent.Date);
        Assert.Contains("State Farm", policyEvent.Description);
        Assert.Equal("2024-12-31", policyEvent.EndDate);

        // Second event should be the claim
        var claimEvent = events[1];
        Assert.Equal("Insurance Claim", claimEvent.Type);
        Assert.Equal("2024-03-15", claimEvent.Date);
        Assert.Equal("Minor accident", claimEvent.Description);
        Assert.Equal(1500.00m, claimEvent.Amount);
    }

    [Fact]
    public async Task GetCarHistoryAsync_WithInvalidCarId_ShouldThrowKeyNotFoundException()
    {
        // Arrange
        var invalidCarId = 999L;

        // Act & Assert
        await Assert.ThrowsAsync<KeyNotFoundException>(() => 
            _carService.GetCarHistoryAsync(invalidCarId));
    }

    [Fact]
    public async Task GetCarHistoryAsync_WithNoHistory_ShouldReturnEmptyEvents()
    {
        // Arrange - Add a car with no policies or claims
        var owner = new Owner { Id = 3, Name = "Test Owner", Email = "test@example.com" };
        var car = new Car { Id = 3, Vin = "VIN789", Make = "Ford", Model = "Focus", YearOfManufacture = 2019, OwnerId = 3, Owner = owner };
        
        _context.Owners.Add(owner);
        _context.Cars.Add(car);
        await _context.SaveChangesAsync();

        // Act
        var result = await _carService.GetCarHistoryAsync(3L);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(3L, result.CarId);
        Assert.Empty(result.Events);
    }
}
