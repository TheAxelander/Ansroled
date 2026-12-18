using Ansroled.Models;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Ansroled.ViewModels;

public partial class EditorViewModel : ViewModelBase
{
    [ObservableProperty]
    private AnsibleFile _file;

    public EditorViewModel(AnsibleFile file)
    {
        _file = file;
    }
}
