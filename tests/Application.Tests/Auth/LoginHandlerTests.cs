using FluentValidation;
using Microsoft.EntityFrameworkCore;
using TripExpenseTracker.Api.Common.Auth;
using TripExpenseTracker.Api.Features.Auth.Login;
using TripExpenseTracker.Api.Infrastructure;
using TripExpenseTracker.Api.Persistence;
using TripExpenseTracker.Api.Persistence.Entities;

namespace Application.Tests.Auth;

public sealed class LoginHandlerTests
{
    private const string Password = "correct-horse-battery";
    private const string StoredEmail = "sam@example.com";

    private readonly IPasswordHasherService _passwordHasher = new PasswordHasherService();

    // EF Core InMemory with a fresh database name per test: no shared or real database.
    private static AppDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new AppDbContext(options);
    }

    private LoginHandler CreateHandler(AppDbContext dbContext) =>
        new(dbContext, _passwordHasher, new LoginCommandValidator(), new SessionTokenIssuer(dbContext));

    private async Task<Guid> SeedRegisteredUserAsync(AppDbContext dbContext)
    {
        var userId = Guid.NewGuid();
        dbContext.Users.Add(new User
        {
            Id = userId,
            Email = StoredEmail,
            PasswordHash = _passwordHasher.Hash(Password),
            CreatedAt = DateTimeOffset.UnixEpoch,
            CreatedBy = userId.ToString(),
        });

        await dbContext.SaveChangesAsync();
        return userId;
    }

    // F1.AC6
    [Fact]
    public async Task F1_AC6_CorrectCredentialsCreateOneSessionForTheUser()
    {
        await using var dbContext = CreateDbContext();
        var userId = await SeedRegisteredUserAsync(dbContext);
        var handler = CreateHandler(dbContext);

        var result = await handler.Handle(new LoginCommand(StoredEmail, Password), CancellationToken.None);

        var session = await dbContext.Sessions.SingleAsync();
        Assert.Equal(userId, session.UserId);
        Assert.False(string.IsNullOrEmpty(result.SessionToken));
        Assert.Equal(userId, result.Response.Id);
    }

    // F1.AC6
    [Fact]
    public async Task F1_AC6_WrongPasswordReturnsEmailOrPasswordIncorrectAndCreatesNoSession()
    {
        await using var dbContext = CreateDbContext();
        await SeedRegisteredUserAsync(dbContext);
        var handler = CreateHandler(dbContext);

        var exception = await Assert.ThrowsAsync<ValidationException>(
            () => handler.Handle(new LoginCommand(StoredEmail, "wrong-password-here"), CancellationToken.None));

        var error = Assert.Single(exception.Errors);
        Assert.Equal("credentials_invalid", error.ErrorCode);
        Assert.Equal("Email or password is incorrect", error.ErrorMessage);
        Assert.Empty(await dbContext.Sessions.ToListAsync());
    }

    // F1.AC6
    [Fact]
    public async Task F1_AC6_UnknownEmailReturnsTheSameErrorAsWrongPassword()
    {
        await using var dbContext = CreateDbContext();
        await SeedRegisteredUserAsync(dbContext);
        var handler = CreateHandler(dbContext);

        var wrongPassword = await Assert.ThrowsAsync<ValidationException>(
            () => handler.Handle(new LoginCommand(StoredEmail, "wrong-password-here"), CancellationToken.None));
        var unknownEmail = await Assert.ThrowsAsync<ValidationException>(
            () => handler.Handle(new LoginCommand("nobody@example.com", Password), CancellationToken.None));

        var wrongPasswordError = Assert.Single(wrongPassword.Errors);
        var unknownEmailError = Assert.Single(unknownEmail.Errors);
        Assert.Equal(wrongPasswordError.ErrorCode, unknownEmailError.ErrorCode);
        Assert.Equal(wrongPasswordError.ErrorMessage, unknownEmailError.ErrorMessage);
        Assert.Equal(wrongPasswordError.PropertyName, unknownEmailError.PropertyName);
        Assert.Empty(await dbContext.Sessions.ToListAsync());
    }

    // F1.AC12
    [Fact]
    public async Task F1_AC12_LoginWithUpperCaseAndSurroundingSpacesMatchesStoredEmail()
    {
        await using var dbContext = CreateDbContext();
        var userId = await SeedRegisteredUserAsync(dbContext);
        var handler = CreateHandler(dbContext);

        var result = await handler.Handle(new LoginCommand("  SAM@example.com ", Password), CancellationToken.None);

        Assert.Equal(userId, result.Response.Id);
        Assert.Equal(StoredEmail, result.Response.Email);
        var session = await dbContext.Sessions.SingleAsync();
        Assert.Equal(userId, session.UserId);
    }
}
