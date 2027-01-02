using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using Bolsover.Gears.Gui.DragDrop;

namespace Bolsover.Gears.Gui.Views
{
    public static class PartIconFactory
    {
        public static Image Create(PartSpec part, int size)
        {
            if (part == null) throw new ArgumentNullException(nameof(part));
            if (size < 12) throw new ArgumentOutOfRangeException(nameof(size), "An icon must be at least 12 pixels wide.");

            var image = new Bitmap(size, size);
            using (var graphics = Graphics.FromImage(image))
            using (var fill = new SolidBrush(Color.FromArgb(65, 106, 148)))
            using (var line = new Pen(Color.FromArgb(42, 59, 76), Math.Max(1f, size / 24f)))
            using (var light = new Pen(Color.FromArgb(218, 231, 242), Math.Max(1f, size / 28f)))
            {
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                graphics.Clear(Color.Transparent);
                switch (part.Kind)
                {
                    case PartKind.Shaft:
                        DrawShaft(graphics, line, light, size);
                        break;
                    case PartKind.Rack:
                        DrawRack(graphics, fill, line, size);
                        break;
                    case PartKind.Worm:
                        DrawWorm(graphics, fill, line, size);
                        break;
                    case PartKind.TimingPulley:
                        DrawPulley(graphics, fill, line, light, size);
                        break;
                    case PartKind.Bevel:
                    case PartKind.SpiralBevel:
                    case PartKind.ZerolBevel:
                    case PartKind.HypoidPinion:
                        DrawBevel(graphics, fill, line, size);
                        break;
                    case PartKind.CycloidalWheel:
                    case PartKind.WormWheel:
                        DrawWheel(graphics, fill, line, light, size);
                        if (part.Kind == PartKind.WormWheel) DrawWorm(graphics, fill, line, size, true);
                        break;
                    case PartKind.Sprocket:
                        DrawWheel(graphics, fill, line, light, size);
                        break;
                    default:
                        DrawWheel(graphics, fill, line, light, size);
                        if (part.Kind == PartKind.Helical) DrawHelix(graphics, line, size);
                        break;
                }
            }

            return image;
        }

        private static void DrawWheel(Graphics graphics, Brush fill, Pen line, Pen light, int size)
        {
            var center = size / 2f;
            var radius = size * 0.34f;
            var points = new PointF[24];
            for (var index = 0; index < points.Length; index++)
            {
                var angle = index * Math.PI * 2.0 / points.Length - Math.PI / 2.0;
                var pointRadius = index % 2 == 0 ? radius : radius * 0.82f;
                points[index] = new PointF(center + (float)Math.Cos(angle) * pointRadius,
                    center + (float)Math.Sin(angle) * pointRadius);
            }

            graphics.FillPolygon(fill, points);
            graphics.DrawPolygon(line, points);
            graphics.FillEllipse(Brushes.WhiteSmoke, center - radius * 0.42f, center - radius * 0.42f,
                radius * 0.84f, radius * 0.84f);
            graphics.DrawEllipse(line, center - radius * 0.42f, center - radius * 0.42f,
                radius * 0.84f, radius * 0.84f);
            graphics.DrawEllipse(light, center - radius * 0.18f, center - radius * 0.18f,
                radius * 0.36f, radius * 0.36f);
        }

        private static void DrawShaft(Graphics graphics, Pen line, Pen light, int size)
        {
            var y = size * 0.5f;
            graphics.DrawLine(line, size * 0.12f, y, size * 0.88f, y);
            graphics.DrawLine(light, size * 0.2f, y - size * 0.12f, size * 0.8f, y - size * 0.12f);
            graphics.DrawLine(line, size * 0.2f, y - size * 0.17f, size * 0.2f, y + size * 0.17f);
            graphics.DrawLine(line, size * 0.8f, y - size * 0.17f, size * 0.8f, y + size * 0.17f);
        }

