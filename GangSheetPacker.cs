using System;
using System.Collections.Generic;
using System.Linq;

namespace FileStitcher
{
    /// <summary>
    /// Skyline (bottom-left, best height increase) with:
    /// - Rotation enabled
    /// - Strict inter-item gutters (leading only; no outer margins)
    /// - Correct LEFT/NEW/RIGHT node splitting
    /// - Tighter left packing: tie-breakers bias smaller X after Y
    /// - Rotation preference: if rotated width < original width, prefer rotated when height-cost ties
    /// </summary>
    public sealed class GangSheetPacker
    {
        public int SheetWidthPx { get; }
        public int MaxSheetHeightPx { get; }
        public int GutterPx { get; }

        public GangSheetPacker(int sheetWidthPx, int maxSheetHeightPx, int gutterPx)
        {
            SheetWidthPx = sheetWidthPx;
            MaxSheetHeightPx = maxSheetHeightPx;
            GutterPx = gutterPx;
        }

        public List<Sheet> Pack(List<ImageItem> items)
        {
            var work = items.Select(i => new WorkItem(i)).ToList();
            // Sort by max dimension then width to stabilize placements
            work.Sort((a, b) =>
            {
                int c = Math.Max(b.W, b.H).CompareTo(Math.Max(a.W, a.H));
                if (c != 0) return c;
                return b.W.CompareTo(a.W);
            });

            var sheets = new List<Sheet>();
            var sheet = NewSheet();

            foreach (var w in work)
            {
                if (!PlaceOnSheet(sheet, w))
                {
                    sheets.Add(sheet);
                    sheet = NewSheet();
                    if (!PlaceOnSheet(sheet, w))
                        throw new InvalidOperationException("Item does not fit on a fresh sheet; adjust sizes or page width.");
                }
            }

            sheets.Add(sheet);
            return sheets;
        }

        private Sheet NewSheet()
        {
            var s = new Sheet(SheetWidthPx, MaxSheetHeightPx, GutterPx);
            s.Skyline.Add(new SkylineNode { X = 0, Y = 0, Width = s.WidthPx });
            return s;
        }

        private bool PlaceOnSheet(Sheet s, WorkItem w)
        {
            Placement best = null;
            EvaluateOrientation(s, w, rotate:false, ref best);
            EvaluateOrientation(s, w, rotate:true, ref best);
            if (best == null) return false;
            CommitPlacement(s, best);
            return true;
        }

        private void EvaluateOrientation(Sheet s, WorkItem w, bool rotate, ref Placement best)
        {
            int rw = rotate ? w.H : w.W;
            int rh = rotate ? w.W : w.H;
            bool rotationNarrower = rotate && (w.H < w.W); // rotated width < original width

            for (int i = 0; i < s.Skyline.Count; i++)
            {
                var node = s.Skyline[i];
                int baseX = node.X;

                // Reserve leading gutter only when not at left edge
                int occW = (baseX > 0) ? (GutterPx + rw) : rw;
                int y = ComputeSkylineY(s, i, occW, out int spanIdx);
                if (y < 0) continue;

                int baseY = y;
                int occH = (baseY > 0) ? (GutterPx + rh) : rh;

                int newHeight = Math.Max(s.UsedHeightPx, baseY + occH);
                if (newHeight > s.MaxHeightPx) continue;

                int placeX = baseX + ((baseX > 0) ? GutterPx : 0);
                int placeY = baseY + ((baseY > 0) ? GutterPx : 0);

                int spanEndX = s.Skyline[spanIdx].X + s.Skyline[spanIdx].Width;
                int waste = spanEndX - (baseX + occW);

                var cand = new Placement
                {
                    Work = w,
                    Rotate = rotate,
                    RotationNarrower = rotationNarrower,
                    BaseX = baseX,
                    BaseY = baseY,
                    PlaceX = placeX,
                    PlaceY = placeY,
                    W = rw,
                    H = rh,
                    OccW = occW,
                    OccH = occH,
                    StartNodeIndex = i,
                    EndNodeIndex = spanIdx,
                    ResultingHeight = newHeight,
                    Waste = waste < 0 ? int.MaxValue : waste
                };

                if (IsBetter(cand, best))
                    best = cand;
            }
        }

        // Heuristic order:
        // 1) Minimize resulting height
        // 2) Lower Y (bottom-most)
        // 3) Smaller X (left-most)  <-- enforces tight left packing
        // 4) Prefer rotation if it makes the item narrower (RotationNarrower true)
        // 5) Less horizontal waste at the end of the span
        private bool IsBetter(Placement cand, Placement best)
        {
            if (best == null) return true;
            if (cand.ResultingHeight != best.ResultingHeight)
                return cand.ResultingHeight < best.ResultingHeight;
            if (cand.PlaceY != best.PlaceY)
                return cand.PlaceY < best.PlaceY;
            if (cand.PlaceX != best.PlaceX)
                return cand.PlaceX < best.PlaceX;
            if (cand.RotationNarrower != best.RotationNarrower)
                return cand.RotationNarrower && !best.RotationNarrower;
            return cand.Waste < best.Waste;
        }

