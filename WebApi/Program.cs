using Application.Abstractions.Services;
using Application.DependencyInjection;
using Application.Features.Alerts.Jobs;
using Application.Features.FuelPrices;
using Hangfire;
using Hangfire.PostgreSql;
using Infrastructure.DependencyInjection;
using Infrastructure.Persistence.Context;
using Integration.DependencyInjection;
using Integration.Settings;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Serilog;
using System.Reflection;
using System.Security.Claims;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using WebApi.Filters;
using WebApi.Hubs;
using WebApi.Middleware;
using WebApi.Services;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    // --- CORS ---
    var allowedOrigins = builder.Configuration.GetSection("CorsSettings:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();
    builder.Services.AddCors(options =>
    {
        options.AddPolicy("AllowSpecificOrigins", policyBuilder =>
        {
            // SignalR kimlik bilgisi (token query) için AllowCredentials + açık origin listesi gerekir.
            policyBuilder.WithOrigins(allowedOrigins)
                         .AllowAnyHeader()
                         .AllowAnyMethod()
                         .AllowCredentials();
        });
    });

    // --- Serilog ---
    builder.Host.UseSerilog((context, services, configuration) => configuration
        .ReadFrom.Configuration(context.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext());

    // --- Hangfire --- (ayrı bağlantı verilmezse uygulamanın veritabanında "hangfire" şemasını kullanır)
    var hangfireConnection = builder.Configuration.GetConnectionString("HangfireConnection");
    if (string.IsNullOrWhiteSpace(hangfireConnection)) hangfireConnection = builder.Configuration.GetConnectionString("DefaultConnection");
    builder.Services.AddHangfire(config => config
        .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
        .UseSimpleAssemblyNameTypeSerializer()
        .UseRecommendedSerializerSettings()
        .UsePostgreSqlStorage(c => c.UseNpgsqlConnection(hangfireConnection)));
    builder.Services.AddHangfireServer();

    builder.Services.AddApplicationServices(builder.Configuration);
    builder.Services.AddInfrastructureServices(builder.Configuration);
    builder.Services.AddIntegrationServices(builder.Configuration);
    builder.Services.AddDistributedMemoryCache();

    // --- JWT kimlik doğrulama ---
    var jwt = builder.Configuration.GetSection(JwtSettings.SectionName).Get<JwtSettings>()
              ?? throw new InvalidOperationException("Jwt ayarları bulunamadı.");
    if (string.IsNullOrWhiteSpace(jwt.Secret) || jwt.Secret.Length < 32)
        throw new InvalidOperationException("Jwt:Secret en az 32 karakter olmalıdır.");

    builder.Services
        .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer(options =>
        {
            options.MapInboundClaims = false;
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = jwt.Issuer,
                ValidateAudience = true,
                ValidAudience = jwt.Audience,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Secret)),
                ValidateLifetime = true,
                ClockSkew = TimeSpan.FromMinutes(2),
                RoleClaimType = ClaimTypes.Role,
                NameClaimType = ClaimTypes.Name
            };
            // SignalR WebSocket bağlantısı token'ı query string ile gönderir.
            options.Events = new JwtBearerEvents
            {
                OnMessageReceived = context =>
                {
                    var accessToken = context.Request.Query["access_token"];
                    if (!string.IsNullOrEmpty(accessToken) && context.HttpContext.Request.Path.StartsWithSegments("/notification-hub"))
                        context.Token = accessToken;
                    return Task.CompletedTask;
                }
            };
        });
    builder.Services.AddAuthorization();

    // --- Giriş/kayıt uç noktalarında kaba kuvvet koruması ---
    var authPerMinute = builder.Configuration.GetValue("RateLimiting:AuthPerMinute", 10);
    builder.Services.AddRateLimiter(options =>
    {
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        options.AddPolicy("auth", httpContext => RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = authPerMinute, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
        // Hesap sorgulama: e-posta listesi taramasını yavaşlatır.
        options.AddPolicy("lookup", httpContext => RateLimitPartition.GetFixedWindowLimiter(
            httpContext.User.FindFirst("uid")?.Value ?? httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = 30, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    });

    builder.Services.AddSignalR().AddJsonProtocol(o =>
        o.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
    builder.Services.AddScoped<INotificationService, SignalRNotificationService>();

    builder.Services.AddControllers().AddJsonOptions(o =>
    {
        o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
        o.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.Never;
    });
    builder.Services.AddEndpointsApiExplorer();

    builder.Services.AddSwaggerGen(options =>
    {
        options.SwaggerDoc("v1", new OpenApiInfo { Title = "Ekskava API", Version = "v1" });
        options.CustomSchemaIds(t => t.FullName?.Replace("+", "."));

        var xmlPath = Path.Combine(AppContext.BaseDirectory, $"{Assembly.GetExecutingAssembly().GetName().Name}.xml");
        if (File.Exists(xmlPath)) options.IncludeXmlComments(xmlPath);

        options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header,
            Name = "Authorization",
            Description = "Giriş yanıtındaki token'ı yapıştırın."
        });
        options.AddSecurityRequirement(doc => new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference("Bearer", doc)] = new List<string>()
        });
    });

    builder.Services.AddTransient<GlobalExceptionHandlingMiddleware>();

    var app = builder.Build();

    if (app.Configuration.GetValue<bool>("Database:AutoMigrate"))
    {
        using var scope = app.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database.MigrateAsync();
    }

    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI();
    }
    else
    {
        app.UseHttpsRedirection();
    }

    app.UseMiddleware<GlobalExceptionHandlingMiddleware>();
    app.UseSerilogRequestLogging();

    // Canlıda React arayüzü (WebUI/dist) wwwroot içinden aynı adreste sunulur.
    app.UseDefaultFiles();
    app.UseStaticFiles(new StaticFileOptions
    {
        OnPrepareResponse = ctx => ctx.Context.Response.Headers.CacheControl =
            ctx.Context.Request.Path.StartsWithSegments("/assets") ? "public,max-age=31536000,immutable" : "no-cache"
    });
    app.UseRouting();
    app.UseCors("AllowSpecificOrigins");
    app.UseAuthentication();
    app.UseRateLimiter();
    app.UseAuthorization();

    app.MapControllers();
    app.MapHub<NotificationHub>("/notification-hub");
    if (app.Environment.IsDevelopment())
    {
        app.MapHangfireDashboard("/hangfire", new DashboardOptions
        {
            Authorization = new[] { new HangfireDashboardAuthorizationFilter() }
        });
    }
    // Sürüm, derlenen commit'i içerir; CI yayından sonra gerçekten yeni sürümün çalıştığını buradan doğrular.
    var version = Assembly.GetExecutingAssembly().GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
    app.MapGet("/health", () => Results.Ok(new { status = "ok", version }));
    app.MapFallback("/api/{**path}", () => Results.NotFound());
    app.MapFallbackToFile("index.html", new StaticFileOptions { OnPrepareResponse = ctx => ctx.Context.Response.Headers.CacheControl = "no-cache" });

    // Günlük kontroller: bakım zamanı, eksik ücret, eksik puantaj vb. (İstanbul saatiyle 07:00)
    app.Services.GetRequiredService<IRecurringJobManager>().AddOrUpdate<DailyChecksJob>(
        "daily-checks",
        job => job.RunAsync(),
        "0 7 * * *",
        new RecurringJobOptions { TimeZone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul") });

    // Günün mazot fiyatını hazırla, eksik kalan puantajları tamamla; geç açıklanan değişikliği akşam düzelt.
    app.Services.GetRequiredService<IRecurringJobManager>().AddOrUpdate<FuelPriceJob>(
        "fuel-prices",
        job => job.FillAsync(null),
        "30 0,6,12,21 * * *",
        new RecurringJobOptions { TimeZone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul") });
    // Ücretsiz sunucu boşta uyuyabilir ve saatli işi kaçırabilir: her açılışta da bir kez çalışır.
    app.Services.GetRequiredService<IBackgroundJobClient>().Schedule<FuelPriceJob>(job => job.FillAsync(null), TimeSpan.FromSeconds(20));

    app.Run();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "Host terminated unexpectedly");
    Environment.ExitCode = 1;
}
finally
{
    Log.CloseAndFlush();
}
