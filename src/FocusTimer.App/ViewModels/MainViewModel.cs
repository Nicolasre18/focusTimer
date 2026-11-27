using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FocusTimer.App.Models;

namespace FocusTimer.App.ViewModels;

public sealed partial class MainViewModel : ObservableObject
{
    private object _currentViewModel;

    public ObservableCollection<NavigationItem> Navigation { get; }

    [ObservableProperty] private NavigationItem? _selectedItem;

    public object CurrentViewModel
    {
        get => _currentViewModel;
        private set => SetProperty(ref _currentViewModel, value);
    }

    public MainViewModel(
        FocusViewModel focus,
        DashboardViewModel dashboard,
        RulesViewModel rules,
        SettingsViewModel settings)
    {
        Navigation =
        [
            new NavigationItem("Focus", "◷", "Enfoque", focus),
            new NavigationItem("Panel", "▤", "Panel", dashboard),
            new NavigationItem("Reglas", "⊘", "Reglas", rules),
            new NavigationItem("Ajustes", "⚙", "Ajustes", settings)
        ];
        _currentViewModel = focus;
        _selectedItem = Navigation[0];
    }

    partial void OnSelectedItemChanged(NavigationItem? value)
    {
        if (value is null)
        {
            return;
        }

        CurrentViewModel = value.ViewModel;
        RefreshFor(value);
    }

    [RelayCommand]
    private void Navigate(NavigationItem item) => SelectedItem = item;

    private static void RefreshFor(NavigationItem item)
    {
        if (item.Key == "Panel" && item.ViewModel is DashboardViewModel dashboard)
        {
            dashboard.Refresh();
        }
        if (item.Key == "Reglas" && item.ViewModel is RulesViewModel rules)
        {
            rules.Refresh();
        }
        if (item.Key == "Ajustes" && item.ViewModel is SettingsViewModel settings)
        {
            settings.Load();
        }
    }

    public void NavigateTo(string key)
    {
        var item = Navigation.FirstOrDefault(n => n.Key == key);
        if (item is not null)
        {
            Navigate(item);
        }
    }
}
