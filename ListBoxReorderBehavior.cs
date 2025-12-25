using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace PdfMerge
{
    public static class ListBoxReorderBehavior
    {
        public static readonly DependencyProperty IsEnabledProperty =
            DependencyProperty.RegisterAttached(
                "IsEnabled",
                typeof(bool),
                typeof(ListBoxReorderBehavior),
                new PropertyMetadata(false, OnIsEnabledChanged));

        public static void SetIsEnabled(DependencyObject element, bool value)
            => element.SetValue(IsEnabledProperty, value);

        public static bool GetIsEnabled(DependencyObject element)
            => (bool)element.GetValue(IsEnabledProperty);

        private static Point _dragStartPoint;

        private static void OnIsEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is not ListBox listBox) return;

            if ((bool)e.NewValue)
            {
                listBox.PreviewMouseLeftButtonDown += ListBox_PreviewMouseLeftButtonDown;
                listBox.PreviewMouseMove += ListBox_PreviewMouseMove;
                listBox.AllowDrop = true;
                listBox.Drop += ListBox_Drop;
            }
            else
            {
                listBox.PreviewMouseLeftButtonDown -= ListBox_PreviewMouseLeftButtonDown;
                listBox.PreviewMouseMove -= ListBox_PreviewMouseMove;
                listBox.Drop -= ListBox_Drop;
            }
        }

        private static void ListBox_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            _dragStartPoint = e.GetPosition(null);
        }

        private static void ListBox_PreviewMouseMove(object sender, MouseEventArgs e)
        {
            if (e.LeftButton != MouseButtonState.Pressed) return;
            if (sender is not ListBox listBox) return;

            var pos = e.GetPosition(null);
            var diff = _dragStartPoint - pos;

            if (Math.Abs(diff.X) < SystemParameters.MinimumHorizontalDragDistance &&
                Math.Abs(diff.Y) < SystemParameters.MinimumVerticalDragDistance)
                return;

            var item = GetItemUnderMouse(listBox, e.GetPosition(listBox));
            if (item == null) return;

            DragDrop.DoDragDrop(listBox, item, DragDropEffects.Move);
        }

        private static void ListBox_Drop(object sender, DragEventArgs e)
        {
            if (sender is not ListBox listBox) return;
            if (e.Data.GetDataPresent(typeof(object)) == false) return;

            var draggedItem = e.Data.GetData(typeof(object));
            if (draggedItem == null) return;

            var targetItem = GetItemUnderMouse(listBox, e.GetPosition(listBox));
            if (targetItem == null || ReferenceEquals(draggedItem, targetItem)) return;

            // ItemsSource 必须支持 Move（ObservableCollection 就支持）
            var items = listBox.ItemsSource;
            if (items == null) return;

            // 通过 listBox.Items 来拿 index（最稳）
            int oldIndex = listBox.Items.IndexOf(draggedItem);
            int newIndex = listBox.Items.IndexOf(targetItem);

            if (oldIndex < 0 || newIndex < 0 || oldIndex == newIndex) return;

            // 对 ObservableCollection 的 Move（通过 dynamic 免写泛型）
            dynamic dyn = items;
            dyn.Move(oldIndex, newIndex);

            listBox.SelectedItem = draggedItem;
        }

        private static object? GetItemUnderMouse(ListBox listBox, Point point)
        {
            var element = listBox.InputHitTest(point) as DependencyObject;
            while (element != null && element is not ListBoxItem)
                element = VisualTreeHelper.GetParent(element);

            return (element as ListBoxItem)?.DataContext;
        }
    }
}