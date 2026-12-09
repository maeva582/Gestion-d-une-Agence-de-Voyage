using System.Text;
using System.Text.Json.Serialization;
using AgenceVoyage.Server.Data;
using AgenceVoyage.Server.Infrastructure;
using AgenceVoyage.Server.Paiements;
using AgenceVoyage.Server.Reservations;
using AgenceVoyage.Server.Reservations.Services;
using AgenceVoyage.Server.Reservations.Simulations;
using AgenceVoyage.Server.Security;
using AgenceVoyage.Server.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// Base de données
Directory.CreateDirectory("App_Data");
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Default")));

// Réglages des jetons
builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection("Jwt"));
var jwt = builder.Configuration.GetSection("Jwt").Get<JwtOptions>() ?? new JwtOptions();
if (jwt.SigningKey.Length < 32)
{
    throw new InvalidOperationException("Jwt:SigningKey est absente ou trop courte (32 caractères minimum).");
}

// Services
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<PasswordHasher>();
builder.Services.AddScoped<TokenService>();
builder.Services.AddScoped<AuthService>();

// Module Réservation (Membre C)
builder.Services.AddModuleReservation();

// Module Paiement / Finances (Membre D) : après C, pour remplacer ses simulations
builder.Services.AddModulePaiement(builder.Configuration, builder.Environment);

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// Authentification par jeton JWT
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    });
builder.Services.AddAuthorization();

var app = builder.Build();

app.UseMiddleware<ExceptionMiddleware>();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

// Comptes de démonstration (seulement si Seed:Enabled est vrai)
if (app.Configuration.GetValue<bool>("Seed:Enabled"))
{
    await SeedData.InitializeAsync(app.Services);
}

// Données d'exemple du module Réservation (en mémoire, en attendant les tables EF)
await DonneesDemo.InitialiserAsync(
    app.Services.GetRequiredService<IStockageReservations>(),
    app.Services.GetRequiredService<IHorloge>());

app.Run();