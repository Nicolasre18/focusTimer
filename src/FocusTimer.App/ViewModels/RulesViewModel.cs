using System.Collections.ObjectModel;
using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FocusTimer.Core.Models;
using FocusTimer.Core.Ports;
using FocusTimer.Core.Services;
using FocusTimer.App.Models;

namespace FocusTimer.App.ViewModels;

public sealed partial class RulesViewModel : ObservableObject
{
    private readonly IAppRuleStore _ruleStore;
    private readonly BlockingService _blocking;

    [ObservableProperty] private ObservableCollection<RuleRow> _rules = [];
    [ObservableProperty] private ObservableCollection<string> _runningProcesses = [];
    [ObservableProperty] private string _newProcess = string.Empty;
    [ObservableProperty] private string? _newTitlePattern;
    [ObservableProperty] private string _newAction = "Minimizar";
    [ObservableProperty] private string _message = string.Empty;

    public IReadOnlyList<string> Actions => ["Minimizar", "Cerrar"];

    public RulesViewModel(IAppRuleStore ruleStore, BlockingService blocking)
    {
        _ruleStore = ruleStore;
        _blocking = blocking;
        Refresh();
    }

    [RelayCommand]
    public void Refresh()
    {
        Rules = new ObservableCollection<RuleRow>(_ruleStore.GetAll().Select(r => new RuleRow
        {
            Id = r.Id,
            ProcessName = r.ProcessName,
            TitlePattern = r.TitlePattern,
            ActionText = r.Action == BlockAction.Close ? "Cerrar" : "Minimizar",
            Enabled = r.Enabled
        }));

        var processes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            foreach (var process in Process.GetProcesses())
            {
                try
                {
                    var name = process.ProcessName;
                    if (!string.IsNullOrWhiteSpace(name))
                    {
                        processes.Add(name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? name : name + ".exe");
                    }
                }
                catch (InvalidOperationException)
                {
                    // El proceso terminó mientras se enumeraba.
                }
            }
        }
        catch (Exception)
        {
            // La enumeración puede fallar parcialmente sin impedir editar reglas.
        }

        RunningProcesses = new ObservableCollection<string>(processes.OrderBy(p => p, StringComparer.OrdinalIgnoreCase));
    }

    [RelayCommand]
    private void AddRule()
    {
        var process = NewProcess.Trim();
        if (process.Length == 0)
        {
            Message = "Escribe o selecciona un proceso.";
            return;
        }
        if (!process.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
        {
            process += ".exe";
        }

        var pattern = string.IsNullOrWhiteSpace(NewTitlePattern) ? null : NewTitlePattern.Trim();
        var action = NewAction == "Cerrar" ? BlockAction.Close : BlockAction.Minimize;
        _ruleStore.Add(new AppRule
        {
            ProcessName = process,
            TitlePattern = pattern,
            Action = action,
            Enabled = true,
            CreatedAt = DateTimeOffset.Now
        });
        _blocking.RefreshRules();
        NewProcess = string.Empty;
        NewTitlePattern = null;
        Message = $"Regla para {process} añadida.";
        Refresh();
    }

    [RelayCommand]
    private void ToggleRule(RuleRow row)
    {
        var rule = _ruleStore.GetAll().FirstOrDefault(r => r.Id == row.Id);
        if (rule is null)
        {
            return;
        }
        rule.Enabled = !rule.Enabled;
        _ruleStore.Update(rule);
        _blocking.RefreshRules();
        Message = $"{rule.ProcessName}: regla {(rule.Enabled ? "activada" : "desactivada")}.";
        Refresh();
    }

    [RelayCommand]
    private void RemoveRule(RuleRow row)
    {
        _ruleStore.Delete(row.Id);
        _blocking.RefreshRules();
        Message = $"Regla de {row.ProcessName} eliminada.";
        Refresh();
    }
}
