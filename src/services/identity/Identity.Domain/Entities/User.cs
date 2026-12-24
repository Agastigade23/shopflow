namespace Identity.Domain.Entities;

public sealed class User
{
    private User()
    {
    }

    private User(
        Guid id,
        string name,
        string email,
        string normalizedEmail,
        DateTimeOffset createdAt)
    {
        Id = id;
        Name = name;
        Email = email;
        NormalizedEmail = normalizedEmail;
        CreatedAt = createdAt;
    }

    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Username { get; private set; } = string.Empty;
    public string NormalizedUsername { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string? PhoneNumber { get; private set; }

    public void SetPhoneNumber(string? phoneNumber) => PhoneNumber = phoneNumber;
    public string NormalizedEmail { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; private set; }

    public static User Create(
        Guid id,
        string name,
        string email,
        string normalizedEmail,
        DateTimeOffset createdAt)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("A name is required.", nameof(name));
        }

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(normalizedEmail))
        {
            throw new ArgumentException("An email is required.", nameof(email));
        }

        return new User(id, name.Trim(), email.Trim(), normalizedEmail, createdAt);
    }

    public void SetPasswordHash(string passwordHash)
    {
        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            throw new ArgumentException("A password hash is required.", nameof(passwordHash));
        }

        PasswordHash = passwordHash;
    }

    public void SetUsername(string username)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(username);
        Username = username.Trim();
        NormalizedUsername = Username.ToUpperInvariant();
    }
}
