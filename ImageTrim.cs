using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace FileStitcher
{
    public static class ImageTrim
    {
        /// <summary>
        /// Trim transparent or near-white borders WITHOUT using unsafe code.
        /// IMPORTANT: We unlock the bitmap BEFORE drawing/cropping to avoid
        /// 'A generic error occurred in GDI+ / Bitmap region is already locked'.
        /// </summary>
        public static Bitmap TrimBorders(Bitmap src, byte alphaThreshold = 5, byte nearWhiteThreshold = 250)
        {
            if (src == null) throw new ArgumentNullException(nameof(src));

            // Normalize to 32bpp ARGB to simplify indexing
            using var argb = new Bitmap(src.Width, src.Height, PixelFormat.Format32bppArgb);
            argb.SetResolution(src.HorizontalResolution, src.VerticalResolution);
            using (var g = Graphics.FromImage(argb))
            {
                g.Clear(Color.Transparent);
                g.DrawImage(src, new Rectangle(0, 0, src.Width, src.Height));
            }

            var rect = new Rectangle(0, 0, argb.Width, argb.Height);
            var data = argb.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);

            int w = data.Width;
            int h = data.Height;
            int stride = data.Stride;
            int bytes = stride * h;
            var buffer = new byte[bytes];
            Marshal.Copy(data.Scan0, buffer, 0, bytes);

            bool RowEmpty(int y)
            {
                int rowStart = y * stride;
                for (int x = 0; x < w; x++)
                {
                    int idx = rowStart + x * 4;
                    byte b = buffer[idx + 0];
                    byte g = buffer[idx + 1];
                    byte r = buffer[idx + 2];
                    byte a = buffer[idx + 3];
                    if (!IsEmpty(r,g,b,a, alphaThreshold, nearWhiteThreshold))
                        return false;
                }
                return true;
            }

            bool ColEmpty(int x, int top, int bottom)
            {
                for (int y = top; y <= bottom; y++)
                {
                    int idx = y * stride + x * 4;
                    byte b = buffer[idx + 0];
                    byte g = buffer[idx + 1];
                    byte r = buffer[idx + 2];
                    byte a = buffer[idx + 3];
                    if (!IsEmpty(r,g,b,a, alphaThreshold, nearWhiteThreshold))
                        return false;
                }
                return true;
            }

            int top = 0, left = 0, right = w - 1, bottom = h - 1;

            while (top <= bottom && RowEmpty(top)) top++;
            while (bottom >= top && RowEmpty(bottom)) bottom--;
            while (left <= right && ColEmpty(left, top, bottom)) left++;
            while (right >= left && ColEmpty(right, top, bottom)) right--;

            // UNLOCK BEFORE ANY DRAW/CROP OPERATIONS
            argb.UnlockBits(data);

            if (left > right || top > bottom)
            {
                // Entire image empty -> return 1x1 transparent
                var blank = new Bitmap(1, 1, PixelFormat.Format32bppArgb);
                blank.SetResolution(src.HorizontalResolution, src.VerticalResolution);
                return blank;
            }

            if (left == 0 && top == 0 && right == w - 1 && bottom == h - 1)
            {
                // Nothing to trim; return clone
                var clone = new Bitmap(src.Width, src.Height, PixelFormat.Format32bppArgb);
                clone.SetResolution(src.HorizontalResolution, src.VerticalResolution);
                using var g2 = Graphics.FromImage(clone);
                g2.Clear(Color.Transparent);
                g2.DrawImage(src, new Rectangle(0, 0, src.Width, src.Height));
                return clone;
            }

            // Crop safely using Clone after unlock
            var srcRect = Rectangle.FromLTRB(left, top, right + 1, bottom + 1);
            var trimmed = argb.Clone(srcRect, PixelFormat.Format32bppArgb);
            trimmed.SetResolution(src.HorizontalResolution, src.VerticalResolution);
            return trimmed;
        }

        private static bool IsEmpty(byte r, byte g, byte b, byte a, byte alphaThreshold, byte nearWhiteThreshold)
        {
            if (a <= alphaThreshold) return true;
            if (a >= 250 && r >= nearWhiteThreshold && g >= nearWhiteThreshold && b >= nearWhiteThreshold) return true;
            return false;
        }
    }
}
