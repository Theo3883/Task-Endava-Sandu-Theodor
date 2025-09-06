using CarInsurance.Api.Dtos;
using Xunit;

namespace CarInsurance.Api.Tests;

public class DtoValidationTests
{
    [Fact]
    public void CarDto_ShouldCreateValidInstance()
    {
        // Arrange & Act
        var carDto = new CarDto(1L, "VIN123", "Toyota", "Camry", 2020, 1L, "John Doe", "john@example.com");

        // Assert
        Assert.Equal(1L, carDto.Id);
        Assert.Equal("VIN123", carDto.Vin);
        Assert.Equal("Toyota", carDto.Make);
        Assert.Equal("Camry", carDto.Model);
        Assert.Equal(2020, carDto.Year);
        Assert.Equal(1L, carDto.OwnerId);
        Assert.Equal("John Doe", carDto.OwnerName);
        Assert.Equal("john@example.com", carDto.OwnerEmail);
    }

    [Fact]
    public void CarDto_ShouldHandleNullValues()
    {
        // Arrange & Act
        var carDto = new CarDto(1L, "VIN123", null, null, 2020, 1L, "John Doe", null);

        // Assert
        Assert.Equal(1L, carDto.Id);
        Assert.Equal("VIN123", carDto.Vin);
        Assert.Null(carDto.Make);
        Assert.Null(carDto.Model);
        Assert.Equal(2020, carDto.Year);
        Assert.Equal(1L, carDto.OwnerId);
        Assert.Equal("John Doe", carDto.OwnerName);
        Assert.Null(carDto.OwnerEmail);
    }

    [Fact]
    public void InsuranceValidityResponse_ShouldCreateValidInstance()
    {
        // Arrange & Act
        var response = new InsuranceValidityResponse(1L, "2024-06-15", true);

        // Assert
        Assert.Equal(1L, response.CarId);
        Assert.Equal("2024-06-15", response.Date);
        Assert.True(response.Valid);
    }

    [Theory]
    [InlineData("2024-06-15", "Test description", 1000.50)]
    [InlineData("2023-01-01", "Another claim", 2500.00)]
    [InlineData("2025-12-31", "Future claim", 100.25)]
    public void CreateClaimRequest_ShouldCreateValidInstance(string claimDate, string description, decimal amount)
    {
        // Arrange & Act
        var request = new CreateClaimRequest(claimDate, description, amount);

        // Assert
        Assert.Equal(claimDate, request.ClaimDate);
        Assert.Equal(description, request.Description);
        Assert.Equal(amount, request.Amount);
    }

    [Fact]
    public void ClaimDto_ShouldCreateValidInstance()
    {
        // Arrange & Act
        var claimDto = new ClaimDto(1L, 2L, "2024-06-15", "Test claim", 1500.75m);

        // Assert
        Assert.Equal(1L, claimDto.Id);
        Assert.Equal(2L, claimDto.CarId);
        Assert.Equal("2024-06-15", claimDto.ClaimDate);
        Assert.Equal("Test claim", claimDto.Description);
        Assert.Equal(1500.75m, claimDto.Amount);
    }

    [Fact]
    public void CarHistoryResponse_ShouldCreateValidInstance()
    {
        // Arrange
        var events = new List<CarHistoryEvent>
        {
            new("Insurance Policy", "2024-01-01", "Policy started", "2024-12-31"),
            new("Insurance Claim", "2024-06-15", "Minor accident", null, 1500.00m)
        };

        // Act
        var response = new CarHistoryResponse(1L, events);

        // Assert
        Assert.Equal(1L, response.CarId);
        Assert.Equal(2, response.Events.Count);
        Assert.Contains(response.Events, e => e.Type == "Insurance Policy");
        Assert.Contains(response.Events, e => e.Type == "Insurance Claim");
    }

