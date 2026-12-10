using FluentValidation;
using Microsoft.EntityFrameworkCore;
using TripExpenseTracker.Api.Common.Auth;
using TripExpenseTracker.Api.Features.Auth.Register;
using TripExpenseTracker.Api.Infrastructure;
using TripExpenseTracker.Api.Persistence;
using TripExpenseTracker.Api.Persistence.Entities;

namespace Application.Tests.Auth;

public sealed class RegisterHandlerTests
{
    private const string Password = "correct-horse-battery";

    private readonly IPasswordHasherService _passwordHasher = new PasswordHasherService();

    // EF Core InMemory with a fresh database name per test: no shared or real database.
    private static AppDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new AppDbContext(options);
    }

    private RegisterHandler CreateHandler(AppDbContext dbContext) =>
        new(dbContext, _passwordHasher, new RegisterCommandValidator(), new SessionTokenIssuer(dbContext));

    private static RegisterCommand CommandFor(string email, string password = Password) =>
        new(email, password, password);

    private static async Task SeedUserAsync(AppDbContext dbContext, string email)
    {
        dbContext.Users.Add(new User
        {
            Id = Guid.NewGuid(),
            Email = email,
            PasswordHash = "seeded-hash",
            CreatedAt = DateTimeOffset.UnixEpoch,
            CreatedBy = "seed",
        });

        await dbContext.SaveChangesAsync();
    }

    // F1.AC1
    [Fact]
    public async Task F1_AC1_ValidInputReturnsNewUserWithIdAndNormalisedEmail()
    {
        await using var dbContext = CreateDbContext();
        var handler = CreateHandler(dbContext);

        var response = (await handler.Handle(CommandFor("sam@example.com"), CancellationToken.None)).Response;

        Assert.NotEqual(Guid.Empty, response.Id);
        Assert.Equal("sam@example.com", response.Email);

        var stored = await dbContext.Users.SingleAsync();
        Assert.Equal(stored.Id, response.Id);
    }

    // F1.AC1
    [Fact]
    public async Task F1_AC1_SavedAccountSetsCreatedByToOwnIdAndLeavesUpdateFieldsEmpty()
    {
        await using var dbContext = CreateDbContext();
        var handler = CreateHandler(dbContext);

        await handler.Handle(CommandFor("sam@example.com"), CancellationToken.None);

        var stored = await dbContext.Users.SingleAsync();
        Assert.Equal(stored.Id.ToString(), stored.CreatedBy);
        Assert.Null(stored.UpdatedAt);
        Assert.Null(stored.UpdatedBy);
    }

    // F1.AC1 (logged in): a successful registration creates exactly one session for the new user.
    [Fact]
    public async Task F1_AC1_RegistrationCreatesOneSessionForTheNewUser()
    {
        await using var dbContext = CreateDbContext();
        var handler = CreateHandler(dbContext);

        var result = await handler.Handle(CommandFor("sam@example.com"), CancellationToken.None);

        var stored = await dbContext.Users.SingleAsync();
        var session = await dbContext.Sessions.SingleAsync();
        Assert.Equal(stored.Id, session.UserId);
        Assert.False(string.IsNullOrEmpty(result.SessionToken));
    }

    // F1.AC2
    [Fact]
    public async Task F1_AC2_ShortPasswordIsRejectedAndNoAccountIsSaved()
    {
        await using var dbContext = CreateDbContext();
        var handler = CreateHandler(dbContext);

        var exception = await Assert.ThrowsAsync<ValidationException>(
            () => handler.Handle(CommandFor("sam@example.com", "1234567"), CancellationToken.None));

        Assert.Contains(exception.Errors, error => error.ErrorCode == "password_too_short");
        Assert.Empty(await dbContext.Users.ToListAsync());
    }

    // F1.AC4
    [Fact]
    public async Task F1_AC4_DuplicateEmailReturnsEmailTakenErrorWhenUpperCaseMatchesStoredEmail()
    {
        await using var dbContext = CreateDbContext();
        await SeedUserAsync(dbContext, "sam@example.com");
        var handler = CreateHandler(dbContext);

        var exception = await Assert.ThrowsAsync<ValidationException>(
            () => handler.Handle(CommandFor("SAM@example.com"), CancellationToken.None));

        Assert.Contains(exception.Errors, error => error.ErrorCode == "email_taken");
        Assert.Single(await dbContext.Users.ToListAsync());
    }

    // F1.AC4
    [Fact]
    public async Task F1_AC4_DuplicateCheckIgnoresSurroundingSpacesInNewEmail()
    {
        await using var dbContext = CreateDbContext();
        await SeedUserAsync(dbContext, "sam@example.com");
        var handler = CreateHandler(dbContext);

        var exception = await Assert.ThrowsAsync<ValidationException>(
            () => handler.Handle(CommandFor("  Sam@Example.com "), CancellationToken.None));

        Assert.Contains(exception.Errors, error => error.ErrorCode == "email_taken");
    }

    // F1.AC5
    [Fact]
    public async Task F1_AC5_StoredPasswordIsHashedAndDiffersFromPassword()
    {
        await using var dbContext = CreateDbContext();
        var handler = CreateHandler(dbContext);

        await handler.Handle(CommandFor("sam@example.com"), CancellationToken.None);

        var stored = await dbContext.Users.SingleAsync();
        Assert.NotEqual(Password, stored.PasswordHash);
        Assert.True(_passwordHasher.Verify(stored.PasswordHash, Password));
    }

    // F1.AC5
    [Fact]
    public async Task F1_AC5_ResponseContainsOnlyIdAndEmailWithNoPasswordOrHash()
    {
        await using var dbContext = CreateDbContext();
        var handler = CreateHandler(dbContext);

        var response = (await handler.Handle(CommandFor("sam@example.com"), CancellationToken.None)).Response;

        var propertyNames = typeof(RegisterResponse)
            .GetProperties()
            .Select(property => property.Name)
            .OrderBy(name => name)
            .ToArray();
        Assert.Equal(new[] { "Email", "Id" }, propertyNames);
        Assert.DoesNotContain(Password, response.Email);
    }

    // F1.AC4: a unique-index violation from a racing registration is reported as email_taken.
    [Theory]
    [InlineData(2601, true)]
    [InlineData(2627, true)]
    [InlineData(50000, false)]
    public void F1_AC4_DuplicateKeyErrorNumbersAreTreatedAsEmailTaken(int sqlErrorNumber, bool expected)
    {
        Assert.Equal(expected, RegisterHandler.IsDuplicateKey(sqlErrorNumber));
    }
}
