using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Text;

namespace System.Windows.Media.Imaging
{
    public class ClearTypeLetterGlyph
    {
        public struct Item
        {
            public short X;
            public short Y;
            public int Color;
        }

        public char Ch;
        public int Width;
        public int Height;

        //// instruction:
        //// y, x0, xcount, [color 1...color xcount]
        //// end: y=-1
        //public int[] Instructions;

        public Item[] Items;

        public static ClearTypeLetterGlyph CreateSpaceGlyph(GlyphTypeface glyphTypeface, double size)
        {
            return CreateSpaceGlyph(glyphTypeface, size, DpiDetector.DpiXKoef, DpiDetector.DpiYKoef);
        }

        public static ClearTypeLetterGlyph CreateSpaceGlyph(GlyphTypeface glyphTypeface, double size, double dpiXKoef, double dpiYKoef)
        {
            // Advance widths are in DIPs. Letter bitmaps are in window-DPI pixels.
            var spaceWidth = (int)Math.Ceiling(glyphTypeface.AdvanceWidths[glyphTypeface.CharacterToGlyphMap[' ']] * size * dpiXKoef);
            return new ClearTypeLetterGlyph
            {
                Ch = ' ',
                Height = (int)Math.Ceiling(glyphTypeface.Height * size * dpiYKoef),
                Width = spaceWidth,
            };
        }


        public static ClearTypeLetterGlyph CreateGlyph(GlyphTypeface glyphTypeface, System.Drawing.Font font, double size, char ch, Color fontColor, Color bgColor)
        {
            return CreateGlyph(glyphTypeface, font, size, ch, fontColor, bgColor, DpiDetector.DpiXKoef, DpiDetector.DpiYKoef);
        }

        public static ClearTypeLetterGlyph CreateGlyph(GlyphTypeface glyphTypeface, System.Drawing.Font font, double size, char ch, Color fontColor, Color bgColor, double dpiXKoef, double dpiYKoef)
        {
            if (ch == ' ')
            {
                return CreateSpaceGlyph(glyphTypeface, size, dpiXKoef, dpiYKoef);
            }

            int width;
            int height;

            using (var bmp1 = new Bitmap(1, 1, System.Drawing.Imaging.PixelFormat.Format32bppPArgb))
            {
                MatchWindowDpi(bmp1, dpiXKoef, dpiYKoef);
                using (var g = Graphics.FromImage(bmp1))
                {
                    //var sizef = g.MeasureString("" + ch, font, new PointF(0, 0), StringFormat.GenericTypographic);
                    var sizef = g.MeasureString("" + ch, font, new PointF(0, 0), StringFormat.GenericTypographic);
                    width = (int) Math.Ceiling(sizef.Width);
                    height = (int) Math.Ceiling(sizef.Height);
                }
            }

            if (width == 0 || height == 0)
            {
                return null;
            }

            var res = new List<Item>();

            using (var bmp = new System.Drawing.Bitmap(width, height, System.Drawing.Imaging.PixelFormat.Format32bppPArgb))
            {
                MatchWindowDpi(bmp, dpiXKoef, dpiYKoef);
                var fg2 = System.Drawing.Color.FromArgb(fontColor.A, fontColor.R, fontColor.G, fontColor.B);
                var bg2 = System.Drawing.Color.FromArgb(bgColor.A, bgColor.R, bgColor.G, bgColor.B);

                using (var g = System.Drawing.Graphics.FromImage(bmp))
                using (var backgroundBrush = new System.Drawing.SolidBrush(bg2))
                using (var foregroundBrush = new System.Drawing.SolidBrush(fg2))
                {
                    g.FillRectangle(backgroundBrush, new Rectangle(0, 0, width, height));
                    g.DrawString("" + ch, font, foregroundBrush, 0, 0, StringFormat.GenericTypographic);
                }

                for (var y = 0; y < height; y++)
                {
                    for (var x = 0; x < width; x++)
                    {
                        var color = bmp.GetPixel(x, y);
                        if (color != bg2)
                        {
                            res.Add(new Item
                            {
                                X = (short)x,
                                Y = (short)y,
                                Color = WriteableBitmapExtensions.ConvertColor(Color.FromArgb(color.A, color.R, color.G, color.B)),
                            });
                        }
                    }
                }
            }

            //var res = new List<int>();

            //using (var bmp = new System.Drawing.Bitmap(width, height, System.Drawing.Imaging.PixelFormat.Format32bppPArgb))
            //{
            //    var fg2 = System.Drawing.Color.FromArgb(fontColor.A, fontColor.R, fontColor.G, fontColor.B);
            //    var bg2 = System.Drawing.Color.FromArgb(bgColor.A, bgColor.R, bgColor.G, bgColor.B);

            //    using (var g = System.Drawing.Graphics.FromImage(bmp))
            //    {
            //        g.FillRectangle(new System.Drawing.SolidBrush(bg2), new Rectangle(0, 0, width, height));
            //        g.DrawString("" + ch, font, new System.Drawing.SolidBrush(fg2), 0, 0, StringFormat.GenericTypographic);
            //    }

            //    int bgint = WriteableBitmapExtensions.ConvertColor(Color.FromArgb(bgColor.A, bgColor.R, bgColor.G, bgColor.B));
            //    for (int y = 0; y < height; y++)
            //    {
            //        var line = new List<int>();
            //        for (int x = 0; x < width; x++)
            //        {
            //            var color = bmp.GetPixel(x, y);
            //            line.Add(WriteableBitmapExtensions.ConvertColor(Color.FromArgb(color.A, color.R, color.G, color.B)));
            //        }
            //        if (line.All(x => x == bgint)) continue; // all pixels filled with BG color
            //        int minx = line.FindIndex(x => x != bgint);
            //        int maxx = line.FindLastIndex(x => x != bgint);
            //        res.Add(y);
            //        res.Add(minx);
            //        res.Add(maxx - minx + 1);
            //        for (int i = minx; i <= maxx; i++) res.Add(line[i]);
            //    }
            //}

            //res.Add(-1); // end mark

            return new ClearTypeLetterGlyph
                {
                    Width = width,
                    Height = height,
                    Ch = ch,
                    //Instructions = res.ToArray(),
                    Items = res.ToArray(),
                };
        }

        /// <summary>
        /// A new GDI bitmap uses the primary monitor's DPI. The grid bitmap uses
        /// the window DPI, so draw ClearType at that same DPI.
        /// </summary>
        private static void MatchWindowDpi(Bitmap bitmap, double dpiXKoef, double dpiYKoef)
        {
            bitmap.SetResolution(
                (float)(96.0 * dpiXKoef),
                (float)(96.0 * dpiYKoef));
        }
    }
}
