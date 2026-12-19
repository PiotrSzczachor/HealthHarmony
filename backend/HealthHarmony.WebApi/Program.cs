using HealthHarmony.Addresses.Interfaces;
using HealthHarmony.Addresses.Services;
using HealthHarmony.Auth.Interfaces;
using HealthHarmony.Models.Auth.Entities;
using HealthHarmony.Auth.Services;
using HealthHarmony.Clinics.Interfaces;
using HealthHarmony.Clinics.Services;
using HealthHarmony.Doctors.Interfaces;
using HealthHarmony.Doctors.Services;
using HealthHarmony.SQL;
using HealthHarmony.SQLRepository.Implementation;
using HealthHarmony.SQLRepository.Interfaces;
using HealthHarmony.WebApi.Middlewares;
using HealthHarmony.WebApi.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Text;
using System.Text.Json.Serialization;
using HealthHarmony.Visits.Interfaces;
using HealthHarmony.Visits.Services;
using HealthHarmony.Common.Helpers;
using HealthHarmony.Common.Email;
using HealthHarmony.Common.Services;
using System.Security.Claims;
using HealthHarmony.Documents.Services;
using HealthHarmony.Documents.Interfaces;

var builder = WebApplication.CreateBuilder(args);

// Use the host configuration (appsettings.json, appsettings.{Environment}.json, user secrets,
// environment variables, command line) so it can be overridden, e.g. by WebApplicationFactory in tests.
IConfiguration configuration = builder.Configuration;

builder.Services.AddControllers().AddJsonOptions(options =>
{
    options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
    options.JsonSerializerOptions.WriteIndented = true;
    options.JsonSerializerOptions.Converters.Add(new TimeOnlyJsonConverter());
});

// Add services to the container.

//builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
    {
        options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
        {
            Scheme = "Bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header,
            Name = "Authorization",
            Description = "Bearer Authentication with JWT Token",
            Type = SecuritySchemeType.Http
        });
        options.AddSecurityRequirement(new OpenApiSecurityRequirement
            {
                {
                    new OpenApiSecurityScheme
                    {
                        Reference = new OpenApiReference
                        {
                            Id = "Bearer",
                            Type = ReferenceType.SecurityScheme
                        }
                    },
                    new List<string>()
                }
            });
    });

builder.Services.AddEntityFrameworkNpgsql().AddDbContext<HealthHarmonyContext>(opt =>
        opt.UseNpgsql(builder.Configuration.GetConnectionString("Local")));
builder.Services.AddIdentity<User, IdentityRole>()
                .AddEntityFrameworkStores<HealthHarmonyContext>()
                .AddDefaultTokenProviders();

builder.Services.AddScoped<IRepository, Repository>();
builder.Services.AddScoped<IAuthService, AuthService>();
if (string.IsNullOrWhiteSpace(configuration["Geoapify:Key"]))
{
    // No API key configured (dev/test/agent sandbox) - use offline stub instead of calling Geoapify.
    builder.Services.AddScoped<IAddressesService, StubAddressesService>();
}
else
{
    builder.Services.AddScoped<IAddressesService, AddressesService>();
}
builder.Services.AddScoped<IClinicsService, ClinicsService>();
builder.Services.AddScoped<IDoctorsService, DoctrosService>();
builder.Services.AddScoped<IVisitsService, VisitsService>();
builder.Services.AddScoped<IDocumentsService, DocumentsService>();
builder.Services.AddScoped<SeedService>();
builder.Services.AddScoped<DevSeedService>();

builder.Services.Configure<EmailSettings>(configuration.GetSection(EmailSettings.SectionName));
if (string.Equals(configuration["Email:Provider"], "Smtp", StringComparison.OrdinalIgnoreCase))
{
    builder.Services.AddScoped<IEmailSender, SmtpEmailSender>();
}
else
{
    // Default: emails are only written to the log, nothing leaves the machine.
    builder.Services.AddScoped<IEmailSender, LoggingEmailSender>();
}

builder.Services.AddAutoMapper(AppDomain.CurrentDomain.GetAssemblies());
builder.Services.AddAuthentication(opt => {
    opt.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    opt.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})  
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = configuration.GetSection("JWT:ValidIssuer").Value,
            ValidAudience = configuration.GetSection("JWT:ValidAudience").Value,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(configuration.GetSection("JWT:Secret").Value)),
            RoleClaimType = ClaimTypes.Role
        };
    });

var app = builder.Build();
AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    if (configuration.GetValue<bool>("Database:ApplyMigrationsOnStartup"))
    {
        await services.GetRequiredService<HealthHarmonyContext>().Database.MigrateAsync();
    }
    var seedService = services.GetRequiredService<SeedService>();
    await seedService.SeedData();
    if (configuration.GetValue<bool>("Database:SeedDemoData"))
    {
        var devSeedService = services.GetRequiredService<DevSeedService>();
        await devSeedService.SeedDemoDataAsync();
    }
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors(x => x
           .AllowAnyMethod()
           .AllowAnyHeader()
           .AllowCredentials()
           .SetIsOriginAllowed(origin => true));


app.UseHttpsRedirection();

app.UseAuthentication();

app.UseAuthorization();

app.UseDeveloperExceptionPage();

app.UseMiddleware<ExceptionHandlerMiddleware>();

app.MapControllers();

app.Run();

// Exposes the implicit Program class to integration tests (WebApplicationFactory<Program>).
public partial class Program { }
