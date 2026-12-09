using System.Windows;
using System.Windows.Input;

namespace AgenceVoyage.Client.ViewModels;

/// <summary>Commande simple : un bouton appelle une action du ViewModel.</summary>
public class RelayCommand : ICommand
{
    private readonly Action<object?> _executer;
    private readonly Func<object?, bool>? _peutExecuter;

    public RelayCommand(Action executer, Func<bool>? peutExecuter = null)
        : this(_ => executer(), peutExecuter is null ? null : _ => peutExecuter())
    {
    }

    public RelayCommand(Action<object?> executer, Func<object?, bool>? peutExecuter = null)
    {
        _executer = executer;
        _peutExecuter = peutExecuter;
    }

    public event EventHandler? CanExecuteChanged
    {
        add => CommandManager.RequerySuggested += value;
        remove => CommandManager.RequerySuggested -= value;
    }

    public bool CanExecute(object? parametre) => _peutExecuter?.Invoke(parametre) ?? true;

    public void Execute(object? parametre) => _executer(parametre);
}

/// <summary>Commande dont l'action est asynchrone (appel au serveur). Évite les doubles clics.</summary>
public class AsyncRelayCommand : ICommand
{
    private readonly Func<object?, Task> _executer;
    private readonly Func<object?, bool>? _peutExecuter;
    private bool _enCours;

    public AsyncRelayCommand(Func<Task> executer, Func<bool>? peutExecuter = null)
        : this(_ => executer(), peutExecuter is null ? null : _ => peutExecuter())
    {
    }

    public AsyncRelayCommand(Func<object?, Task> executer, Func<object?, bool>? peutExecuter = null)
    {
        _executer = executer;
        _peutExecuter = peutExecuter;
    }

    public event EventHandler? CanExecuteChanged
    {
        add => CommandManager.RequerySuggested += value;
        remove => CommandManager.RequerySuggested -= value;
    }

    public bool CanExecute(object? parametre) => !_enCours && (_peutExecuter?.Invoke(parametre) ?? true);

    public async void Execute(object? parametre)
    {
        if (!CanExecute(parametre))
            return;

        _enCours = true;
        CommandManager.InvalidateRequerySuggested();

        try
        {
            await _executer(parametre);
        }
        catch (Exception ex)
        {
            // Dernier filet de sécurité : les ViewModels gèrent leurs erreurs eux-mêmes
            MessageBox.Show(ex.Message, "Erreur", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        finally
        {
            _enCours = false;
            CommandManager.InvalidateRequerySuggested();
        }
    }
}
