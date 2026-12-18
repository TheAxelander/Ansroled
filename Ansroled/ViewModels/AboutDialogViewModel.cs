using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.Input;
using ReactiveUI;
using ReactiveUI.Binding;

namespace Ansroled.ViewModels;

public partial class AboutDialogViewModel : ViewModelBase
{
    public string Version { get; } = $"Version {typeof(App).Assembly.GetName().Version?.ToString(3)}";
    public Interaction<object?, RxVoid> CloseDialog { get; }

    public AboutDialogViewModel()
    {
        CloseDialog = new();
    }
    
    [RelayCommand]
    private async Task Close()
    {
        await CloseDialog.Handle(null);
    }
}