using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace PdfMerge
{
    public static class PdfMergeService
    {
        public static Task MergeAsync(
            List<string> inputFiles,
            string outputFile,
            IProgress<ProgressInfo>? progress,
            CancellationToken ct)
        {
            return Task.Run(() =>
            {
                if (inputFiles.Count == 0) throw new InvalidOperationException("没有输入文件。");

                using var outputDoc = new PdfDocument();

                int mergedFiles = 0;
                int skippedFiles = 0;

                for (int fileIndex = 0; fileIndex < inputFiles.Count; fileIndex++)
                {
                    ct.ThrowIfCancellationRequested();
                    var path = inputFiles[fileIndex];

                    progress?.Report(new ProgressInfo(
                        Percent: CalcPercent(fileIndex, inputFiles.Count, 0, 0),
                        Message: $"读取：{Path.GetFileName(path)}"
                    ));

                    try
                    {
                        using var inputDoc = PdfReader.Open(path, PdfDocumentOpenMode.Import);

                        for (int i = 0; i < inputDoc.PageCount; i++)
                        {
                            ct.ThrowIfCancellationRequested();
                            outputDoc.AddPage(inputDoc.Pages[i]);

                            progress?.Report(new ProgressInfo(
                                Percent: CalcPercent(fileIndex, inputFiles.Count, i + 1, inputDoc.PageCount),
                                Message: $"合并：{Path.GetFileName(path)}  第 {i + 1}/{inputDoc.PageCount} 页"
                            ));
                        }

                        mergedFiles++;
                    }
                    catch
                    {
                        // 加密/损坏/不兼容：直接跳过
                        skippedFiles++;
                        progress?.Report(new ProgressInfo(
                            Percent: CalcPercent(fileIndex + 1, inputFiles.Count, 0, 0),
                            Message: $"跳过：{Path.GetFileName(path)}（可能加密/损坏/不兼容）"
                        ));
                    }
                }

                Directory.CreateDirectory(Path.GetDirectoryName(outputFile)!);
                outputDoc.Save(outputFile);

                progress?.Report(new ProgressInfo(
                    Percent: 99,
                    Message: $"写入完成（合并 {mergedFiles}，跳过 {skippedFiles}）"
                ));
            }, ct);
        }

        private static int CalcPercent(int fileIndex, int totalFiles, int pageDone, int pageTotal)
        {
            if (totalFiles <= 0) return 0;

            double basePart = (double)fileIndex / totalFiles;
            double pagePart = (pageTotal > 0) ? (double)pageDone / pageTotal / totalFiles : 0;

            var p = (int)Math.Round((basePart + pagePart) * 100);
            return Math.Clamp(p, 0, 99);
        }
    }

    public record ProgressInfo(int Percent, string Message);
}