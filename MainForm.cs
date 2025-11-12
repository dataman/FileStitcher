using System;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Drawing.Imaging;

namespace FileStitcher
{
    public partial class MainForm : Form
    {
        private const int ThumbW = 290;
        private const int GalleryCropH = 150;
        private const string VersionFileName = "version.txt";
        private const int Major = 1, Minor = 0;

        public MainForm()
        {
            InitializeComponent();
            ApplyVersionLabels();
        }

        private void ApplyVersionLabels()
        {
            int patch = LoadOrInitPatch(7); // 1.0.7
            string ver = Major.ToString(CultureInfo.InvariantCulture) + "." + Minor.ToString(CultureInfo.InvariantCulture) + "." + patch.ToString(CultureInfo.InvariantCulture);
            this.Text = "FileStitcher " + ver + " - Gang Sheet Builder";
            lblVersion.Text = "Version " + ver;
        }

        private static string GetVersionFilePath()
        {
            string dir = Application.LocalUserAppDataPath;
            try { Directory.CreateDirectory(dir); } catch { }
            return Path.Combine(dir, VersionFileName);
        }

        private static int LoadOrInitPatch(int initialPatch)
        {
            string path = GetVersionFilePath();
            try
            {
                if (File.Exists(path))
                {
                    string s = File.ReadAllText(path).Trim();
                    int p;
                    if (int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out p) && p >= 0) return p;
                }
                File.WriteAllText(path, initialPatch.ToString(CultureInfo.InvariantCulture));
                return initialPatch;
            }
            catch { return initialPatch; }
        }

        private static void IncrementPatch()
        {
            string path = GetVersionFilePath();
            try
            {
                int cur = 0;
                int p;
                if (File.Exists(path) && int.TryParse(File.ReadAllText(path).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out p)) cur = p;
                if (cur < 0) cur = 0;
                cur = cur + 1;
                File.WriteAllText(path, cur.ToString(CultureInfo.InvariantCulture));
            }
            catch { }
        }

        private void btnChooseFolder_Click(object sender, EventArgs e)
        {
            using (var fbd = new FolderBrowserDialog())
            {
                if (fbd.ShowDialog(this) == DialogResult.OK)
                {
                    txtFolder.Text = fbd.SelectedPath;
                }
            }
        }

