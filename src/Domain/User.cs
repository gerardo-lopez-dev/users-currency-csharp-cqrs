namespace Domain;

public sealed class User
{
    private User() { }

    public int Id { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public string Email { get; private set; } = string.Empty;

    public bool IsActive { get; private set; } = true;

    public string? PasswordHash { get; private set; }

    public static User Create(string name, string email) => new() { Name = name, Email = email };

    public void Rename(string name) => Name = name;

    public void ChangeEmail(string email) => Email = email;

    public void Activate() => IsActive = true;

    public void Deactivate() => IsActive = false;

    public void SetPasswordHash(string? passwordHash) => PasswordHash = passwordHash;
}
