using System;
using System.Windows;
using System.Windows.Input;

namespace PdfMerge
{
    public static class FileDropBehavior
    {
        public static readonly DependencyProperty DropCommandProperty =
            DependencyProperty.RegisterAttached(
                "DropCommand",
                typeof(ICommand),
                typeof(FileDropBehavior),
                new PropertyMetadata(null, OnDropCommandChanged));

        public static void SetDropCommand(DependencyObject element, ICommand value)
            => element.SetValue(DropCommandProperty, value);

        public static ICommand GetDropCommand(DependencyObject element)
            => (ICommand)element.GetValue(DropCommandProperty);

        private static void OnDropCommandChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is not UIElement ui) return;

            ui.PreviewDragOver -= Ui_PreviewDragOver;
            ui.Drop -= Ui_Drop;

            if (e.NewValue != null)
            {
                ui.PreviewDragOver += Ui_PreviewDragOver;
                ui.Drop += Ui_Drop;
            }
        }

        private static void Ui_PreviewDragOver(object sender, DragEventArgs e)
        {
            e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop)
                ? DragDropEffects.Copy
                : DragDropEffects.None;
            e.Handled = true;
        }

        private static void Ui_Drop(object sender, DragEventArgs e)
        {
            if (sender is not DependencyObject d) return;
            var cmd = GetDropCommand(d);
            if (cmd == null) return;

            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                var files = (string[])e.Data.GetData(DataFormats.FileDrop);
                if (cmd.CanExecute(files))
                    cmd.Execute(files);
            }
        }
    }
}