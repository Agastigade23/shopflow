using Identity.Domain.Entities;

namespace Identity.Application.Abstractions;

public interface IPasswordHashingService
{
    string HashPassword(User user, string password);

    bool VerifyPassword(User? user, string password);
}