        private static void DrawRack(Graphics graphics, Brush fill, Pen line, int size)
        {
            var left = size * 0.12f;
            var right = size * 0.88f;
            var baseY = size * 0.72f;
            var topY = size * 0.5f;
            graphics.FillRectangle(fill, left, baseY, right - left, size * 0.12f);
            graphics.DrawRectangle(line, left, baseY, right - left, size * 0.12f);
            var toothWidth = size * 0.12f;
            for (var x = left; x + toothWidth <= right; x += toothWidth)
            {
                graphics.FillPolygon(fill, new[]
                {
                    new PointF(x, baseY), new PointF(x + toothWidth * 0.5f, topY), new PointF(x + toothWidth, baseY)
                });
                graphics.DrawLine(line, x, baseY, x + toothWidth * 0.5f, topY);
                graphics.DrawLine(line, x + toothWidth * 0.5f, topY, x + toothWidth, baseY);
            }
        }

        private static void DrawWorm(Graphics graphics, Brush fill, Pen line, int size, bool small = false)
        {
            var left = size * (small ? 0.53f : 0.16f);
            var top = size * (small ? 0.43f : 0.34f);
            var width = size * (small ? 0.38f : 0.68f);
            var height = size * (small ? 0.16f : 0.32f);
            var cap = height * 0.8f;
            graphics.FillRectangle(fill, left + cap * 0.5f, top, width - cap, height);
            graphics.FillEllipse(fill, left, top, cap, height);
            graphics.FillEllipse(fill, left + width - cap, top, cap, height);
            graphics.DrawLine(line, left + cap * 0.5f, top, left + width - cap * 0.5f, top);
            graphics.DrawLine(line, left + cap * 0.5f, top + height, left + width - cap * 0.5f, top + height);
            graphics.DrawArc(line, left, top, cap, height, 90, 180);
            graphics.DrawArc(line, left + width - cap, top, cap, height, -90, 180);
            for (var x = left + width * 0.2f; x < left + width * 0.9f; x += width * 0.2f)
            {
                graphics.DrawLine(line, x, top + height, x + height * 0.55f, top);
            }
        }

        private static void DrawPulley(Graphics graphics, Brush fill, Pen line, Pen light, int size)
        {
            var inset = size * 0.16f;
            var diameter = size - inset * 2;
            graphics.FillEllipse(fill, inset, inset, diameter, diameter);
            graphics.DrawEllipse(line, inset, inset, diameter, diameter);
            graphics.DrawEllipse(light, inset + size * 0.08f, inset + size * 0.08f,
                diameter - size * 0.16f, diameter - size * 0.16f);
            graphics.FillEllipse(Brushes.WhiteSmoke, size * 0.4f, size * 0.4f, size * 0.2f, size * 0.2f);
            graphics.DrawEllipse(line, size * 0.4f, size * 0.4f, size * 0.2f, size * 0.2f);
        }

        private static void DrawBevel(Graphics graphics, Brush fill, Pen line, int size)
        {
            var points = new[]
            {
                new PointF(size * 0.5f, size * 0.12f),
                new PointF(size * 0.15f, size * 0.78f),
                new PointF(size * 0.85f, size * 0.78f)
            };
            graphics.FillPolygon(fill, points);
            graphics.DrawPolygon(line, points);
            graphics.DrawEllipse(line, size * 0.17f, size * 0.68f, size * 0.66f, size * 0.2f);
            for (var index = 1; index <= 4; index++)
            {
                var y = size * (0.25f + index * 0.1f);
                var halfWidth = (y - size * 0.12f) * 0.48f;
                graphics.DrawLine(line, size * 0.5f - halfWidth, y, size * 0.5f + halfWidth, y);
            }
        }

        private static void DrawHelix(Graphics graphics, Pen line, int size)
        {
            var center = size / 2f;
            var radius = size * 0.26f;
            var state = graphics.Save();
            graphics.SetClip(new RectangleF(center - radius, center - radius, radius * 2, radius * 2));
            for (var offset = -size; offset <= size; offset += Math.Max(4, size / 6))
            {
                graphics.DrawLine(line, offset, size, offset + size, 0);
            }

            graphics.Restore(state);
        }
    }
}
