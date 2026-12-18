using System;
using System.Linq;
using System.Threading.Tasks;
using Ansroled.Common.DialogResponses;
using Ansroled.Dialogs;
using Ansroled.ViewModels;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using ReactiveUI.Avalonia;
using ReactiveUI;
using ReactiveUI.Binding;
using ReactiveUI.Primitives;

namespace Ansroled.Views;

public partial class MainWindow : ReactiveWindow<MainWindowViewModel>
{
    private const double SplitterSize = 4;

    private readonly TextBlock _statusTextBlock;

    private readonly Grid _editorGrid;
    private readonly GridSplitter[] _columnSplitters;
    private readonly GridSplitter _rowSplitter;
    
    public MainWindow()
    {
        InitializeComponent();
        _statusTextBlock = this.Find<TextBlock>("StatusText")!;

        _editorGrid = this.Find<Grid>("EditorGrid")!;
        _columnSplitters =
        [
            this.Find<GridSplitter>("ColumnSplitter1")!,
            this.Find<GridSplitter>("ColumnSplitter2")!,
            this.Find<GridSplitter>("ColumnSplitter3")!
        ];
        _rowSplitter = this.Find<GridSplitter>("RowSplitter")!;
        
        foreach (var pane in _editorGrid.Children.OfType<EditorPaneView>())
        {
            pane.CaretMoved += (_, caret) => _statusTextBlock.Text = $"Line {caret.Line} Column {caret.Column}";
        }

        AddHandler(PointerWheelChangedEvent, ZoomEditors, RoutingStrategies.Bubble, true);
        
        ViewModel = new MainWindowViewModel();
        DataContext = ViewModel;

        // App replaces the view model after construction, WhenAnyValue follows that change
        this.WhenAnyValue(i => i.ViewModel!.SideEditorCount).Subscribe(UpdateEditorGrid);
        
        // This line is needed to make the previewer happy (the previewer plugin cannot handle the following line).
        if (Design.IsDesignMode) return;
        
        this.WhenActivated(action => action(ViewModel.NewRoleDialog.RegisterHandler(NewRoleInteractionHandler)));
        this.WhenActivated(action => action(ViewModel.NewFileDialog.RegisterHandler(NewFileInteractionHandler)));
        this.WhenActivated(action => action(ViewModel.DeleteFileDialog.RegisterHandler(DeleteFileInteractionHandler)));
        this.WhenActivated(action => action(ViewModel.AboutDialog.RegisterHandler(AboutInteractionHandler)));
    }
    
    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
    }
    
    private async Task NewRoleInteractionHandler(IInteractionContext<CreateRoleDialogViewModel, NewRoleResponse?> interaction)
    {
        var dialog = new CreateRoleDialog
        {
            DataContext = interaction.Input
        };

        var result = await dialog.ShowDialog<NewRoleResponse?>(this);
        interaction.SetOutput(result);
    }
    
    private async Task NewFileInteractionHandler(IInteractionContext<CreateFileDialogViewModel, NewFileResponse?> interaction)
    {
        var dialog = new CreateFileDialog
        {
            DataContext = interaction.Input
        };

        var result = await dialog.ShowDialog<NewFileResponse?>(this);
        interaction.SetOutput(result);
    }
    
    private async Task DeleteFileInteractionHandler(IInteractionContext<DeleteFileDialogViewModel, DeleteFileResponse?> interaction)
    {
        var dialog = new DeleteFileDialog()
        {
            DataContext = interaction.Input
        };

        var result = await dialog.ShowDialog<DeleteFileResponse?>(this);
        interaction.SetOutput(result);
    }
    
    private async Task AboutInteractionHandler(IInteractionContext<AboutDialogViewModel, object?> interaction)
    {
        var dialog = new AboutDialog()
        {
            DataContext = interaction.Input
        };

        var result = await dialog.ShowDialog<object?>(this);
        interaction.SetOutput(result);
    }

    /// <summary>
    /// Collapses the columns and splitters which are not needed for the given number of editors besides Tasks.
    /// Columns that stay visible are not touched, so that sizes set by the user are kept.
    /// </summary>
    private void UpdateEditorGrid(int sideEditorCount)
    {
        var columns = _editorGrid.ColumnDefinitions;
        var visibleColumnCount = (sideEditorCount + 1) / 2;

        // GridSplitter replaces star values with pixel-sized ones (e.g. 312*),
        // so a column that re-appears needs a value in the same range
        var defaultWidth = new GridLength(
            columns.Where(i => i.Width.IsStar).Average(i => i.Width.Value), GridUnitType.Star);

        for (int i = 0; i < _columnSplitters.Length; i++)
        {
            var splitterColumn = columns[i * 2 + 1];
            var editorColumn = columns[i * 2 + 2];
            var isVisible = i < visibleColumnCount;

            _columnSplitters[i].IsVisible = isVisible;
            splitterColumn.Width = new GridLength(isVisible ? SplitterSize : 0);
            if (!isVisible) editorColumn.Width = new GridLength(0);
            else if (!editorColumn.Width.IsStar) editorColumn.Width = defaultWidth;
        }

        // The row splitter must not cross a column with a single, full-height editor
        var fullColumnCount = sideEditorCount / 2;
        _rowSplitter.IsVisible = fullColumnCount > 0;
        if (fullColumnCount > 0) Grid.SetColumnSpan(_rowSplitter, fullColumnCount * 2);
    }

    private void ZoomEditors(object? sender, PointerWheelEventArgs e)
    {
        if (e.KeyModifiers != KeyModifiers.Control || ViewModel is null) return;
        ViewModel.EditorFontSize = Math.Max(1, ViewModel.EditorFontSize + (e.Delta.Y > 0 ? 1 : -1));
    }
}
