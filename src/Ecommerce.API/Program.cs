using Ecommerce.Application.Customers;
using Ecommerce.API.Configuration;
using Ecommerce.Application.Carts;
using Ecommerce.Application.SheinRequests;
using Ecommerce.Application.Orders;
using Ecommerce.API.Security;
using Ecommerce.Infrastructure;
using Ecommerce.API;
using Microsoft.AspNetCore.Localization;
using Ecommerce.API.Authorization;
using Microsoft.AspNetCore.Authorization;
using Ecommerce.API.Documentation;
using Ecommerce.API.Logging;
using Ecommerce.Infrastructure.Logging;
using Ecommerce.Application.Catalog;
using Ecommerce.Application.Identity;
using Microsoft.OpenApi;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Ecommerce.Infrastructure.Data.Seeders;

var builder = WebApplication.CreateBuilder(args);

var logDirectory = Path.Combine(builder.Environment.ContentRootPath, "logs");
builder.Logging.AddProvider(new DailyFileLoggerProvider(logDirectory));
builder.Logging.AddFilter<DailyFileLoggerProvider>((category, level) =>
    level >= LogLevel.Error ||
    (category == typeof(RequestFailureLoggingMiddleware).FullName && level >= LogLevel.Warning));

builder.Services.AddLocalization(options => options.ResourcesPath = "Resources");
builder.Services.AddControllers(options => options.Filters.Add<Ecommerce.API.Filters.ConcurrencyConflictFilter>())
    // Enums (e.g. SHEIN request status) are sent and received as names such as "Quoted".
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter()))
    // Validation errors use the same shape as every other error: {code, message, traceId, errors:[{field, message}]}.
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = Ecommerce.API.Errors.ValidationErrors.Response;
        // No ProblemDetails bodies for 404/415 etc.; the status-code page writes the shared error shape instead.
        options.SuppressMapClientErrors = true;
    })
    .AddDataAnnotationsLocalization(options =>
        options.DataAnnotationLocalizerProvider = (_, factory) => factory.Create(typeof(SharedResource)));
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter()));
builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    // English unless the request asks for Arabic with Accept-Language: ar (user decision 2026-11-24).
    options.SetDefaultCulture("en").AddSupportedCultures("en", "ar").AddSupportedUICultures("en", "ar");
    options.RequestCultureProviders = [new AcceptLanguageHeaderRequestCultureProvider()];
    options.ApplyCurrentCultureToResponseHeaders = true;
});
builder.Services.AddSingleton<Microsoft.Extensions.Options.IConfigureOptions<Microsoft.AspNetCore.Mvc.MvcOptions>,
    Ecommerce.API.Errors.LocalizedBindingMessages>();
builder.Services.AddOpenApi(options =>
{
    options.OpenApiVersion = OpenApiSpecVersion.OpenApi3_0;
    options.AddDocumentTransformer<ApiDocumentTransformer>();
    options.AddOperationTransformer<ApiOperationTransformer>();
    options.AddSchemaTransformer<ApiSchemaTransformer>();
});

builder.Services.AddInfrastructure(builder.Configuration);
var jwtSettings = JwtTokens.Settings(builder.Configuration);
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtSettings.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtSettings.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = jwtSettings.Key,
            ValidateLifetime = true,
            RequireExpirationTime = true,
            RequireSignedTokens = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            NameClaimType = System.Security.Claims.ClaimTypes.Name,
            RoleClaimType = System.Security.Claims.ClaimTypes.Role
        };
    });
builder.Services.AddSingleton<JwtTokens>();
builder.Services.AddSingleton(new SheinDepositPolicy(SheinDepositConfiguration.Read(builder.Configuration)));
builder.Services.AddScoped<CatalogService>();
builder.Services.AddScoped<ProductOptionsService>();
builder.Services.AddScoped<CompanyOffersService>();
var outOfStockVisibleDays = builder.Configuration.GetValue("Storefront:OutOfStockVisibleDays", 7);
if (outOfStockVisibleDays < 0)
    throw new InvalidOperationException("Storefront:OutOfStockVisibleDays must be zero or more.");
builder.Services.AddSingleton(new StorefrontSettings(TimeSpan.FromDays(outOfStockVisibleDays)));
builder.Services.AddScoped<StorefrontService>();
builder.Services.AddScoped<CartService>();
builder.Services.AddScoped<AddressService>();
builder.Services.AddScoped<SheinCountriesService>();
builder.Services.AddScoped<SheinRequestsService>();
builder.Services.AddScoped<SheinBatchesService>();
builder.Services.AddScoped<OrderNotifier>();
builder.Services.AddScoped<OrdersService>();
builder.Services.AddRequestLimits();
builder.Services.AddScoped<Ecommerce.Application.Security.RateLimitSettingsService>();
builder.Services.AddSingleton(new Ecommerce.Application.Chat.ChatSettings(
    builder.Configuration.GetValue("Chat:WhatsAppOnAdminReply", false)));
