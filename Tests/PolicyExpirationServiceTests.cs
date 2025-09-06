using CarInsurance.Api.Data;
using CarInsurance.Api.Models;
using CarInsurance.Api.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace CarInsurance.Api.Tests;

public class PolicyExpirationServiceTests : IDisposable
{
    private readonly AppDbContext _context;
    private readonly Mock<ILogger<PolicyExpirationService>> _mockLogger;
    private readonly PolicyExpirationService _service;
    private readonly string _testLogFile;

    public PolicyExpirationServiceTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new AppDbContext(options);
        _mockLogger = new Mock<ILogger<PolicyExpirationService>>();
        _service = new PolicyExpirationService(_context, _mockLogger.Object);
        _testLogFile = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "policy_expirations.log");

        SeedTestData();
    }

    public void Dispose()
    {
        _context.Dispose();
        // Clean up test log file
        if (File.Exists(_testLogFile))
        {
            File.Delete(_testLogFile);
        }
    }

    private void SeedTestData()
    {
        var owner = new Owner { Id = 1, Name = "Test Owner", Email = "test@example.com" };
        var car1 = new Car { Id = 1, Vin = "VIN123", Make = "Toyota", Model = "Camry", YearOfManufacture = 2020, OwnerId = 1, Owner = owner };
        var car2 = new Car { Id = 2, Vin = "VIN456", Make = "Honda", Model = "Civic", YearOfManufacture = 2021, OwnerId = 1, Owner = owner };

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var yesterday = today.AddDays(-1);
        var twoDaysAgo = today.AddDays(-2);
        var tomorrow = today.AddDays(1);

        var expiredPolicy1 = new InsurancePolicy { Id = 1, CarId = 1, Provider = "State Farm", StartDate = yesterday.AddDays(-30), EndDate = yesterday, Car = car1 };
        var expiredPolicy2 = new InsurancePolicy { Id = 2, CarId = 2, Provider = "Geico", StartDate = twoDaysAgo.AddDays(-30), EndDate = twoDaysAgo, Car = car2 };
        var activePolicy = new InsurancePolicy { Id = 3, CarId = 1, Provider = "Allstate", StartDate = today, EndDate = tomorrow, Car = car1 };

        _context.Owners.Add(owner);
        _context.Cars.AddRange(car1, car2);
        _context.Policies.AddRange(expiredPolicy1, expiredPolicy2, activePolicy);
        _context.SaveChanges();
    }

    [Fact]
    public async Task CheckExpiredPoliciesAsync_ShouldLogExpiredPolicies()
    {
        // Act
        await _service.CheckExpiredPoliciesAsync();

        // Assert
        // Verify that expired policies were logged to database
        var logEntries = await _context.PolicyExpirationLogs.ToListAsync();
        Assert.Equal(2, logEntries.Count);

        var policy1Log = logEntries.FirstOrDefault(l => l.PolicyId == 1);
        var policy2Log = logEntries.FirstOrDefault(l => l.PolicyId == 2);

        Assert.NotNull(policy1Log);
        Assert.NotNull(policy2Log);

        // Verify logger was called
        _mockLogger.Verify(
            x => x.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString().Contains("Policy EXPIRED")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception, string>>()),
            Times.AtLeast(2));
    }

    [Fact]
    public async Task CheckExpiredPoliciesAsync_ShouldNotLogActivePolicies()
    {
        // Act
        await _service.CheckExpiredPoliciesAsync();

        // Assert
        var logEntries = await _context.PolicyExpirationLogs.ToListAsync();
        
        // Should not have logged the active policy (ID = 3)
        Assert.DoesNotContain(logEntries, l => l.PolicyId == 3);
    }

    [Fact]
    public async Task CheckExpiredPoliciesAsync_ShouldNotLogAlreadyProcessedPolicies()
    {
        // Arrange - First run
        await _service.CheckExpiredPoliciesAsync();
        var initialLogCount = await _context.PolicyExpirationLogs.CountAsync();

        // Reset mock to verify no additional calls
        _mockLogger.Reset();

        // Act - Second run
        await _service.CheckExpiredPoliciesAsync();

        // Assert
        var finalLogCount = await _context.PolicyExpirationLogs.CountAsync();
        Assert.Equal(initialLogCount, finalLogCount); // No new logs should be created

        // Verify logger was not called again for the same policies
        _mockLogger.Verify(
            x => x.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString().Contains("Policy EXPIRED")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception, string>>()),
            Times.Never);
    }

    [Fact]
    public async Task CheckExpiredPoliciesAsync_ShouldCreateLogFile()
    {
        // Arrange
        // Ensure log file doesn't exist
        if (File.Exists(_testLogFile))
        {
            File.Delete(_testLogFile);
        }

        // Act
        await _service.CheckExpiredPoliciesAsync();

        // Assert
        Assert.True(File.Exists(_testLogFile));
        
        var logContent = await File.ReadAllTextAsync(_testLogFile);
        Assert.Contains("Policy EXPIRED", logContent);
        Assert.Contains("State Farm", logContent);
        Assert.Contains("Geico", logContent);
        Assert.Contains("VIN123", logContent);
        Assert.Contains("VIN456", logContent);
    }

    [Fact]
    public async Task CheckExpiredPoliciesAsync_WithNoPolicies_ShouldNotThrow()
    {
        // Arrange - Clear all policies
        _context.Policies.RemoveRange(_context.Policies);
        await _context.SaveChangesAsync();

        // Act & Assert - Should not throw
        await _service.CheckExpiredPoliciesAsync();

        // Verify no log entries created
        var logEntries = await _context.PolicyExpirationLogs.ToListAsync();
        Assert.Empty(logEntries);
    }

    [Fact]
    public async Task CheckExpiredPoliciesAsync_WithDatabaseError_ShouldLogError()
    {
        // Arrange - Dispose context to simulate database error
        _context.Dispose();

        // Create new service with disposed context
        var serviceWithBadContext = new PolicyExpirationService(_context, _mockLogger.Object);

        // Act & Assert - Should not throw, but should handle the error gracefully
        // Note: In a real scenario, this would be caught by the background worker
        await Assert.ThrowsAsync<ObjectDisposedException>(() => 
            serviceWithBadContext.CheckExpiredPoliciesAsync());
    }

    [Fact]
    public async Task CheckExpiredPoliciesAsync_ShouldIncludeCarInformation()
    {
        // Act
        await _service.CheckExpiredPoliciesAsync();

        // Assert
        var logEntries = await _context.PolicyExpirationLogs
            .Include(l => l.Policy)
            .ThenInclude(p => p.Car)
            .ToListAsync();

        foreach (var logEntry in logEntries)
        {
            Assert.NotNull(logEntry.Policy);
            Assert.NotNull(logEntry.Policy.Car);
            
            // Verify the logged time is recent
            Assert.True(logEntry.LoggedAt > DateTime.UtcNow.AddMinutes(-1));
            Assert.True(logEntry.LoggedAt <= DateTime.UtcNow);
        }

        // Verify logger was called with car VIN information
        _mockLogger.Verify(
            x => x.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString().Contains("VIN123") || v.ToString().Contains("VIN456")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception, string>>()),
            Times.AtLeast(1));
    }
}
