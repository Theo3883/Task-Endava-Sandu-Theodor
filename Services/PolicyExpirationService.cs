
using CarInsurance.Api.Data;
using CarInsurance.Api.Models;
using CarInsurance.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CarInsurance.Api.Services;

public class PolicyExpirationService : IPolicyExpirationService
{
    private readonly AppDbContext _db;
    private readonly ILogger<PolicyExpirationService> _logger;
    private readonly string _logFilePath;

    public PolicyExpirationService(AppDbContext db, ILogger<PolicyExpirationService> logger)
    {
        _db = db;
        _logger = logger;
        _logFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "policy_expirations.log");
    }

    public async Task CheckExpiredPoliciesAsync()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        
        // Find expired policies that haven't been logged
        var expiredPolicies = await _db.Policies
            .Where(p => p.EndDate < today)
            .Where(p => !_db.PolicyExpirationLogs.Any(log => log.PolicyId == p.Id))
            .Include(p => p.Car)
            .ToListAsync();

        foreach (var policy in expiredPolicies)
        {
            await LogExpirationAsync(policy);
        }
    }

    private async Task LogExpirationAsync(InsurancePolicy policy)
    {
        var message = $"[{DateTime.UtcNow:yyyy-MM-dd HH:mm:ss}] Policy EXPIRED - ID: {policy.Id}, Provider: {policy.Provider}, Car: {policy.Car?.Vin}, End Date: {policy.EndDate}";
        
        // Log to console
        _logger.LogWarning(message);
        
        // Log to file
        await File.AppendAllTextAsync(_logFilePath, message + Environment.NewLine);
        
        // Save to database
        var logEntry = new PolicyExpirationLog
        {
            PolicyId = policy.Id,
            ExpirationDate = policy.EndDate,
            LoggedAt = DateTime.UtcNow
        };
        
        _db.PolicyExpirationLogs.Add(logEntry);
        await _db.SaveChangesAsync();
    }
}

public class PolicyExpirationWorker : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<PolicyExpirationWorker> _logger;

    public PolicyExpirationWorker(IServiceProvider serviceProvider, ILogger<PolicyExpirationWorker> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Policy Expiration Worker started");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var policyService = scope.ServiceProvider.GetRequiredService<IPolicyExpirationService>();
                await policyService.CheckExpiredPoliciesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking expired policies");
            }

            await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
        }
    }
}