        private int ComputeSkylineY(Sheet s, int startIdx, int occW, out int endIdx)
        {
            int x = s.Skyline[startIdx].X;
            if (x + occW > s.WidthPx) { endIdx = startIdx; return -1; }

            int widthLeft = occW;
            int y = s.Skyline[startIdx].Y;
            endIdx = startIdx;

            int i = startIdx;
            while (widthLeft > 0 && i < s.Skyline.Count)
            {
                y = Math.Max(y, s.Skyline[i].Y);
                if (y >= s.MaxHeightPx) { endIdx = startIdx; return -1; }
                widthLeft -= s.Skyline[i].Width;
                endIdx = i;
                i++;
            }

            if (widthLeft > 0) { endIdx = startIdx; return -1; }
            return y;
        }

        private void CommitPlacement(Sheet s, Placement p)
        {
            var startNode = s.Skyline[p.StartNodeIndex];
            int startX = startNode.X;
            int startY = startNode.Y;
            int startEnd = startNode.X + startNode.Width;

            int leftW = p.BaseX - startX;
            int rightX = p.BaseX + p.OccW;
            int rightW = Math.Max(0, startEnd - rightX);

            int insertIndex = p.StartNodeIndex;
            if (leftW > 0)
            {
                s.Skyline[insertIndex].X = startX;
                s.Skyline[insertIndex].Y = startY;
                s.Skyline[insertIndex].Width = leftW;
                insertIndex++;
            }
            else
            {
                s.Skyline.RemoveAt(insertIndex);
            }

            var newNode = new SkylineNode { X = p.BaseX, Y = p.BaseY + p.OccH, Width = p.OccW };
            s.Skyline.Insert(insertIndex, newNode);
            insertIndex++;

            if (rightW > 0)
            {
                var rightNode = new SkylineNode { X = rightX, Y = startY, Width = rightW };
                s.Skyline.Insert(insertIndex, rightNode);
            }

            int newIndex = insertIndex - 1;
            MergeOverlaps(s, newIndex);
            MergeAdjacentEquals(s);

            s.Placed.Add(new Placed(p.Work.Item, p.PlaceX, p.PlaceY, p.W, p.H, p.Rotate));
            s.UsedHeightPx = Math.Max(s.UsedHeightPx, p.BaseY + p.OccH);
        }

        private void MergeOverlaps(Sheet s, int idxNew)
        {
            var node = s.Skyline[idxNew];
            int nodeEnd = node.X + node.Width;

            for (int i = idxNew + 1; i < s.Skyline.Count; )
            {
                var cur = s.Skyline[i];
                int curEnd = cur.X + cur.Width;

                if (cur.X >= nodeEnd) break;

                if (curEnd <= nodeEnd)
                {
                    s.Skyline.RemoveAt(i);
                }
                else
                {
                    int delta = nodeEnd - cur.X;
                    cur.X = nodeEnd;
                    cur.Width -= delta;
                    break;
                }
            }
        }

        private void MergeAdjacentEquals(Sheet s)
        {
            for (int i = 0; i < s.Skyline.Count - 1; )
            {
                if (s.Skyline[i].Y == s.Skyline[i + 1].Y)
                {
                    s.Skyline[i].Width += s.Skyline[i + 1].Width;
                    s.Skyline.RemoveAt(i + 1);
                }
                else i++;
            }
        }

        private class WorkItem
        {
            public ImageItem Item { get; }
            public int W { get; } // unrotated width
            public int H { get; } // unrotated height
            public WorkItem(ImageItem i) { Item = i; W = i.Width; H = i.Height; }
        }

        private sealed class Placement
        {
            public WorkItem Work;
            public bool Rotate;
            public bool RotationNarrower;
            public int BaseX, BaseY;
            public int PlaceX, PlaceY;
            public int W, H;
            public int OccW, OccH;
            public int StartNodeIndex, EndNodeIndex;
            public int ResultingHeight;
            public int Waste;
        }
    }

    public sealed class Sheet
    {
        public int WidthPx { get; }
        public int MaxHeightPx { get; }
        public int GutterPx { get; }
        public int UsedHeightPx { get; set; }
        public List<SkylineNode> Skyline { get; } = new();
        public List<Placed> Placed { get; } = new();

        public Sheet(int widthPx, int maxHeightPx, int gutterPx)
        {
            WidthPx = widthPx;
            MaxHeightPx = maxHeightPx;
            GutterPx = gutterPx;
            UsedHeightPx = 0;
        }
    }

    public sealed class SkylineNode
    {
        public int X;
        public int Y;
        public int Width;
    }

    public sealed class Placed
    {
        public ImageItem Item { get; }
        public int X { get; }
        public int Y { get; }
        public int Width { get; }
        public int Height { get; }
        public bool Rotated { get; }

        public Placed(ImageItem item, int x, int y, int width, int height, bool rotated)
        {
            Item = item; X = x; Y = y; Width = width; Height = height; Rotated = rotated;
        }
    }
}
