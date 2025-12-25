using System.IO;

namespace PdfMerge
{
    public class PdfFileItem
    {
        public string FullPath { get; }
        public string DisplayName { get; }

        public PdfFileItem(string path)
        {
            FullPath = path;
            DisplayName = $"{Path.GetFileName(path)}   ({path})";
        }
    }
}