builder.Services.AddScoped<Ecommerce.Application.Chat.ChatService>();
builder.Services.AddScoped<Ecommerce.Application.Delivery.DeliveryService>();
builder.Services.AddScoped<AdminOrdersService>();
builder.Services.AddScoped<CompanyOrderPartsService>();
builder.Services.AddScoped<NotificationsService>();
builder.Services.AddHostedService<LateOrderPartsMonitor>();
builder.Services.AddScoped<AccountService>();
builder.Services.AddScoped<UsersService>();
builder.Services.AddScoped<CompanyMembershipService>();
builder.Services.AddScoped<RoleService>();
builder.Services.AddAuthorization(options => options.AddPolicy("CurrentAdmin", policy =>
    policy.RequireAuthenticatedUser().AddRequirements(new CurrentAdminRequirement())));
builder.Services.AddAuthorization(options => options.AddPolicy("CurrentCompany", policy =>
    policy.RequireAuthenticatedUser().AddRequirements(new CurrentCompanyRequirement())));
builder.Services.AddAuthorization(options => options.AddPolicy("CurrentCustomer", policy =>
    policy.RequireAuthenticatedUser().AddRequirements(new CurrentCustomerRequirement())));
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IAuthorizationHandler, CurrentAdminHandler>();
builder.Services.AddScoped<IAuthorizationHandler, CurrentCompanyHandler>();
builder.Services.AddScoped<IAuthorizationHandler, CurrentCustomerHandler>();

builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        policy
            .AllowAnyHeader()
            .AllowAnyMethod()
            .SetIsOriginAllowed(_ => true)
            // Browsers hide other response headers from frontend code on another origin.
            .WithExposedHeaders("X-Total-Count", "X-Did-You-Mean", "X-Trace-Id", "Retry-After");
    });
});

var app = builder.Build();
if (args.Contains("--bootstrap-admin", StringComparer.OrdinalIgnoreCase))
{
    var adminName = builder.Configuration["BootstrapAdmin:FullName"];
    var adminEmail = builder.Configuration["BootstrapAdmin:Email"];
    var adminPassword = builder.Configuration["BootstrapAdmin:Password"];
    if (string.IsNullOrWhiteSpace(adminName) || string.IsNullOrWhiteSpace(adminEmail) ||
        string.IsNullOrWhiteSpace(adminPassword))
        throw new InvalidOperationException("Set BootstrapAdmin:FullName, Email and Password before using --bootstrap-admin.");
    await app.Services.BootstrapAdminAsync(adminName, adminEmail, adminPassword);
    return;
}
if (args.Contains("--seed-demo", StringComparer.OrdinalIgnoreCase))
{
    if (!app.Environment.IsDevelopment())
        throw new InvalidOperationException("Demo data can only be seeded in Development.");
    var demoPassword = builder.Configuration["DemoData:Password"];
    if (string.IsNullOrWhiteSpace(demoPassword))
        throw new InvalidOperationException("Set DemoData:Password before using --seed-demo.");
    await app.Services.SeedDemoAsync(demoPassword);
    return;
}
// Hosted servers without a console set Database:MigrateOnStartup=true so the schema is created on first start.
await app.Services.InitializeInfrastructureAsync(builder.Configuration.GetValue("Database:MigrateOnStartup", false));
// Load the Admin's request limits into memory; defaults stay in place if the database is not ready yet.
await using (var scope = app.Services.CreateAsyncScope())
{
    try { await scope.ServiceProvider.GetRequiredService<Ecommerce.Application.Security.RateLimitSettingsService>().LoadAsync(default); }
    catch (Exception e) { app.Logger.LogError(e, "Could not load rate limit settings; using defaults."); }
}

// First, so every error body (including 401/403/404/500 pages) uses the request language.
app.UseRequestLocalization();
app.UseExceptionHandler(errors => errors.Run(Ecommerce.API.Errors.ApiErrors.ServerErrorAsync));
// Responses without a body (401, 403, unknown route, wrong method/content type) get the same error shape.
app.UseStatusCodePages(context => Ecommerce.API.Errors.ApiErrors.StatusCodePageAsync(context.HttpContext));
app.UseMiddleware<RequestFailureLoggingMiddleware>();

// Swagger is on in Development, or on a shared test server when Swagger:Enabled=true.
if (app.Environment.IsDevelopment() || builder.Configuration.GetValue("Swagger:Enabled", false))
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("../openapi/v1.json", "Ecommerce API v1");
        options.DocumentTitle = "Ecommerce API — Frontend Reference";
        options.DisplayRequestDuration();
    });
    // Opening the site root shows Swagger instead of a not_found error.
    app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();
}

app.UseHttpsRedirection();
// Uploaded files (product images) are served read-only from the uploads folder at /uploads. Only image types are
// served; names are random and never reused, so browsers may cache them for a long time.
var uploads = app.Services.GetRequiredService<Ecommerce.Infrastructure.Files.FileStorageOptions>();
Directory.CreateDirectory(uploads.RootPath);
var imageTypes = new Microsoft.AspNetCore.StaticFiles.FileExtensionContentTypeProvider(new Dictionary<string, string>
{
    [".jpg"] = "image/jpeg", [".png"] = "image/png", [".webp"] = "image/webp"
});
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(uploads.RootPath),
    RequestPath = uploads.RequestPath,
    ContentTypeProvider = imageTypes,
    ServeUnknownFileTypes = false,
    OnPrepareResponse = file =>
    {
        file.Context.Response.Headers.XContentTypeOptions = "nosniff";
        file.Context.Response.Headers.CacheControl = "public, max-age=31536000, immutable";
    }
});
app.UseCors("Frontend");
app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();

app.MapControllers();

app.Run();
