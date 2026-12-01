using AgenceVoyage.Server.Reservations;
using AgenceVoyage.Server.Reservations.Services;
using AgenceVoyage.Server.Reservations.Simulations;

var builder = WebApplication.CreateBuilder(args);

// Adresse fixe : c'est celle que le client WPF utilise.
builder.WebHost.UseUrls("http://localhost:5080");

builder.Services.AddControllers();

// Module Réservation (Membre C)
builder.Services.AddModuleReservation();

var app = builder.Build();

// Données d'exemple pour la démonstration (voyage passé, pour tester l'historique et les avis)
await DonneesDemo.InitialiserAsync(
    app.Services.GetRequiredService<IStockageReservations>(),
    app.Services.GetRequiredService<IHorloge>());

app.MapControllers();

app.Run();
