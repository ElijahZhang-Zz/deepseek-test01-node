using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;

namespace MojiIcon
{
    internal static class IconMaker
    {
        private static readonly int[] Sizes = new int[] { 16, 24, 32, 48, 64, 128, 256 };

        [STAThread]
        private static void Main()
        {
            string root = Directory.GetCurrentDirectory();
            string assets = Path.Combine(root, "assets");
            Directory.CreateDirectory(assets);

            List<byte[]> images = new List<byte[]>();
            foreach (int size in Sizes)
            {
                using (Bitmap bitmap = Draw(size))
                {
                    using (MemoryStream stream = new MemoryStream())
                    {
                        bitmap.Save(stream, ImageFormat.Png);
                        images.Add(stream.ToArray());
                    }
                    if (size == 256)
                    {
                        bitmap.Save(Path.Combine(assets, "icon-256.png"), ImageFormat.Png);
                    }
                }
            }

            string iconPath = Path.Combine(assets, "icon.ico");
            using (FileStream stream = File.Create(iconPath))
            {
                using (BinaryWriter writer = new BinaryWriter(stream))
                {
                    writer.Write((ushort)0);
                    writer.Write((ushort)1);
                    writer.Write((ushort)Sizes.Length);

                    int offset = 6 + 16 * Sizes.Length;
                    for (int i = 0; i < Sizes.Length; i++)
                    {
                        int size = Sizes[i];
                        byte[] data = images[i];
                        writer.Write((byte)(size >= 256 ? 0 : size));
                        writer.Write((byte)(size >= 256 ? 0 : size));
                        writer.Write((byte)0);
                        writer.Write((byte)0);
                        writer.Write((ushort)1);
                        writer.Write((ushort)32);
                        writer.Write(data.Length);
                        writer.Write(offset);
                        offset += data.Length;
                    }

                    foreach (byte[] data in images)
                    {
                        writer.Write(data);
                    }
                }
            }

            Console.WriteLine("icon.ico 已生成：" + iconPath);
            Console.WriteLine("尺寸：" + string.Join(", ", Array.ConvertAll(Sizes, delegate(int n) { return n.ToString(); })));
        }

        private static Bitmap Draw(int size)
        {
            Bitmap bitmap = new Bitmap(size, size, PixelFormat.Format32bppArgb);
            using (Graphics graphics = Graphics.FromImage(bitmap))
            {
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
                graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                graphics.Clear(Color.Transparent);

                float inset = Math.Max(1f, size * 0.035f);
                RectangleF rect = new RectangleF(inset, inset, size - inset * 2f, size - inset * 2f);
                float radius = size * 0.235f;

                using (GraphicsPath path = Rounded(rect, radius))
                using (LinearGradientBrush brush = new LinearGradientBrush(
                    new RectangleF(0, 0, size, size),
                    Color.FromArgb(199, 108, 75),
                    Color.FromArgb(166, 74, 46),
                    90f))
                {
                    graphics.FillPath(brush, path);
                }

                if (size >= 32)
                {
                    using (GraphicsPath path = Rounded(rect, radius))
                    using (Pen pen = new Pen(Color.FromArgb(46, 255, 255, 255), Math.Max(1f, size * 0.012f)))
                    {
                        graphics.DrawPath(pen, path);
                    }
                }

                float fontSize = size * 0.535f;
                Font font = CreateFont(fontSize, FontStyle.Bold);
                if (font != null)
                {
                    using (font)
                    using (StringFormat format = new StringFormat())
                    {
                        format.Alignment = StringAlignment.Center;
                        format.LineAlignment = StringAlignment.Center;
                        format.FormatFlags = StringFormatFlags.NoClip | StringFormatFlags.NoWrap;
                        RectangleF textRect = new RectangleF(0, size * 0.012f, size, size * 0.976f);
                        graphics.DrawString("墨", font, Brushes.White, textRect, format);
                    }
                }

                // A tiny cream dot adds warmth at larger sizes without cluttering small ones.
                if (size >= 48)
                {
                    float dot = size * 0.075f;
                    using (SolidBrush dotBrush = new SolidBrush(Color.FromArgb(238, 216, 193)))
                    {
                        graphics.FillEllipse(dotBrush, size - dot - size * 0.105f, size - dot - size * 0.105f, dot, dot);
                    }
                }
            }
            return bitmap;
        }

        private static Font CreateFont(float pixelSize, FontStyle style)
        {
            string[] candidates = new string[] { "Microsoft YaHei UI", "Microsoft YaHei", "SimHei", "Arial" };
            foreach (string name in candidates)
            {
                try
                {
                    FontFamily family = new FontFamily(name);
                    Font font = new Font(family, pixelSize, style, GraphicsUnit.Pixel);
                    family.Dispose();
                    return font;
                }
                catch
                {
                }
            }
            return new Font(FontFamily.GenericSansSerif, pixelSize, style, GraphicsUnit.Pixel);
        }

        private static GraphicsPath Rounded(RectangleF rect, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            float diameter = radius * 2f;
            path.AddArc(rect.X, rect.Y, diameter, diameter, 180, 90);
            path.AddArc(rect.Right - diameter, rect.Y, diameter, diameter, 270, 90);
            path.AddArc(rect.Right - diameter, rect.Bottom - diameter, diameter, diameter, 0, 90);
            path.AddArc(rect.X, rect.Bottom - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
