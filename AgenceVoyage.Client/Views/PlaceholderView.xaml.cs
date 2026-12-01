using System.Windows.Controls;

namespace AgenceVoyage.Client.Views;

// Écran provisoire : chaque membre le remplace par son vrai écran dans le fichier *Screens.cs de son module.
public partial class PlaceholderView : UserControl
{
    public PlaceholderView(string title, string module)
    {
        InitializeComponent();
        TitleText.Text = title;
        InfoText.Text = $"Cet écran est en construction ({module}).";
    }
}