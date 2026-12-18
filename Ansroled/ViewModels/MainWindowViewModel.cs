using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using ReactiveUI.Primitives.Signals;
using System.Threading;
using System.Threading.Tasks;
using Ansroled.Common;
using Ansroled.Common.DialogResponses;
using Ansroled.Common.Helpers;
using Ansroled.Models;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ReactiveUI;
using ReactiveUI.Binding;

namespace Ansroled.ViewModels;

public partial class MainWindowViewModel : ViewModelBase
{
    private RoleViewModel? _selectedRole;
    public RoleViewModel SelectedRole
    {
        get => _selectedRole ?? new RoleViewModel();
        set
        {
            SetProperty(ref _selectedRole, value);
            var files = SelectedRole.Files;
            foreach (var pane in Panes) pane.Files = files[pane.Editor];
            SaveAllCommand.NotifyCanExecuteChanged();
            CreateFileCommand.NotifyCanExecuteChanged();
            DeleteFileCommand.NotifyCanExecuteChanged();
        }
    }

    private IStorageFolder? _currentFolder;
    protected IStorageFolder? CurrentFolder
    {
        get => _currentFolder;
        set
        {
            SetProperty(ref _currentFolder, value);
            NewRoleCommand.NotifyCanExecuteChanged();
        }
    }
    
    public EditorPaneViewModel TasksPane { get; } = new(Editor.Tasks, GridSetting.Box0);
    public EditorPaneViewModel DefaultsPane { get; } = new(Editor.Defaults, GridSetting.Box1);
    public EditorPaneViewModel VarsPane { get; } = new(Editor.Vars, GridSetting.Box2);
    public EditorPaneViewModel MetaPane { get; } = new(Editor.Meta, GridSetting.Box3);
    public EditorPaneViewModel TemplatesPane { get; } = new(Editor.Templates, GridSetting.Box4);
    public EditorPaneViewModel HandlersPane { get; } = new(Editor.Handlers, GridSetting.Box5);
    public EditorPaneViewModel FilesPane { get; } = new(Editor.Files, GridSetting.Box6);

    /// <summary>
    /// All panes in the order in which they fill the slots of the editor grid
    /// </summary>
    private IReadOnlyList<EditorPaneViewModel> Panes { get; }

    [ObservableProperty]
    private double _editorFontSize = 14;

    /// <summary>
    /// Number of visible editors besides Tasks, the view adjusts the columns of the editor grid accordingly
    /// </summary>
    [ObservableProperty]
    public partial int SideEditorCount { get; set; } = 6;

    public ObservableCollection<RoleViewModel> Roles { get; } = new();
    
    public Interaction<CreateRoleDialogViewModel, NewRoleResponse?> NewRoleDialog { get; }
    public Interaction<CreateFileDialogViewModel, NewFileResponse?> NewFileDialog { get; }
    public Interaction<DeleteFileDialogViewModel, DeleteFileResponse?> DeleteFileDialog { get; }
    public Interaction<AboutDialogViewModel, object?> AboutDialog { get; }
    
    private bool CanExecuteWithProject => CurrentFolder is not null;
    private bool CanExecuteWithRole => !string.IsNullOrWhiteSpace(SelectedRole.RoleName);
    
    public MainWindowViewModel()
    {
        NewRoleDialog = new();
        NewFileDialog = new();
        DeleteFileDialog = new();
        AboutDialog = new();

        Panes = [TasksPane, DefaultsPane, VarsPane, MetaPane, TemplatesPane, HandlersPane, FilesPane];
        
        if (Design.IsDesignMode)
        {
            for (int i = 1; i <= 5; i++)
            {
                Roles.Add(new RoleViewModel()
                {
                    RoleName = "Role" + i,
                });
            }
            SelectedRole = Roles[0];
            for (int i = 1; i <= 5; i++)
            {
                foreach (var files in SelectedRole.Files.Values)
                {
                    files.Add(new EditorViewModel(AnsibleFile.CreateForDesign($"file{i}.yml")));
                }
            }
        }
    }
    
