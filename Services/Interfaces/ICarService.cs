using CarInsurance.Api.Dtos;

namespace CarInsurance.Api.Services.Interfaces;

public interface ICarService
{
    Task<List<CarDto>> ListCarsAsync();
    Task<bool> IsInsuranceValidAsync(long carId, DateOnly date);
    Task<ClaimDto> CreateClaimAsync(long carId, CreateClaimRequest request);
    Task<CarHistoryResponse> GetCarHistoryAsync(long carId);
}
