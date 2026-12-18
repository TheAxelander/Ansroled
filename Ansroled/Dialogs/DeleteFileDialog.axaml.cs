using System;
using ReactiveUI.Primitives;
using Ansroled.ViewModels;
using Avalonia.Controls;
using ReactiveUI.Avalonia;
using ReactiveUI;

namespace Ansroled.Dialogs;

public partial class DeleteFileDialog : ReactiveWindow<DeleteFileDialogViewModel>
{
    public DeleteFileDialog()
    {
        InitializeComponent();
        
        // This line is needed to make the previewer happy (the previewer plugin cannot handle the following line).
        if (Design.IsDesignMode) return;
        
        this.WhenActivated((Action<IDisposable> _) =>
        {
            ViewModel!.CloseDialog.RegisterHandler(interaction =>
            {
                Close(interaction.Input);
                interaction.SetOutput(RxVoid.Default);
            });
        });
    }

    private async void Editor_OnSelectionChanged(object? sender, SelectionChangedEventArgs args)
    {
        try
        {
            await ViewModel!.LoadFilesAsync();
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            // TODO Show error message
        }
    }
}