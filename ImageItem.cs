namespace FileStitcher
{
    public class ImageItem
    {
        public string SourcePath { get; set; } = "";
        public string ResizedPath { get; set; } = "";
        public int Width { get; set; }
        public int Height { get; set; }
    }
}
