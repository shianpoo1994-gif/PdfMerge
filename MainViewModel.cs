using Microsoft.Win32;
using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using System.Xml.Linq;

namespace PdfMerge
{
    public class MainViewModel : ObservableObject
    {
        public ObservableCollection<PdfFileItem> Files { get; } = new();

        private PdfFileItem? _selectedFile;
        public PdfFileItem? SelectedFile
        {
            get => _selectedFile;
            set
            {
                _selectedFile = value;
                OnPropertyChanged();
                RaiseCanExecutes();
            }
        }

        private int _progressValue;
        public int ProgressValue
        {
            get => _progressValue;
            set { _progressValue = value; OnPropertyChanged(); }
        }

        private string _statusText = "未选择文件";
        public string StatusText
        {
            get => _statusText;
            set { _statusText = value; OnPropertyChanged(); }
        }

        private bool _isBusy;
        public bool IsBusy
        {
            get => _isBusy;
            set { _isBusy = value; OnPropertyChanged(); RaiseCanExecutes(); }
        }

        public ICommand AddFilesCommand { get; }
        public ICommand RemoveSelectedCommand { get; }
        public ICommand MoveUpCommand { get; }
        public ICommand MoveDownCommand { get; }
        public ICommand MergeExportCommand { get; }

        // 拖文件到窗口：FileDropBehavior 会把 string[] 传进来
        public ICommand DropFilesCommand { get; }

        public MainViewModel()
        {
            AddFilesCommand = new RelayCommand(AddFiles, () => !IsBusy);
            RemoveSelectedCommand = new RelayCommand(RemoveSelected, () => !IsBusy && SelectedFile != null);
            MoveUpCommand = new RelayCommand(MoveUp, () => !IsBusy && CanMoveUp());
            MoveDownCommand = new RelayCommand(MoveDown, () => !IsBusy && CanMoveDown());
            MergeExportCommand = new AsyncRelayCommand(MergeExportAsync, () => !IsBusy && Files.Count > 0);

            DropFilesCommand = new RelayCommand<object>(p =>
            {
                if (IsBusy) return;
                if (p is string[] paths) AddFiles(paths);
            });
        }

        private void RaiseCanExecutes()
        {
            (AddFilesCommand as RelayCommand)?.RaiseCanExecuteChanged();
            (RemoveSelectedCommand as RelayCommand)?.RaiseCanExecuteChanged();
            (MoveUpCommand as RelayCommand)?.RaiseCanExecuteChanged();
            (MoveDownCommand as RelayCommand)?.RaiseCanExecuteChanged();
            (MergeExportCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
        }

        private void AddFiles()
        {
            var ofd = new OpenFileDialog
            {
                Filter = "PDF Files (*.pdf)|*.pdf",
                Multiselect = true,
                Title = "选择要合并的 PDF（无密码）"
            };

            if (ofd.ShowDialog() == true)
                AddFiles(ofd.FileNames);
        }

        private void AddFiles(string[] paths)
        {
            var added = 0;
            foreach (var p in paths.Where(File.Exists))
            {
                if (!p.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
                    continue;

                // 去重（按路径）
                if (Files.Any(x => string.Equals(x.FullPath, p, StringComparison.OrdinalIgnoreCase)))
                    continue;

                Files.Add(new PdfFileItem(p));
                added++;
            }

            StatusText = Files.Count == 0
                ? "未选择文件"
                : $"已选择 {Files.Count} 个文件（本次新增 {added}）";
        }

        private void RemoveSelected()
        {
            if (SelectedFile == null) return;
            var idx = Files.IndexOf(SelectedFile);
            Files.Remove(SelectedFile);

            if (Files.Count == 0)
            {
                SelectedFile = null;
                StatusText = "未选择文件";
                return;
            }

            idx = Math.Clamp(idx, 0, Files.Count - 1);
            SelectedFile = Files[idx];
            StatusText = $"已选择 {Files.Count} 个文件";
        }

        private bool CanMoveUp()
        {
            if (SelectedFile == null) return false;
            return Files.IndexOf(SelectedFile) > 0;
        }

        private bool CanMoveDown()
        {
            if (SelectedFile == null) return false;
            var i = Files.IndexOf(SelectedFile);
            return i >= 0 && i < Files.Count - 1;
        }

        private void MoveUp()
        {
            if (!CanMoveUp()) return;
            var i = Files.IndexOf(SelectedFile!);
            Files.Move(i, i - 1);
            StatusText = $"已选择 {Files.Count} 个文件（已调整顺序）";
        }

        private void MoveDown()
        {
            if (!CanMoveDown()) return;
            var i = Files.IndexOf(SelectedFile!);
            Files.Move(i, i + 1);
            StatusText = $"已选择 {Files.Count} 个文件（已调整顺序）";
        }

        private async Task MergeExportAsync()
        {
            var sfd = new SaveFileDialog
            {
                Filter = "PDF Files (*.pdf)|*.pdf",
                FileName = $"Merged_{DateTime.Now:yyyyMMdd_HHmmss}.pdf",
                Title = "导出合并后的 PDF"
            };

            if (sfd.ShowDialog() != true) return;

            try
            {
                IsBusy = true;
                ProgressValue = 0;
                StatusText = "开始合并…";

                var input = Files.Select(x => x.FullPath).ToList();
                var progress = new Progress<ProgressInfo>(info =>
                {
                    ProgressValue = info.Percent;
                    StatusText = info.Message;
                });

                await PdfMergeService.MergeAsync(input, sfd.FileName, progress, CancellationToken.None);

                ProgressValue = 100;
                StatusText = $"完成：已导出 {Path.GetFileName(sfd.FileName)}";
            }
            catch (Exception ex)
            {
                StatusText = "失败：" + ex.Message;
            }
            finally
            {
                IsBusy = false;
            }
        }
    }
}