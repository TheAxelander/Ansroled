using System;
using System.Collections.Generic;
using Ansroled.Common.Highlighting;
using Ansroled.ViewModels;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using AvaloniaEdit.CodeCompletion;
using AvaloniaEdit.Editing;
using AvaloniaEdit.Indentation;
using AvaloniaEdit.TextMate;

namespace Ansroled.Views;

/// <summary>
/// Shows the files of a role sub-folder as tabs, together with a text editor for the selected file
/// </summary>
public partial class EditorPaneView : UserControl
{
    private readonly TextMate.Installation _textMate;

    public event EventHandler<Caret>? CaretMoved;

    public EditorPaneView()
    {
        InitializeComponent();

        TextEditor.Document = null; //Required to hide initial empty row
        TextEditor.Options.AllowToggleOverstrikeMode = true;
        TextEditor.Options.EnableTextDragDrop = true;
        TextEditor.Options.ShowBoxForControlCharacters = true;
        TextEditor.Options.ColumnRulerPositions = new List<int> { 80, 100 };
        TextEditor.Options.HighlightCurrentLine = true;
        TextEditor.Options.CompletionAcceptAction = CompletionAcceptAction.DoubleTapped;
        TextEditor.Options.IndentationSize = 2;
        TextEditor.TextArea.IndentationStrategy = new DefaultIndentationStrategy();
        TextEditor.TextArea.RightClickMovesCaret = true;
        TextEditor.TextArea.Caret.PositionChanged += (_, _) => CaretMoved?.Invoke(this, TextEditor.TextArea.Caret);

        _textMate = TextEditor.InstallTextMate(HighlightingService.RegistryOptions);

        FileTabs.PropertyChanged += (_, e) =>
        {
            if (e.Property == SelectingItemsControl.SelectedItemProperty) ShowFile(e.NewValue as EditorViewModel);
        };
    }

    private void ShowFile(EditorViewModel? editor)
    {
        if (editor is not null)
        {
            var scope = HighlightingService.GetScope(editor.File.FileName);
            _textMate.SetGrammar(scope);
            // Tabs are invalid in YAML, but required in makefiles
            TextEditor.Options.ConvertTabsToSpaces = scope != "source.makefile";
        }

        TextEditor.Document = editor?.File.Content;
        TextEditor.IsEnabled = editor is not null;
    }

    private void Copy_OnClick(object? sender, RoutedEventArgs e) => TextEditor.Copy();
    private void Cut_OnClick(object? sender, RoutedEventArgs e) => TextEditor.Cut();
    private void Paste_OnClick(object? sender, RoutedEventArgs e) => TextEditor.Paste();
    private void SelectAll_OnClick(object? sender, RoutedEventArgs e) => TextEditor.SelectAll();
}
