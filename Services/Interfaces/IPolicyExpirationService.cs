namespace CarInsurance.Api.Services.Interfaces;

public interface IPolicyExpirationService
{
    Task CheckExpiredPoliciesAsync();
}
