using AgenceVoyage.Server.Data;
using AgenceVoyage.Server.Data.Entities;
using AgenceVoyage.Server.Infrastructure;
using AgenceVoyage.Server.Services;
using AgenceVoyage.Shared;
using AgenceVoyage.Shared.Dtos;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AgenceVoyage.Tests;

// Ces tests utilisent une base SQLite en mémoire, créée puis détruite pour chaque test.
public sealed class PromotionServiceTests : IDisposable
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly AppDbContext _db;
    private readonly PromotionService _service;
    private readonly Guid _adminId;

    public PromotionServiceTests()
    {
        _connection.Open();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options;
        _db = new AppDbContext(options);
        _db.Database.EnsureCreated();

        var admin = new Employe { Nom = "Ngo", Prenom = "Mireille", Email = "admin@test.cm", Role = RoleUtilisateur.Administrateur };
        _db.Employes.Add(admin);
        _db.SaveChanges();
        _adminId = admin.Id;

        _service = new PromotionService(_db, new AuditService(_db, TimeProvider.System), TimeProvider.System);
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }

    private static SavePromotionRequest Req(string code, int percent, DateTime? start, DateTime end, bool active = true) =>
        new(code, percent, start, end, active);

    [Fact]
    public void ApplyDiscount_calcule_le_prix_apres_reduction()
    {
        Assert.Equal(8000, PromotionService.ApplyDiscount(10000, 20));
        Assert.Equal(10000, PromotionService.ApplyDiscount(10000, 0));
        Assert.Equal(0, PromotionService.ApplyDiscount(10000, 100));
    }

    [Fact]
    public async Task Un_code_actif_et_dans_ses_dates_est_valide()
    {
        await _service.CreateAsync(_adminId, Req("NOEL10", 10, DateTime.Today.AddDays(-1), DateTime.Today.AddDays(10)));

        var result = await _service.CheckCodeAsync("noel10");

        Assert.True(result.Valide);
        Assert.Equal(10, result.Pourcentage);
    }

    [Fact]
    public async Task Un_code_inactif_est_refuse()
    {
        await _service.CreateAsync(_adminId, Req("STOP", 15, null, DateTime.Today.AddDays(10), active: false));

        Assert.False((await _service.CheckCodeAsync("STOP")).Valide);
    }

    [Fact]
    public async Task Un_code_expire_est_refuse()
    {
        await _service.CreateAsync(_adminId, Req("OLD", 10, null, DateTime.Today.AddDays(-5)));

        Assert.False((await _service.CheckCodeAsync("OLD")).Valide);
    }

    [Fact]
    public async Task Un_code_inconnu_est_refuse()
    {
        Assert.False((await _service.CheckCodeAsync("NEXISTEPAS")).Valide);
    }

    [Fact]
    public async Task Un_code_en_double_est_refuse()
    {
        await _service.CreateAsync(_adminId, Req("DOUBLE", 10, null, DateTime.Today.AddDays(10)));

        await Assert.ThrowsAsync<ConflictAppException>(() =>
            _service.CreateAsync(_adminId, Req("double", 20, null, DateTime.Today.AddDays(10))));
    }

    [Fact]
    public async Task Une_reduction_superieure_a_100_est_refusee()
    {
        await Assert.ThrowsAsync<ValidationAppException>(() =>
            _service.CreateAsync(_adminId, Req("TROP", 150, null, DateTime.Today.AddDays(10))));
    }
}
