using Ansroled.ViewModels;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using ReactiveUI.Avalonia;
using ReactiveUI;
using System;
using ReactiveUI.Primitives;

namespace Ansroled.Dialogs;

public partial class CreateRoleDialog : ReactiveWindow<CreateRoleDialogViewModel>
{
    public CreateRoleDialog()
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
}