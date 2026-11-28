using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Scalar.AspNetCore;

using StoreX.Api.Infrastructure;
using StoreX.Api.Infrastructure.Persistence;
using StoreX.Api.Infrastructure.Persistence.Auditing;
using StoreX.Api.Infrastructure.Seeding;
using StoreX.Api.Modules.Accounting.Application;
using StoreX.Api.Modules.Accounting.Contracts;
using StoreX.Api.Modules.Accounting.Endpoints;
using StoreX.Api.Modules.Accounting.Seeding;
using StoreX.Api.Modules.Organization.Application;
using StoreX.Api.Modules.Organization.Contracts;
using StoreX.Api.Modules.Organization.Endpoints;
using StoreX.Api.Modules.Organization.Seeding;
using StoreX.Api.Modules.Parties.Application;
using StoreX.Api.Modules.Parties.Contracts;
using StoreX.Api.Modules.Parties.Endpoints;
using StoreX.Api.Modules.Parties.Seeding;
using StoreX.Api.Modules.Treasury.Application;
using StoreX.Api.Modules.Treasury.Endpoints;
using StoreX.Api.Modules.Treasury.Seeding;
using StoreX.Api.Shared;
using StoreX.Api.Infrastructure.Exceptions;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.AddHttpContextAccessor();

builder.Services.AddScoped<ICurrentUser, HttpCurrentUser>();

builder.Services.AddSingleton<IClock, SystemClock>();

// Register Seed Infrastructure
builder.Services.AddScoped<StoreXSeederRunner>();

builder.Services.AddStoreXSeeder<OrganizationSeeder>();
builder.Services.AddStoreXSeeder<AccountingSeeder>();
builder.Services.AddStoreXSeeder<PartiesSeeder>();
builder.Services.AddStoreXSeeder<TreasurySeeder>();
builder.Services.AddScoped<BranchService>();
builder.Services.AddScoped<IBranchService>(
    serviceProvider => serviceProvider.GetRequiredService<BranchService>());
builder.Services.AddScoped<IBranchLookup>(
    serviceProvider => serviceProvider.GetRequiredService<BranchService>());

// Register Accounting services
builder.Services.AddScoped<AccountService>();
builder.Services.AddScoped<IAccountService>(
    serviceProvider => serviceProvider.GetRequiredService<AccountService>());
builder.Services.AddScoped<IAccountLookup>(
    serviceProvider => serviceProvider.GetRequiredService<AccountService>());

builder.Services.AddScoped<AccountingPeriodService>();
builder.Services.AddScoped<IAccountingPeriodService>(
    serviceProvider => serviceProvider.GetRequiredService<AccountingPeriodService>());
builder.Services.AddScoped<IAccountingPeriodLookup>(
    serviceProvider => serviceProvider.GetRequiredService<AccountingPeriodService>());

builder.Services.AddScoped<IPostingService, PostingService>();
builder.Services.AddScoped<IPartyLedgerQuery, PartyLedgerQuery>();
builder.Services.AddScoped<IAccountBalanceQuery, AccountBalanceQuery>();
builder.Services.AddScoped<IAccountingReportService, AccountingReportService>();

// Register Parties services
builder.Services.AddScoped<IPartyService, PartyService>();
builder.Services.AddScoped<IPartyLookup, PartyLookup>();

// Register Treasury services
builder.Services.AddScoped<ICashboxService, CashboxService>();
builder.Services.AddScoped<IBankAccountService, BankAccountService>();
builder.Services.AddScoped<IReceiptService, ReceiptService>();
builder.Services.AddScoped<IReceiptPostingService, ReceiptPostingService>();
builder.Services.AddScoped<IPaymentService, PaymentService>();
builder.Services.AddScoped<IPaymentPostingService, PaymentPostingService>();
builder.Services.AddScoped<ICashTransferService, CashTransferService>();
builder.Services.AddScoped<ICashTransferPostingService, CashTransferPostingService>();
builder.Services.AddScoped<ITreasuryBalanceQuery, TreasuryBalanceQuery>();

// Register application services
builder.Services.AddOpenApi();

// Register Audit Infrastructure
builder.Services.AddScoped<AuditSaveChangesInterceptor>();

// Register StoreX database context
var connectionString = builder.Configuration
    .GetConnectionString("StoreX")
    ?? throw new InvalidOperationException(
        "Connection string 'StoreX' was not found.");

builder.Services.AddDbContext<StoreXDbContext>(
    (serviceProvider, options) =>
    {
        options.UseSqlServer(connectionString);

        options.AddInterceptors(
            serviceProvider.GetRequiredService<AuditSaveChangesInterceptor>());
    });

// Register Health Checks
builder.Services
    .AddHealthChecks()
    .AddDbContextCheck<StoreXDbContext>("database");

var app = builder.Build();
app.UseExceptionHandler();

// Initialize database before accepting requests.
await using (var scope = app.Services.CreateAsyncScope())
{
    var dbContext = scope.ServiceProvider
        .GetRequiredService<StoreXDbContext>();

    if (app.Environment.IsEnvironment("Testing"))
    {
        await dbContext.Database.EnsureCreatedAsync();
    }
    else
    {
        await dbContext.Database.MigrateAsync();
    }
    var seederRunner = scope.ServiceProvider
        .GetRequiredService<StoreXSeederRunner>();

    await seederRunner.SeedAllAsync();
}

app.Logger.LogInformation(
    "StoreX database initialization completed successfully.");

// Configure HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseHttpsRedirection();

// Health Check Endpoint
app.MapHealthChecks("/health");
app.MapBranchEndpoints();
app.MapAccountEndpoints();
app.MapAccountingPeriodEndpoints();
app.MapAccountingReportEndpoints();
app.MapPartyEndpoints();
app.MapPartyLedgerEndpoints();
app.MapCashboxEndpoints();
app.MapBankAccountEndpoints();
app.MapReceiptEndpoints();
app.MapPaymentEndpoints();
app.MapCashTransferEndpoints();
app.MapTreasuryBalanceEndpoints();

app.Run();

public partial class Program { }
