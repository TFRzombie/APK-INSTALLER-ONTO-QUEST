using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace QuestApk;

internal static class Theme
{
	public static readonly Color Black = Color.FromArgb(7, 4, 5);

	public static readonly Color Card = Color.FromArgb(19, 11, 13);

	public static readonly Color Hover = Color.FromArgb(34, 15, 18);

	public static readonly Color Line = Color.FromArgb(66, 26, 32);

	public static readonly Color White = Color.FromArgb(248, 244, 245);

	public static readonly Color Dim = Color.FromArgb(158, 128, 133);

	public static readonly Color Red = Color.FromArgb(255, 42, 58);

	public static readonly Color DeepRed = Color.FromArgb(160, 14, 30);

	public static float S = 1f;

	private static readonly FontFamily Mono = PickFont();

	private static FontFamily PickFont()
	{
		try
		{
			return new FontFamily("Consolas");
		}
		catch (Exception)
		{
			return FontFamily.GenericMonospace;
		}
	}

	public static int P(float v)
	{
		return (int)Math.Round(v * S);
	}

	public static Font F(float size, bool bold)
	{
		return new Font(Mono, size * 1.3333f * S, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
	}

	public static Color Alpha(int a, Color c)
	{
		return Color.FromArgb(a, c.R, c.G, c.B);
	}

	public static GraphicsPath Round(RectangleF r, float radius)
	{
		GraphicsPath graphicsPath = new GraphicsPath();
		float num = Math.Min(radius, r.Height / 3f);
		graphicsPath.AddPolygon(new PointF[6]
		{
			new PointF(r.X + num, r.Y),
			new PointF(r.Right, r.Y),
			new PointF(r.Right, r.Bottom - num),
			new PointF(r.Right - num, r.Bottom),
			new PointF(r.X, r.Bottom),
			new PointF(r.X, r.Y + num)
		});
		return graphicsPath;
	}

	public static void Grid(Graphics g, int width, int height)
	{
		using (Pen pen = new Pen(Color.FromArgb(22, Red)))
		{
			for (int i = 0; i < width; i += P(38f))
			{
				g.DrawLine(pen, i, 0, i, height);
			}
		}
		using Pen pen2 = new Pen(Color.FromArgb(12, Red));
		for (int j = 0; j < height; j += Math.Max(3, P(4f)))
		{
			g.DrawLine(pen2, 0, j, width, j);
		}
	}

	public static void Box(Graphics g, RectangleF r, float radius, Color fill, Color border)
	{
		using GraphicsPath path = Round(r, radius);
		using (SolidBrush brush = new SolidBrush(fill))
		{
			g.FillPath(brush, path);
		}
		using Pen pen = new Pen(border, Math.Max(1f, S));
		g.DrawPath(pen, path);
	}

	public static void Text(Graphics g, string s, float size, bool bold, Color color, Rectangle r, TextFormatFlags flags)
	{
		using Font font = F(size, bold);
		TextRenderer.DrawText(g, s, font, r, color, flags | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
	}

	public static void Glow(Graphics g, RectangleF r, Color c, int alpha)
	{
		using GraphicsPath graphicsPath = new GraphicsPath();
		graphicsPath.AddEllipse(r);
		using PathGradientBrush pathGradientBrush = new PathGradientBrush(graphicsPath);
		pathGradientBrush.CenterColor = Alpha(alpha, c);
		pathGradientBrush.SurroundColors = new Color[1] { Alpha(0, c) };
		g.FillPath(pathGradientBrush, graphicsPath);
	}
}
