using AgenceVoyage.Shared.Paiements.Dtos;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace AgenceVoyage.Server.Paiements.Services;

/// <summary>
/// Crée le PDF imprimable des billets (une page par passager) avec QuestPDF.
/// Comme les clients n'ont plus l'application, le billet papier remis au guichet
/// est ce que le contrôleur scanne à la montée dans le bus.
/// </summary>
public static class BilletPdf
{
    static BilletPdf()
    {
        // Licence gratuite de QuestPDF (projets non commerciaux / petites structures)
        QuestPDF.Settings.License = LicenseType.Community;
        // Ne pas planter si une police n'a pas un caractère particulier
        QuestPDF.Settings.CheckIfAllTextGlyphsAreAvailable = false;
    }

    public static byte[] Creer(IReadOnlyCollection<BilletDto> billets)
    {
        if (billets.Count == 0)
            throw new ArgumentException("Aucun billet à imprimer.", nameof(billets));

        return Document.Create(document =>
        {
            foreach (var billet in billets)
            {
                document.Page(page =>
                {
                    page.Size(PageSizes.A5.Landscape());
                    page.Margin(28);
                    page.DefaultTextStyle(style => style.FontSize(12));

                    page.Header().Row(row =>
                    {
                        row.RelativeItem().Text("Horizon Voyages").FontSize(22).Bold().FontColor(Colors.Teal.Darken2);
                        row.AutoItem().AlignBottom().Text("Billet de voyage").FontSize(13).SemiBold();
                    });

                    page.Content().PaddingTop(16).Row(row =>
                    {
                        row.RelativeItem().Column(colonne =>
                        {
                            colonne.Spacing(8);
                            Ligne(colonne, "Passager", billet.NomPassager);
                            Ligne(colonne, "Trajet", billet.Trajet.Replace("→", "-"));
                            Ligne(colonne, "Départ", billet.DateDepart.ToString("dd/MM/yyyy 'à' HH:mm"));
                            Ligne(colonne, "Siège", billet.NumeroSiege is int n ? n.ToString() : "Sans siège (bébé)");
                            Ligne(colonne, "Réservation", billet.ReferenceReservation);
                            Ligne(colonne, "N° de billet", billet.Numero);
                        });

                        row.ConstantItem(180).AlignMiddle().Column(colonne =>
                        {
                            colonne.Item().Image(ImageQrCode.EnPng(billet.CodeQr));
                            colonne.Item().AlignCenter().Text(billet.Numero).FontSize(10);
                        });
                    });

                    page.Footer().AlignCenter()
                        .Text("Présentez ce billet au contrôleur avant de monter dans le bus. Billet valable une seule fois.")
                        .FontSize(9).Italic().FontColor(Colors.Grey.Darken1);
                });
            }
        }).GeneratePdf();
    }

    private static void Ligne(ColumnDescriptor colonne, string libelle, string valeur)
    {
        colonne.Item().Text(texte =>
        {
            texte.Span($"{libelle} : ").SemiBold();
            texte.Span(valeur);
        });
    }
}
