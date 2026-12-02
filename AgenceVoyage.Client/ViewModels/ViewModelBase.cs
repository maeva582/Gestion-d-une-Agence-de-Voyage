using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace AgenceVoyage.Client.ViewModels;

/// <summary>Base de tous les ViewModels : prévient l'écran quand une propriété change.</summary>
public abstract class ViewModelBase : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged([CallerMemberName] string? nom = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nom));

    protected bool SetProperty<T>(ref T champ, T valeur, [CallerMemberName] string? nom = null)
    {
        if (EqualityComparer<T>.Default.Equals(champ, valeur))
            return false;

        champ = valeur;
        OnPropertyChanged(nom);
        return true;
    }
}

/// <summary>Une page du menu : elle charge ses données quand elle s'affiche.</summary>
public interface IPage
{
    Task ChargerAsync();
}