        private void btnRun_Click(object sender, EventArgs e)
        {
            string tempDir = null;
            try
            {
                btnRun.Enabled = false;
                btnRun.Text = "Processing...";
                UseWaitCursor = true;
                Cursor = Cursors.WaitCursor;
                this.Update(); Application.DoEvents();

                txtLog.Clear();
                Log("Starting build...");

                if (string.IsNullOrWhiteSpace(txtFolder.Text) || !Directory.Exists(txtFolder.Text))
                {
                    Log("Choose a valid folder.");
                    return;
                }

                int dpi = ParseInt(txtDpi.Text, 300);
                string perImageWidthText = txtPerImageWidthInches.Text;
                bool useOriginalSize = string.IsNullOrWhiteSpace(perImageWidthText);
                double perImageWidthInches = useOriginalSize ? 0.0 : ParseDouble(perImageWidthText, 10.87);
                double pageWidthInches = ParseDouble(cmbPageWidth.Text, 22.0);
                double spacingInches = ParseDouble(txtSpacingInches.Text, 0.25);
                double maxLenInches = Math.Min(Math.Max(ParseDouble(txtMaxLenInches.Text, 60.0), 1.0), 120.0);
                double maxImgHeightInches = Math.Min(Math.Max(ParseDouble(txtMaxImgHeightInches.Text, 17.0), 1.0), 120.0);

                int perImageWidthPx = useOriginalSize ? 0 : (int)Math.Round(perImageWidthInches * dpi);
                int sheetWidthPx = (int)Math.Round(pageWidthInches * dpi);
                int maxSheetHeightPx = (int)Math.Round(maxLenInches * dpi);
                int maxImgHeightPx = (int)Math.Round(maxImgHeightInches * dpi);
                int gutterPx = (int)Math.Round(spacingInches * dpi);

                Log(
                    "DPI=" + dpi.ToString(CultureInfo.InvariantCulture) +
                    ", TargetWidthIn=" + (useOriginalSize ? "original" : perImageWidthInches.ToString("0.###", CultureInfo.InvariantCulture)) +
                    ", PageWIn=" + pageWidthInches.ToString("0.###", CultureInfo.InvariantCulture) +
                    ", SpacingIn=" + spacingInches.ToString("0.###", CultureInfo.InvariantCulture) +
                    ", MaxLenIn=" + maxLenInches.ToString("0.###", CultureInfo.InvariantCulture) +
                    ", MaxImgHIn=" + maxImgHeightInches.ToString("0.###", CultureInfo.InvariantCulture)
                );
                Log("Scanning folder for PNGs...");

                var files = Directory.EnumerateFiles(txtFolder.Text, "*.png", SearchOption.TopDirectoryOnly)
                                     .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
                                     .ToList();
                Log("Found " + files.Count.ToString(CultureInfo.InvariantCulture) + " PNG(s).");
                if (files.Count == 0) return;

                // cache for resized/trimmed images; will delete at the end
                tempDir = Path.Combine(txtFolder.Text, "_resized_cache");
                Directory.CreateDirectory(tempDir);

                var items = files.Select((path, idx) =>
                {
                    Log("[" + (idx + 1).ToString(CultureInfo.InvariantCulture) + "/" + files.Count.ToString(CultureInfo.InvariantCulture) + "] Trimming & resizing: " + Path.GetFileName(path));
                    Application.DoEvents();

                    using (var original = (Bitmap)Image.FromFile(path))
                    using (var trimmed = ImageTrim.TrimBorders(original))
                    {
                        int newW, newH;
                        if (useOriginalSize)
                        {
                            newW = trimmed.Width;
                            newH = trimmed.Height;
                        }
                        else
                        {
                            double scale = perImageWidthPx / (double)trimmed.Width;
                            newW = perImageWidthPx;
                            newH = Math.Max(1, (int)Math.Round(trimmed.Height * scale));
                        }

                        // Enforce max image height after width-resize
                        if (newH > maxImgHeightPx)
                        {
                            double scaleH = maxImgHeightPx / (double)newH;
                            newH = maxImgHeightPx;
                            newW = Math.Max(1, (int)Math.Round(newW * scaleH));
                        }

                        string resizedPath = Path.Combine(tempDir, "resized_" + idx.ToString("00000", CultureInfo.InvariantCulture) + ".png");
                        using (var bmp = new Bitmap(newW, newH))
                        {
                            bmp.SetResolution(dpi, dpi);
                            using (var g = Graphics.FromImage(bmp))
                            {
                                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.HighQuality;
                                g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
                                g.CompositingQuality = System.Drawing.Drawing2D.CompositingQuality.HighQuality;
                                g.Clear(Color.Transparent);
                                g.DrawImage(trimmed, new Rectangle(0, 0, newW, newH));
                            }
                            bmp.Save(resizedPath, System.Drawing.Imaging.ImageFormat.Png);
                        }

                        return new ImageItem
                        {
                            SourcePath = path,
                            ResizedPath = resizedPath,
                            Width = newW,
                            Height = newH
                        };
                    }
                }).ToList();

                Log("Packing images...");
                var packer = new GangSheetPacker(sheetWidthPx, maxSheetHeightPx, gutterPx);
                var sheets = packer.Pack(items);
                Log("Packed into " + sheets.Count.ToString(CultureInfo.InvariantCulture) + " sheet(s).");

                flpGallery.Controls.Clear();

                string folderName = Path.GetFileName(txtFolder.Text.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
                int sheetIndex = 1;
                foreach (var sheet in sheets)
                {
                    Log("Rendering sheet " + sheetIndex.ToString(CultureInfo.InvariantCulture) + "...");
                    Application.DoEvents();

                    int outHCore = Math.Max(1, sheet.UsedHeightPx);
                    using (var headerFont = new Font("Segoe UI", 18f, FontStyle.Bold, GraphicsUnit.Point))
                    {
                        int headerGapPx = (int)Math.Round(0.25 * dpi);
                        int headerTextHeightPx = (int)Math.Ceiling(headerFont.GetHeight(dpi));
                        int headerOffsetPx = headerTextHeightPx + headerGapPx;

                        int outH = outHCore + headerOffsetPx;
                        string outFileName = folderName + "GangSheet" + sheetIndex.ToString(CultureInfo.InvariantCulture) + ".png";
                        string outPath = Path.Combine(txtFolder.Text, outFileName);

                        using (var canvas = new Bitmap(packer.SheetWidthPx, outH))
                        {
                            canvas.SetResolution(dpi, dpi);
                            using (var g = Graphics.FromImage(canvas))
                            {
                                g.Clear(Color.Transparent);
                                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.HighQuality;
                                g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
                                g.CompositingQuality = System.Drawing.Drawing2D.CompositingQuality.HighQuality;

                                // Header text
                                int leftPadPx = (int)Math.Round(0.125 * dpi);
                                string headerText = outFileName;
                                using (var sf = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
                                using (var black = new SolidBrush(Color.Black))
                                {
                                    var layoutRect = new RectangleF(leftPadPx, 0, packer.SheetWidthPx - leftPadPx * 2, headerTextHeightPx);
                                    g.DrawString(headerText, headerFont, black, layoutRect, sf);
                                }

                                // Images
                                int placedCount = 0;
                                foreach (var placed in sheet.Placed)
                                {
                                    using (var bmp = (Bitmap)Image.FromFile(placed.Item.ResizedPath))
                                    {
                                        if (placed.Rotated) bmp.RotateFlip(RotateFlipType.Rotate90FlipNone);
                                        var dest = new Rectangle(placed.X, placed.Y + headerOffsetPx, placed.Width, placed.Height);
                                        g.DrawImage(bmp, dest);
                                    }
                                    placedCount++;
                                    if (placedCount % 5 == 0) { Application.DoEvents(); }
                                }
                            }
                            canvas.Save(outPath, System.Drawing.Imaging.ImageFormat.Png);
                        }

                        Log("Wrote " + outPath + " (" + packer.SheetWidthPx.ToString(CultureInfo.InvariantCulture) + "x" + outH.ToString(CultureInfo.InvariantCulture) + "px @ " + dpi.ToString(CultureInfo.InvariantCulture) + " DPI)");

                        // Thumbnail 290px wide, proportional height; gallery shows top 150px
                        try
                        {
                            string thumbPath = Path.Combine(txtFolder.Text, Path.GetFileNameWithoutExtension(outPath) + "-thumbnail.png");

                            using (var fullImg = Image.FromFile(outPath))
                            {
                                double scale = ThumbW / (double)fullImg.Width;
                                int scaledW = ThumbW;
                                int scaledH = Math.Max(1, (int)Math.Round(fullImg.Height * scale));

                                using (var tnFull = new Bitmap(scaledW, scaledH))
                                {
                                    tnFull.SetResolution(96, 96);
                                    using (var tg = Graphics.FromImage(tnFull))
                                    {
                                        tg.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                                        tg.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.HighQuality;
                                        tg.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
                                        tg.CompositingQuality = System.Drawing.Drawing2D.CompositingQuality.HighQuality;
                                        tg.Clear(Color.FromArgb(230, 230, 230));
                                        tg.DrawImage(fullImg, new Rectangle(0, 0, scaledW, scaledH));
                                    }
                                    tnFull.Save(thumbPath, System.Drawing.Imaging.ImageFormat.Png);

                                    int cropH = Math.Min(GalleryCropH, scaledH);
                                    using (var tnCrop = new Bitmap(ThumbW, cropH))
                                    {
                                        using (var cg = Graphics.FromImage(tnCrop))
                                        {
                                            cg.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                                            cg.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.HighQuality;
                                            cg.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
                                            cg.CompositingQuality = System.Drawing.Drawing2D.CompositingQuality.HighQuality;
                                            cg.Clear(Color.FromArgb(230, 230, 230));
                                            cg.DrawImage(tnFull, new Rectangle(0, 0, ThumbW, cropH), new Rectangle(0, 0, ThumbW, cropH), System.Drawing.GraphicsUnit.Pixel);
                                        }

                                        var thumbPb = new PictureBox
                                        {
                                            Width = ThumbW,
                                            Height = GalleryCropH,
                                            SizeMode = PictureBoxSizeMode.Normal,
                                            BorderStyle = BorderStyle.FixedSingle,
                                            Cursor = Cursors.Hand,
                                            Image = new Bitmap(tnCrop)
                                        };

                                        string selectFull = outPath;
                                        thumbPb.Click += (s, ev) =>
                                        {
                                            try
                                            {
                                                var psi = new System.Diagnostics.ProcessStartInfo();
                                                psi.FileName = selectFull;
                                                psi.UseShellExecute = true;
                                                System.Diagnostics.Process.Start(psi);
                                            }
                                            catch { }
                                        };
                                        flpGallery.Controls.Add(thumbPb);
                                    }
                                }
                            }
                        }
                        catch { }
                    }

                    sheetIndex++;
                }

                Log("Done.");
                IncrementPatch();
                ApplyVersionLabels();
            }
            catch (Exception ex)
            {
                Log("ERROR: " + ex.Message);
            }
            finally
            {
                try
                {
                    if (!string.IsNullOrEmpty(tempDir) && Directory.Exists(tempDir))
                        Directory.Delete(tempDir, true);
                }
                catch { }
                btnRun.Text = "Build Sheets";
                btnRun.Enabled = true;
                UseWaitCursor = false;
                Cursor = Cursors.Default;
            }
        }

        private static int ParseInt(string s, int fallback)
        {
            if (s != null)
            {
                int v;
                if (int.TryParse(s.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out v)) return v;
                if (int.TryParse(s.Trim(), NumberStyles.Integer, CultureInfo.CurrentCulture, out v)) return v;
            }
            return fallback;
        }

        private static double ParseDouble(string s, double fallback)
        {
            if (s != null)
            {
                double v;
                if (double.TryParse(s.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out v)) return v;
                if (double.TryParse(s.Trim(), NumberStyles.Float, CultureInfo.CurrentCulture, out v)) return v;
            }
            return fallback;
        }

        private void Log(string s) { txtLog.AppendText(s + Environment.NewLine); txtLog.ScrollToCaret(); }
    }
}
