namespace Api.Contracts;

public sealed record CreateAddressRequest(
    string Street,
    string City,
    string Country,
    string? ZipCode
);

public sealed record UpdateAddressRequest(
    string? Street,
    string? City,
    string? Country,
    string? ZipCode
);
