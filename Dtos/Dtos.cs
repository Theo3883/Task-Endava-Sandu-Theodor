namespace CarInsurance.Api.Dtos;

public record CarDto(long Id, string Vin, string? Make, string? Model, int Year, long OwnerId, string OwnerName, string? OwnerEmail);
public record InsuranceValidityResponse(long CarId, string Date, bool Valid);

// Claim DTOs
public record CreateClaimRequest(string ClaimDate, string Description, decimal Amount);
public record ClaimDto(long Id, long CarId, string ClaimDate, string Description, decimal Amount);

// History DTOs
public record CarHistoryResponse(long CarId, List<CarHistoryEvent> Events);
public record CarHistoryEvent(string Type, string Date, string Description, string? EndDate = null, decimal? Amount = null);
