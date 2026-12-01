using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AgenceVoyage.Server.Migrations;

/// <inheritdoc />
public partial class _20261129130033_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Arrets",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                Nom = table.Column<string>(type: "TEXT", nullable: false),
                Ville = table.Column<string>(type: "TEXT", nullable: false),
                Latitude = table.Column<double>(type: "REAL", nullable: false),
                Longitude = table.Column<double>(type: "REAL", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Arrets", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Bus",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                Immatriculation = table.Column<string>(type: "TEXT", nullable: false),
                Type = table.Column<int>(type: "INTEGER", nullable: false),
                NbPlaces = table.Column<int>(type: "INTEGER", nullable: false),
                Etat = table.Column<int>(type: "INTEGER", nullable: false),
                KilometrageKm = table.Column<int>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Bus", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Lignes",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                Nom = table.Column<string>(type: "TEXT", nullable: false),
                DistanceKm = table.Column<int>(type: "INTEGER", nullable: false),
                DureeMinutes = table.Column<int>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Lignes", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Promotions",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                Code = table.Column<string>(type: "TEXT", nullable: false),
                Pourcentage = table.Column<int>(type: "INTEGER", nullable: false),
                DateDebut = table.Column<DateTime>(type: "TEXT", nullable: true),
                DateFin = table.Column<DateTime>(type: "TEXT", nullable: false),
                Actif = table.Column<bool>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Promotions", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Utilisateurs",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                Nom = table.Column<string>(type: "TEXT", nullable: false),
                Prenom = table.Column<string>(type: "TEXT", nullable: false),
                Email = table.Column<string>(type: "TEXT", nullable: false),
                Telephone = table.Column<string>(type: "TEXT", nullable: false),
                MotDePasseHache = table.Column<string>(type: "TEXT", nullable: false),
                Role = table.Column<int>(type: "INTEGER", nullable: false),
                Actif = table.Column<bool>(type: "INTEGER", nullable: false),
                TelephoneVerifie = table.Column<bool>(type: "INTEGER", nullable: false),
                Langue = table.Column<string>(type: "TEXT", nullable: false),
                CreeLe = table.Column<DateTime>(type: "TEXT", nullable: false),
                Discriminator = table.Column<string>(type: "TEXT", maxLength: 13, nullable: false),
                PieceIdentite = table.Column<string>(type: "TEXT", nullable: true),
                PointsFidelite = table.Column<int>(type: "INTEGER", nullable: true),
                Matricule = table.Column<string>(type: "TEXT", nullable: true),
                NumPermis = table.Column<string>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Utilisateurs", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Maintenances",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                BusId = table.Column<Guid>(type: "TEXT", nullable: false),
                Date = table.Column<DateTime>(type: "TEXT", nullable: false),
                Type = table.Column<string>(type: "TEXT", nullable: false),
                KilometrageKm = table.Column<int>(type: "INTEGER", nullable: false),
                Note = table.Column<string>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Maintenances", x => x.Id);
                table.ForeignKey(
                    name: "FK_Maintenances_Bus_BusId",
                    column: x => x.BusId,
                    principalTable: "Bus",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Sieges",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                BusId = table.Column<Guid>(type: "TEXT", nullable: false),
                Numero = table.Column<int>(type: "INTEGER", nullable: false),
                Categorie = table.Column<string>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Sieges", x => x.Id);
                table.ForeignKey(
                    name: "FK_Sieges_Bus_BusId",
                    column: x => x.BusId,
                    principalTable: "Bus",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "Escales",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                LigneId = table.Column<Guid>(type: "TEXT", nullable: false),
                ArretId = table.Column<Guid>(type: "TEXT", nullable: false),
                Ordre = table.Column<int>(type: "INTEGER", nullable: false),
                MinutesDepuisDepart = table.Column<int>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Escales", x => x.Id);
                table.ForeignKey(
                    name: "FK_Escales_Arrets_ArretId",
                    column: x => x.ArretId,
                    principalTable: "Arrets",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Escales_Lignes_LigneId",
                    column: x => x.LigneId,
                    principalTable: "Lignes",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "Tarifs",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                LigneId = table.Column<Guid>(type: "TEXT", nullable: false),
                OrdreDepart = table.Column<int>(type: "INTEGER", nullable: false),
                OrdreArrivee = table.Column<int>(type: "INTEGER", nullable: false),
                Type = table.Column<int>(type: "INTEGER", nullable: false),
                Categorie = table.Column<int>(type: "INTEGER", nullable: false),
                Prix = table.Column<int>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Tarifs", x => x.Id);
                table.ForeignKey(
                    name: "FK_Tarifs_Lignes_LigneId",
                    column: x => x.LigneId,
                    principalTable: "Lignes",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "AuditLogs",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                UtilisateurId = table.Column<Guid>(type: "TEXT", nullable: true),
                Action = table.Column<string>(type: "TEXT", nullable: false),
                Entite = table.Column<string>(type: "TEXT", nullable: false),
                EntiteId = table.Column<string>(type: "TEXT", nullable: true),
                Details = table.Column<string>(type: "TEXT", nullable: true),
                DateHeure = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AuditLogs", x => x.Id);
                table.ForeignKey(
                    name: "FK_AuditLogs_Utilisateurs_UtilisateurId",
                    column: x => x.UtilisateurId,
                    principalTable: "Utilisateurs",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Departs",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                LigneId = table.Column<Guid>(type: "TEXT", nullable: false),
                BusId = table.Column<Guid>(type: "TEXT", nullable: false),
                ChauffeurId = table.Column<Guid>(type: "TEXT", nullable: false),
                DateHeure = table.Column<DateTime>(type: "TEXT", nullable: false),
                Statut = table.Column<int>(type: "INTEGER", nullable: false),
                PlacesRestantes = table.Column<int>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Departs", x => x.Id);
                table.ForeignKey(
                    name: "FK_Departs_Bus_BusId",
                    column: x => x.BusId,
                    principalTable: "Bus",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Departs_Lignes_LigneId",
                    column: x => x.LigneId,
                    principalTable: "Lignes",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Departs_Utilisateurs_ChauffeurId",
                    column: x => x.ChauffeurId,
                    principalTable: "Utilisateurs",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Notifications",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                UtilisateurId = table.Column<Guid>(type: "TEXT", nullable: false),
                Type = table.Column<int>(type: "INTEGER", nullable: false),
                Message = table.Column<string>(type: "TEXT", nullable: false),
                DateEnvoi = table.Column<DateTime>(type: "TEXT", nullable: false),
                Lue = table.Column<bool>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Notifications", x => x.Id);
                table.ForeignKey(
                    name: "FK_Notifications_Utilisateurs_UtilisateurId",
                    column: x => x.UtilisateurId,
                    principalTable: "Utilisateurs",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "PassagersEnregistres",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                ClientId = table.Column<Guid>(type: "TEXT", nullable: false),
                Nom = table.Column<string>(type: "TEXT", nullable: false),
                Age = table.Column<int>(type: "INTEGER", nullable: false),
                PieceIdentite = table.Column<string>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PassagersEnregistres", x => x.Id);
                table.ForeignKey(
                    name: "FK_PassagersEnregistres_Utilisateurs_ClientId",
                    column: x => x.ClientId,
                    principalTable: "Utilisateurs",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "RefreshTokens",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                UtilisateurId = table.Column<Guid>(type: "TEXT", nullable: false),
                TokenHash = table.Column<string>(type: "TEXT", nullable: false),
                CreeLe = table.Column<DateTime>(type: "TEXT", nullable: false),
                ExpireLe = table.Column<DateTime>(type: "TEXT", nullable: false),
                RevoqueLe = table.Column<DateTime>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_RefreshTokens", x => x.Id);
                table.ForeignKey(
                    name: "FK_RefreshTokens_Utilisateurs_UtilisateurId",
                    column: x => x.UtilisateurId,
                    principalTable: "Utilisateurs",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "ListesAttente",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                ClientId = table.Column<Guid>(type: "TEXT", nullable: false),
                DepartId = table.Column<Guid>(type: "TEXT", nullable: false),
                DateInscription = table.Column<DateTime>(type: "TEXT", nullable: false),
                Notifie = table.Column<bool>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ListesAttente", x => x.Id);
                table.ForeignKey(
                    name: "FK_ListesAttente_Departs_DepartId",
                    column: x => x.DepartId,
                    principalTable: "Departs",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_ListesAttente_Utilisateurs_ClientId",
                    column: x => x.ClientId,
                    principalTable: "Utilisateurs",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Pannes",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                BusId = table.Column<Guid>(type: "TEXT", nullable: false),
                DepartId = table.Column<Guid>(type: "TEXT", nullable: true),
                Description = table.Column<string>(type: "TEXT", nullable: false),
                DateHeure = table.Column<DateTime>(type: "TEXT", nullable: false),
                Statut = table.Column<int>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Pannes", x => x.Id);
                table.ForeignKey(
                    name: "FK_Pannes_Bus_BusId",
                    column: x => x.BusId,
                    principalTable: "Bus",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Pannes_Departs_DepartId",
                    column: x => x.DepartId,
                    principalTable: "Departs",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Positions",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                BusId = table.Column<Guid>(type: "TEXT", nullable: false),
                DepartId = table.Column<Guid>(type: "TEXT", nullable: true),
                Latitude = table.Column<double>(type: "REAL", nullable: false),
                Longitude = table.Column<double>(type: "REAL", nullable: false),
                Horodatage = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Positions", x => x.Id);
                table.ForeignKey(
                    name: "FK_Positions_Bus_BusId",
                    column: x => x.BusId,
                    principalTable: "Bus",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Positions_Departs_DepartId",
                    column: x => x.DepartId,
                    principalTable: "Departs",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Reservations",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                Reference = table.Column<string>(type: "TEXT", nullable: false),
                ClientId = table.Column<Guid>(type: "TEXT", nullable: false),
                DepartId = table.Column<Guid>(type: "TEXT", nullable: false),
                OrdreDepart = table.Column<int>(type: "INTEGER", nullable: false),
                OrdreArrivee = table.Column<int>(type: "INTEGER", nullable: false),
                DateCreation = table.Column<DateTime>(type: "TEXT", nullable: false),
                Statut = table.Column<int>(type: "INTEGER", nullable: false),
                MontantTotal = table.Column<int>(type: "INTEGER", nullable: false),
                ExpireLe = table.Column<DateTime>(type: "TEXT", nullable: true),
                PromotionId = table.Column<Guid>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Reservations", x => x.Id);
                table.ForeignKey(
                    name: "FK_Reservations_Departs_DepartId",
                    column: x => x.DepartId,
                    principalTable: "Departs",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Reservations_Promotions_PromotionId",
                    column: x => x.PromotionId,
                    principalTable: "Promotions",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Reservations_Utilisateurs_ClientId",
                    column: x => x.ClientId,
                    principalTable: "Utilisateurs",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Avis",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                ReservationId = table.Column<Guid>(type: "TEXT", nullable: false),
                Note = table.Column<int>(type: "INTEGER", nullable: false),
                Commentaire = table.Column<string>(type: "TEXT", nullable: true),
                Date = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Avis", x => x.Id);
                table.ForeignKey(
                    name: "FK_Avis_Reservations_ReservationId",
                    column: x => x.ReservationId,
                    principalTable: "Reservations",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Paiements",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                ReservationId = table.Column<Guid>(type: "TEXT", nullable: false),
                Montant = table.Column<int>(type: "INTEGER", nullable: false),
                Mode = table.Column<int>(type: "INTEGER", nullable: false),
                Statut = table.Column<int>(type: "INTEGER", nullable: false),
                ReferenceOperateur = table.Column<string>(type: "TEXT", nullable: true),
                Date = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Paiements", x => x.Id);
                table.ForeignKey(
                    name: "FK_Paiements_Reservations_ReservationId",
                    column: x => x.ReservationId,
                    principalTable: "Reservations",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Passagers",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                ReservationId = table.Column<Guid>(type: "TEXT", nullable: false),
                DepartId = table.Column<Guid>(type: "TEXT", nullable: false),
                Nom = table.Column<string>(type: "TEXT", nullable: false),
                Age = table.Column<int>(type: "INTEGER", nullable: false),
                Categorie = table.Column<int>(type: "INTEGER", nullable: false),
                SiegeId = table.Column<Guid>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Passagers", x => x.Id);
                table.ForeignKey(
                    name: "FK_Passagers_Departs_DepartId",
                    column: x => x.DepartId,
                    principalTable: "Departs",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Passagers_Reservations_ReservationId",
                    column: x => x.ReservationId,
                    principalTable: "Reservations",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_Passagers_Sieges_SiegeId",
                    column: x => x.SiegeId,
                    principalTable: "Sieges",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Reclamations",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                ClientId = table.Column<Guid>(type: "TEXT", nullable: false),
                ReservationId = table.Column<Guid>(type: "TEXT", nullable: true),
                Objet = table.Column<string>(type: "TEXT", nullable: false),
                Message = table.Column<string>(type: "TEXT", nullable: false),
                Statut = table.Column<int>(type: "INTEGER", nullable: false),
                DateCreation = table.Column<DateTime>(type: "TEXT", nullable: false),
                Reponse = table.Column<string>(type: "TEXT", nullable: true),
                AgentId = table.Column<Guid>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Reclamations", x => x.Id);
                table.ForeignKey(
                    name: "FK_Reclamations_Reservations_ReservationId",
                    column: x => x.ReservationId,
                    principalTable: "Reservations",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Reclamations_Utilisateurs_AgentId",
                    column: x => x.AgentId,
                    principalTable: "Utilisateurs",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Reclamations_Utilisateurs_ClientId",
                    column: x => x.ClientId,
                    principalTable: "Utilisateurs",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Remboursements",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                PaiementId = table.Column<Guid>(type: "TEXT", nullable: false),
                Montant = table.Column<int>(type: "INTEGER", nullable: false),
                Motif = table.Column<string>(type: "TEXT", nullable: false),
                Statut = table.Column<int>(type: "INTEGER", nullable: false),
                Date = table.Column<DateTime>(type: "TEXT", nullable: false),
                ValideParId = table.Column<Guid>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Remboursements", x => x.Id);
                table.ForeignKey(
                    name: "FK_Remboursements_Paiements_PaiementId",
                    column: x => x.PaiementId,
                    principalTable: "Paiements",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Remboursements_Utilisateurs_ValideParId",
                    column: x => x.ValideParId,
                    principalTable: "Utilisateurs",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Bagages",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                PassagerId = table.Column<Guid>(type: "TEXT", nullable: false),
                Type = table.Column<int>(type: "INTEGER", nullable: false),
                PoidsDeclareKg = table.Column<double>(type: "REAL", nullable: false),
                PoidsReelKg = table.Column<double>(type: "REAL", nullable: true),
                Supplement = table.Column<int>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Bagages", x => x.Id);
                table.ForeignKey(
                    name: "FK_Bagages_Passagers_PassagerId",
                    column: x => x.PassagerId,
                    principalTable: "Passagers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "Billets",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                PassagerId = table.Column<Guid>(type: "TEXT", nullable: false),
                Numero = table.Column<string>(type: "TEXT", nullable: false),
                CodeQr = table.Column<string>(type: "TEXT", nullable: false),
                Statut = table.Column<int>(type: "INTEGER", nullable: false),
                ValideParId = table.Column<Guid>(type: "TEXT", nullable: true),
                ValideLe = table.Column<DateTime>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Billets", x => x.Id);
                table.ForeignKey(
                    name: "FK_Billets_Passagers_PassagerId",
                    column: x => x.PassagerId,
                    principalTable: "Passagers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_Billets_Utilisateurs_ValideParId",
                    column: x => x.ValideParId,
                    principalTable: "Utilisateurs",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_AuditLogs_UtilisateurId",
            table: "AuditLogs",
            column: "UtilisateurId");

        migrationBuilder.CreateIndex(
            name: "IX_Avis_ReservationId",
            table: "Avis",
            column: "ReservationId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Bagages_PassagerId",
            table: "Bagages",
            column: "PassagerId");

        migrationBuilder.CreateIndex(
            name: "IX_Billets_Numero",
            table: "Billets",
            column: "Numero",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Billets_PassagerId",
            table: "Billets",
            column: "PassagerId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Billets_ValideParId",
            table: "Billets",
            column: "ValideParId");

        migrationBuilder.CreateIndex(
            name: "IX_Bus_Immatriculation",
            table: "Bus",
            column: "Immatriculation",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Departs_BusId",
            table: "Departs",
            column: "BusId");

        migrationBuilder.CreateIndex(
            name: "IX_Departs_ChauffeurId",
            table: "Departs",
            column: "ChauffeurId");

        migrationBuilder.CreateIndex(
            name: "IX_Departs_LigneId",
            table: "Departs",
            column: "LigneId");

        migrationBuilder.CreateIndex(
            name: "IX_Escales_ArretId",
            table: "Escales",
            column: "ArretId");

        migrationBuilder.CreateIndex(
            name: "IX_Escales_LigneId_Ordre",
            table: "Escales",
            columns: new[] { "LigneId", "Ordre" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_ListesAttente_ClientId",
            table: "ListesAttente",
            column: "ClientId");

        migrationBuilder.CreateIndex(
            name: "IX_ListesAttente_DepartId",
            table: "ListesAttente",
            column: "DepartId");

        migrationBuilder.CreateIndex(
            name: "IX_Maintenances_BusId",
            table: "Maintenances",
            column: "BusId");

        migrationBuilder.CreateIndex(
            name: "IX_Notifications_UtilisateurId",
            table: "Notifications",
            column: "UtilisateurId");

        migrationBuilder.CreateIndex(
            name: "IX_Paiements_ReservationId",
            table: "Paiements",
            column: "ReservationId");

        migrationBuilder.CreateIndex(
            name: "IX_Pannes_BusId",
            table: "Pannes",
            column: "BusId");

        migrationBuilder.CreateIndex(
            name: "IX_Pannes_DepartId",
            table: "Pannes",
            column: "DepartId");

        migrationBuilder.CreateIndex(
            name: "IX_Passagers_DepartId_SiegeId",
            table: "Passagers",
            columns: new[] { "DepartId", "SiegeId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Passagers_ReservationId",
            table: "Passagers",
            column: "ReservationId");

        migrationBuilder.CreateIndex(
            name: "IX_Passagers_SiegeId",
            table: "Passagers",
            column: "SiegeId");

        migrationBuilder.CreateIndex(
            name: "IX_PassagersEnregistres_ClientId",
            table: "PassagersEnregistres",
            column: "ClientId");

        migrationBuilder.CreateIndex(
            name: "IX_Positions_BusId",
            table: "Positions",
            column: "BusId");

        migrationBuilder.CreateIndex(
            name: "IX_Positions_DepartId",
            table: "Positions",
            column: "DepartId");

        migrationBuilder.CreateIndex(
            name: "IX_Promotions_Code",
            table: "Promotions",
            column: "Code",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Reclamations_AgentId",
            table: "Reclamations",
            column: "AgentId");

        migrationBuilder.CreateIndex(
            name: "IX_Reclamations_ClientId",
            table: "Reclamations",
            column: "ClientId");

        migrationBuilder.CreateIndex(
            name: "IX_Reclamations_ReservationId",
            table: "Reclamations",
            column: "ReservationId");

        migrationBuilder.CreateIndex(
            name: "IX_RefreshTokens_TokenHash",
            table: "RefreshTokens",
            column: "TokenHash");

        migrationBuilder.CreateIndex(
            name: "IX_RefreshTokens_UtilisateurId",
            table: "RefreshTokens",
            column: "UtilisateurId");

        migrationBuilder.CreateIndex(
            name: "IX_Remboursements_PaiementId",
            table: "Remboursements",
            column: "PaiementId");

        migrationBuilder.CreateIndex(
            name: "IX_Remboursements_ValideParId",
            table: "Remboursements",
            column: "ValideParId");

        migrationBuilder.CreateIndex(
            name: "IX_Reservations_ClientId",
            table: "Reservations",
            column: "ClientId");

        migrationBuilder.CreateIndex(
            name: "IX_Reservations_DepartId",
            table: "Reservations",
            column: "DepartId");

        migrationBuilder.CreateIndex(
            name: "IX_Reservations_PromotionId",
            table: "Reservations",
            column: "PromotionId");

        migrationBuilder.CreateIndex(
            name: "IX_Reservations_Reference",
            table: "Reservations",
            column: "Reference",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Sieges_BusId_Numero",
            table: "Sieges",
            columns: new[] { "BusId", "Numero" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Tarifs_LigneId",
            table: "Tarifs",
            column: "LigneId");

        migrationBuilder.CreateIndex(
            name: "IX_Utilisateurs_Email",
            table: "Utilisateurs",
            column: "Email",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "AuditLogs");

        migrationBuilder.DropTable(
            name: "Avis");

        migrationBuilder.DropTable(
            name: "Bagages");

        migrationBuilder.DropTable(
            name: "Billets");

        migrationBuilder.DropTable(
            name: "Escales");

        migrationBuilder.DropTable(
            name: "ListesAttente");

        migrationBuilder.DropTable(
            name: "Maintenances");

        migrationBuilder.DropTable(
            name: "Notifications");

        migrationBuilder.DropTable(
            name: "Pannes");

        migrationBuilder.DropTable(
            name: "PassagersEnregistres");

        migrationBuilder.DropTable(
            name: "Positions");

        migrationBuilder.DropTable(
            name: "Reclamations");

        migrationBuilder.DropTable(
            name: "RefreshTokens");

        migrationBuilder.DropTable(
            name: "Remboursements");

        migrationBuilder.DropTable(
            name: "Tarifs");

        migrationBuilder.DropTable(
            name: "Passagers");

        migrationBuilder.DropTable(
            name: "Arrets");

        migrationBuilder.DropTable(
            name: "Paiements");

        migrationBuilder.DropTable(
            name: "Sieges");

        migrationBuilder.DropTable(
            name: "Reservations");

        migrationBuilder.DropTable(
            name: "Departs");

        migrationBuilder.DropTable(
            name: "Promotions");

        migrationBuilder.DropTable(
            name: "Bus");

        migrationBuilder.DropTable(
            name: "Lignes");

        migrationBuilder.DropTable(
            name: "Utilisateurs");
    }
}