    [RelayCommand]
    private async Task LoadData(CancellationToken token)
    {
        var homePath = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var fullPath = Path.Combine(homePath, "Projects", "theaxelander", "axelanderlab", "ansible", "roles");
        
        var folderService = ServiceHelper.Current.GetFolderService();
        CurrentFolder = await folderService.OpenFolderAsync(fullPath);
        await CollectAvailableRolesAsync();
    }

    private async Task CollectAvailableRolesAsync()
    {
        if (CurrentFolder is null) return;
        Roles.Clear();
        
        var tasks = new List<Task<RoleViewModel>>();
        
        await foreach (var item in CurrentFolder.GetItemsAsync())
        {
            if (item is not IStorageFolder folder) continue;
            tasks.Add(RoleViewModel.CreateAsync(folder));
        }

        foreach (var role in (await Task.WhenAll(tasks)).OrderBy(i => i.RoleName))
        {
            Roles.Add(role);
        }
    }
    
    [RelayCommand]
    private async Task OpenFolder(CancellationToken token)
    {
        try
        {
            var folderService = ServiceHelper.Current.GetFolderService();
            CurrentFolder = await folderService.OpenFolderAsync();
            await CollectAvailableRolesAsync();
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
        }
    }
    
    [RelayCommand(CanExecute = nameof(CanExecuteWithProject))]
    private async Task NewRole(CancellationToken token)
    {
        try
        {
            if (CurrentFolder is null) return;
            
            var result = await NewRoleDialog.Handle(new());
            if (result is null) return;
            
            // Create new Ansible role including sub-folders
            var newRole = await RoleViewModel.GenerateNewRoleAsync(CurrentFolder, result.RoleName);

            // Add new role to list
            var roles = Roles.ToList();
            roles.Add(newRole);
            Roles.Clear();
            foreach (var role in roles.OrderBy(i => i.RoleName))
            {
                Roles.Add(role);
            }
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
        }
    }

    [RelayCommand(CanExecute = nameof(CanExecuteWithRole))]
    private async Task SaveAll(CancellationToken token)
    {
        try
        {
            await SelectedRole.SaveAllFilesAsync();
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
        }
    }

    [RelayCommand(CanExecute = nameof(CanExecuteWithRole))]
    private async Task CreateFile(CancellationToken token)
    {
        try
        {
            var result = await NewFileDialog.Handle(new());
            if (result is null) return;
            await SelectedRole.CreateFileAsync(result);
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
        }
    }

    [RelayCommand(CanExecute = nameof(CanExecuteWithRole))]
    private async Task DeleteFile(CancellationToken token)
    {
        var result = await DeleteFileDialog.Handle(new(SelectedRole));
        if (result is null) return;
        await SelectedRole.DeleteFileAsync(result);
    }

    [RelayCommand]
    private void SwitchEditorVisibility(Editor editor)
    {
        foreach (var pane in Panes.Where(i => i.CanHide && (editor == Editor.All || editor == i.Editor)))
        {
            var isVisible = editor == Editor.All || !pane.GridSetting.IsVisible;
            pane.GridSetting = pane.GridSetting with { IsVisible = isVisible };
        }

        UpdateEditorBoxPositions();
    }

    private void UpdateEditorBoxPositions()
    {
        var visiblePanes = Panes.Where(i => i.GridSetting.IsVisible).ToList();
        for (int i = 0; i < visiblePanes.Count; i++)
        {
            visiblePanes[i].GridSetting = GridSetting.GetBoxFromIndex(i, visiblePanes.Count - 1);
        }

        SideEditorCount = visiblePanes.Count - 1;
    }
    
    [RelayCommand]
    private async Task ShowAboutDialog(CancellationToken token)
    {
        try
        {
            await AboutDialog.Handle(new());
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
        }
    }
}