using Domain;

namespace Api.Tests;

public sealed class DomainTests
{
    [Fact]
    public void Currency_rejects_a_non_positive_rate()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Currency("EUR", "Euro", 0m));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Currency("EUR", "Euro", -1m));
    }

    [Fact]
    public void User_changes_its_state_through_behavior()
    {
        var user = User.Create("Ana", "ana@test.com");
        Assert.True(user.IsActive);

        user.Rename("Ana Gómez");
        user.ChangeEmail("ana.gomez@test.com");
        user.Deactivate();

        Assert.Equal("Ana Gómez", user.Name);
        Assert.Equal("ana.gomez@test.com", user.Email);
        Assert.False(user.IsActive);

        user.Activate();
        Assert.True(user.IsActive);
    }
}
