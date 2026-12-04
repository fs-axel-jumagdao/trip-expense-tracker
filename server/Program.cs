using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Serilog;
using TripExpenseTracker.Api.Common.Auth;
using TripExpenseTracker.Api.Features.Auth.Login;
using TripExpenseTracker.Api.Features.Auth.Logout;
using TripExpenseTracker.Api.Features.Auth.Register;
using TripExpenseTracker.Api.Features.Trips;
using TripExpenseTracker.Api.Features.Trips.TripDeletion;
using TripExpenseTracker.Api.Infrastructure;
using TripExpenseTracker.Api.Persistence;

var builder = WebApplication.CreateBuilder(args);

// Structured logging through Serilog only (no print or console statements in feature code).
builder.Host.UseSerilog((context, configuration) =>
    configuration
        .ReadFrom.Configuration(context.Configuration)
        .WriteTo.Console());

// Feature handlers (MediatR) and their validators (FluentValidation), found by assembly.
builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(Program).Assembly));
builder.Services.AddValidatorsFromAssembly(typeof(Program).Assembly);

// EF Core against SQL Server. The connection string comes from the environment, never from code.
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Password hashing for registration and login (F1.T4).
builder.Services.AddScoped<IPasswordHasherService, PasswordHasherService>();
builder.Services.AddScoped<SessionTokenIssuer>();

// Session expiry and the guard for trip requests (F1.T8, F1.T9). Trip endpoints attach SessionGuardFilter in F2 to F6.
builder.Services.AddSingleton<IClock, SystemClock>();
builder.Services.AddScoped<SessionExpiryRule>();
builder.Services.AddScoped<SessionGuardFilter>();

// Trip deletion runs every registered ITripChildDeleter (none until F3 to F6). F2.AC7.
builder.Services.AddScoped<ITripDeletionService, TripDeletionService>();

// Centralized error handling: no stack traces reach the client.
builder.Services.AddProblemDetails();

var app = builder.Build();

app.UseExceptionHandler();
app.UseSerilogRequestLogging();

app.UseHttpsRedirection();

RegisterEndpoint.Map(app);
LoginEndpoint.Map(app);
LogoutEndpoint.Map(app);
TripEndpoints.Map(app);

app.Run();

// Exposed for the test project.
public partial class Program { }
