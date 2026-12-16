using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using RouteFlow.API.Errors;
using RouteFlow.API.Security;
using RouteFlow.Application;
using Microsoft.EntityFrameworkCore;
using RouteFlow.Infrastructure;
using RouteFlow.Infrastructure.Identity;

var builder = WebApplication.CreateBuilder(args);
builder.Host.UseDefaultServiceProvider(options =>
{
    options.ValidateScopes = true;
    options.ValidateOnBuild = true;
});
builder.Services.AddControllers().AddJsonOptions(options =>
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)));
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddOptions<JwtSettings>().BindConfiguration("Jwt")
    .Validate(settings => settings.IsValid(), "Invalid JWT settings. Configure issuer, audience, lifetime and a base64 signing key (32-128 bytes).")
    .ValidateOnStart();
builder.Services.AddScoped<TokenService>();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<IOptions<JwtSettings>>((options, settings) =>
    {
        var jwt = settings.Value;
        options.MapInboundClaims = false;
        options.IncludeErrorDetails = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true, IssuerSigningKey = jwt.SigningKey(),
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            ValidateIssuer = true, ValidIssuer = jwt.Issuer,
            ValidateAudience = true, ValidAudience = jwt.Audience,
            ValidateLifetime = true, ClockSkew = TimeSpan.Zero,
            NameClaimType = "sub", RoleClaimType = "role"
        };
        options.Events.OnTokenValidated = TokenService.ValidateAccountAsync;
    });
builder.Services.AddAuthorization();
builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy.WithOrigins(
    builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? []).AllowAnyMethod().AllowAnyHeader()));
builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, _, _) =>
    {
        document.Components ??= new();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
            { Type = SecuritySchemeType.Http, Scheme = "bearer", BearerFormat = "JWT" };
        return Task.CompletedTask;
    });
    options.AddOperationTransformer((operation, context, _) =>
    {
        var metadata = context.Description.ActionDescriptor.EndpointMetadata;
        if (metadata.OfType<IAuthorizeData>().Any() && !metadata.OfType<IAllowAnonymous>().Any())
        {
            operation.Security = [new OpenApiSecurityRequirement
                { [new OpenApiSecuritySchemeReference("Bearer", context.Document)] = [] }];
        }
        return Task.CompletedTask;
    });
});

var app = builder.Build();

// Local operator command, invoked via Docker stdin. Never exposed as an HTTP action.
if (args is ["--create-recovery-admin"])
{
    var email = Console.ReadLine();
    var password = Console.ReadLine();
    if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password))
        throw new InvalidOperationException("Recovery requires an unused email and a password on stdin.");
    await using var scope = app.Services.CreateAsyncScope();
    var directory = scope.ServiceProvider.GetRequiredService<RouteFlow.Application.Users.IUserDirectory>();
    await directory.CreateAsync(new(email, "Recovery", "Administrator",
        RouteFlow.Domain.Users.UserRole.Administrator, password), CancellationToken.None);
    Console.WriteLine("Recovery administrator created.");
    return;
}

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseHttpsRedirection();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("OpenApi:Enabled"))
    app.MapOpenApi();
app.MapControllers();

if (app.Configuration.GetValue<bool>("Database:Migrate"))
{
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database.MigrateAsync();
}
app.MapGet("/health", async (ApplicationDbContext db, CancellationToken ct) =>
    await db.Database.CanConnectAsync(ct) ? Results.Ok() : Results.StatusCode(503));
var bootstrap = app.Configuration.GetSection("BootstrapAdmin");
if (bootstrap.Exists())
{
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<AdminBootstrap>()
        .InitializeAsync(bootstrap, app.Lifetime.ApplicationStopping);
}
await app.RunAsync();
