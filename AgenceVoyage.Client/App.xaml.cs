using System.Windows;
using System.Windows.Markup;

namespace AgenceVoyage.Client;

public partial class App : Application
{
    /// <summary>Adresse du serveur API (AgenceVoyage.Server). Doit correspondre à celle de Program.cs du serveur.</summary>
    public const string AdresseServeur = "http://localhost:5080/";

    public App()
    {
        // Dates, calendrier et nombres affichés à la française
        FrameworkElement.LanguageProperty.OverrideMetadata(
            typeof(FrameworkElement),
            new FrameworkPropertyMetadata(XmlLanguage.GetLanguage("fr-FR")));
    }
}
