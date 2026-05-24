using System.Diagnostics;
using System.Text;
using FluentValidation;
using FluentValidation.AspNetCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using OpenWAMessagesApiNet.Application;
using OpenWAMessagesApiNet.Application.Interfaces;
using OpenWAMessagesApiNet.Application.Services;
using OpenWAMessagesApiNet.Infrastructure.Providers;
using OpenWAMessagesApiNet.Application.Validators;
using OpenWAMessagesApiNet.Domain.Interfaces;
using OpenWAMessagesApiNet.Infrastructure.Audit;
using OpenWAMessagesApiNet.Infrastructure.Auth;
using OpenWAMessagesApiNet.Infrastructure.Persistence.EF;
using OpenWAMessagesApiNet.Infrastructure.Persistence.EF.Repositories;
using OpenWAMessagesApiNet.Infrastructure.Persistence.EF.Seed;
using OpenWAMessagesApiNet.Infrastructure.Persistence.MongoDB;
using OpenWAMessagesApiNet.Infrastructure.Persistence.MongoDB.Repositories;
using OpenWAMessagesApiNet.Api.Middleware;
using Serilog;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    builder.Host.UseSerilog((context, services, configuration) =>
    {
        configuration.ReadFrom.Configuration(context.Configuration);
    });

    var databaseProvider = builder.Configuration.GetValue<string>("DatabaseProvider") ?? "SqlServer";

    if (databaseProvider == "MongoDB")
    {
        MongoClassMaps.Register();
        builder.Services.AddSingleton<MongoDbContext>();
        builder.Services.AddScoped<IUnitOfWork, MongoUnitOfWork>();
        builder.Services.AddScoped<IAuditLogRepository, MongoAuditLogRepository>();
    }
    else
    {
        builder.Services.AddSingleton<AuditInterceptor>();

        var connectionString = databaseProvider switch
        {
            "SqlServer" => builder.Configuration.GetConnectionString("SqlServer"),
            "MySql" => builder.Configuration.GetConnectionString("MySql"),
            "PostgreSql" => builder.Configuration.GetConnectionString("PostgreSql"),
            "SQLite" => builder.Configuration.GetConnectionString("SQLite"),
            _ => builder.Configuration.GetConnectionString("SqlServer")
        };

        builder.Services.AddDbContext<AppDbContext>((sp, options) =>
        {
            var auditInterceptor = sp.GetRequiredService<AuditInterceptor>();

            switch (databaseProvider)
            {
                case "MySql":
                    options.UseMySql(connectionString, ServerVersion.AutoDetect(connectionString));
                    break;
                case "PostgreSql":
                    options.UseNpgsql(connectionString);
                    break;
                case "SQLite":
                    options.UseSqlite(connectionString);
                    break;
                default:
                    options.UseSqlServer(connectionString);
                    break;
            }

            options.AddInterceptors(auditInterceptor);
        });

        builder.Services.AddScoped<IUnitOfWork, EFUnitOfWork>();
        builder.Services.AddScoped<IAuditLogRepository, EFAuditLogRepository>();
    }


    builder.Services.AddScoped<IUserService, UserService>();
    builder.Services.AddScoped<IMessageService, MessageService>();
    builder.Services.AddScoped<IAuthService, AuthService>();

    builder.Services.AddHttpClient<IWhatsAppProvider, OpenWAWhatsAppProvider>();
    builder.Services.AddScoped<IOpenWASessionService, OpenWASessionService>();

    builder.Services.AddAutoMapper(typeof(MappingProfile));

    builder.Services.AddFluentValidationAutoValidation();
    builder.Services.AddValidatorsFromAssemblyContaining<CreateUserValidator>();

    var jwtSettings = builder.Configuration.GetSection("JwtSettings");
    var secretKey = jwtSettings["SecretKey"]!;

    builder.Services.AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtSettings["Issuer"],
            ValidAudience = jwtSettings["Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey))
        };
    });

    builder.Services.AddCors(options =>
    {
        options.AddPolicy("Angular", policy =>
        {
            policy.WithOrigins("http://localhost:4200")
                  .AllowAnyHeader()
                  .AllowAnyMethod();
        });
    });

    builder.Services.AddControllers()
        .AddJsonOptions(options =>
        {
            options.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
        });

    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(options =>
    {
        options.SwaggerDoc("v1", new OpenApiInfo
        {
            Title = "OpenWAMessagesApiNet",
            Version = "v1",
            Description = "API for sending WhatsApp messages via OpenWA gateway"
        });

        options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
        {
            Name = "Authorization",
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header,
            Description = "Enter your JWT token"
        });

        options.AddSecurityRequirement(new OpenApiSecurityRequirement
        {
            {
                new OpenApiSecurityScheme
                {
                    Reference = new OpenApiReference
                    {
                        Type = ReferenceType.SecurityScheme,
                        Id = "Bearer"
                    }
                },
                Array.Empty<string>()
            }
        });

        var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
        var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
        if (File.Exists(xmlPath))
            options.IncludeXmlComments(xmlPath);
    });

    var app = builder.Build();

    app.UseSerilogRequestLogging();
    app.UseMiddleware<ExceptionHandlingMiddleware>();
    app.UseMiddleware<RequestLoggingMiddleware>();

    app.UseCors("Angular");

    app.UseAuthentication();
    app.UseAuthorization();

    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI();
    }

    app.MapControllers();

    if (databaseProvider != "MongoDB")
    {
        using var scope = app.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await dbContext.Database.EnsureCreatedAsync();
        await DbInitializer.InitializeAsync(app.Services);
    }

    if (app.Environment.IsDevelopment())
    {
        app.Logger.LogInformation("OpenWA Messages API started. Swagger: /swagger");

        _ = Task.Run(async () =>
        {
            await Task.Delay(3000);
            var urls = app.Urls;
            var url = urls.FirstOrDefault() ?? "http://localhost:5034";
            try
            {
                Process.Start(new ProcessStartInfo { FileName = $"{url}/swagger", UseShellExecute = true });
            }
            catch (Exception ex)
            {
                app.Logger.LogWarning("Could not open browser: {Message}", ex.Message);
            }
        });
    }

    await app.RunAsync();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}