    [Theory]
    [InlineData("Insurance Policy", "2024-01-01", "Policy description", "2024-12-31", null)]
    [InlineData("Insurance Claim", "2024-06-15", "Claim description", null, "1500.00")]
    public void CarHistoryEvent_ShouldCreateValidInstance(string type, string date, string description, string? endDate, object? amountObj)
    {
        // Arrange
        decimal? amount = amountObj != null ? decimal.Parse(amountObj.ToString()!) : null;
        
        // Act
        var historyEvent = new CarHistoryEvent(type, date, description, endDate, amount);

        // Assert
        Assert.Equal(type, historyEvent.Type);
        Assert.Equal(date, historyEvent.Date);
        Assert.Equal(description, historyEvent.Description);
        Assert.Equal(endDate, historyEvent.EndDate);
        Assert.Equal(amount, historyEvent.Amount);
    }

    [Fact]
    public void CarHistoryEvent_ShouldHandleOptionalParameters()
    {
        // Arrange & Act - Using minimal parameters
        var historyEvent = new CarHistoryEvent("Insurance Policy", "2024-01-01", "Policy started");

        // Assert
        Assert.Equal("Insurance Policy", historyEvent.Type);
        Assert.Equal("2024-01-01", historyEvent.Date);
        Assert.Equal("Policy started", historyEvent.Description);
        Assert.Null(historyEvent.EndDate);
        Assert.Null(historyEvent.Amount);
    }

    [Fact]
    public void CarHistoryResponse_ShouldHandleEmptyEvents()
    {
        // Arrange
        var emptyEvents = new List<CarHistoryEvent>();

        // Act
        var response = new CarHistoryResponse(1L, emptyEvents);

        // Assert
        Assert.Equal(1L, response.CarId);
        Assert.Empty(response.Events);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(long.MaxValue)]
    public void CarDto_ShouldHandleEdgeCaseIds(long id)
    {
        // Arrange & Act
        var carDto = new CarDto(id, "VIN123", "Toyota", "Camry", 2020, 1L, "John Doe", "john@example.com");

        // Assert
        Assert.Equal(id, carDto.Id);
    }

    [Theory]
    [InlineData(0.01)]
    [InlineData(999999.99)]
    [InlineData(0.001)] // Testing precision
    public void CreateClaimRequest_ShouldHandleVariousAmounts(decimal amount)
    {
        // Arrange & Act
        var request = new CreateClaimRequest("2024-06-15", "Test claim", amount);

        // Assert
        Assert.Equal(amount, request.Amount);
    }

    [Fact]
    public void CarHistoryEvent_ShouldMaintainImmutability()
    {
        // Arrange
        var originalType = "Insurance Policy";
        var originalDate = "2024-01-01";
        var originalDescription = "Original description";

        // Act
        var historyEvent = new CarHistoryEvent(originalType, originalDate, originalDescription);

        // Assert - Record properties should be immutable
        Assert.Equal(originalType, historyEvent.Type);
        Assert.Equal(originalDate, historyEvent.Date);
        Assert.Equal(originalDescription, historyEvent.Description);

        // Records should support equality comparison
        var sameEvent = new CarHistoryEvent(originalType, originalDate, originalDescription);
        Assert.Equal(historyEvent, sameEvent);
    }

    [Fact]
    public void AllDtos_ShouldSupportEquality()
    {
        // Test CarDto equality
        var carDto1 = new CarDto(1L, "VIN123", "Toyota", "Camry", 2020, 1L, "John Doe", "john@example.com");
        var carDto2 = new CarDto(1L, "VIN123", "Toyota", "Camry", 2020, 1L, "John Doe", "john@example.com");
        Assert.Equal(carDto1, carDto2);

        // Test ClaimDto equality
        var claimDto1 = new ClaimDto(1L, 2L, "2024-06-15", "Test claim", 1500.75m);
        var claimDto2 = new ClaimDto(1L, 2L, "2024-06-15", "Test claim", 1500.75m);
        Assert.Equal(claimDto1, claimDto2);

        // Test CreateClaimRequest equality
        var request1 = new CreateClaimRequest("2024-06-15", "Test", 1000m);
        var request2 = new CreateClaimRequest("2024-06-15", "Test", 1000m);
        Assert.Equal(request1, request2);
    }
}
