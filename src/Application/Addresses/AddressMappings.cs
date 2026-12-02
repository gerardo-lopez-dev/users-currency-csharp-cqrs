using Domain;

namespace Application.Addresses;

public static class AddressMappings
{
    public static AddressDto ToDto(this Address address) =>
        new(
            address.Id,
            address.UserId,
            address.Street,
            address.City,
            address.Country,
            address.ZipCode
        );
}
