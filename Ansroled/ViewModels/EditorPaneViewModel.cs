using System.Collections.ObjectModel;
using Ansroled.Common;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Ansroled.ViewModels;

/// <summary>
/// One pane of the editor grid, shows the files of a single role sub-folder
/// </summary>
public partial class EditorPaneViewModel(Editor editor, GridSetting gridSetting) : ViewModelBase
{
    public Editor Editor { get; } = editor;
    public string Title => Editor.ToString();
    public string HideButtonName => $"Hide {Title}";

    /// <summary>
    /// Tasks is always visible
    /// </summary>
    public bool CanHide => Editor != Editor.Tasks;

    [ObservableProperty]
    private GridSetting _gridSetting = gridSetting;

    [ObservableProperty]
    private ObservableCollection<EditorViewModel> _files = new();
}
