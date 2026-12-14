using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace QuestApk;

internal class LiveCard : Surface
{
	private Bitmap shot;

	private List<string[]> stats = new List<string[]>();

	private string problem = string.Empty;

	private readonly FlatButton wake;

	public Action WakeRequested;

	public LiveCard(int width)
	{
		BackColor = Theme.Black;
		base.Margin = new Padding(0, 0, 0, Theme.P(8f));
		base.Size = new Size(width, Theme.P(330f));
		wake = new FlatButton("Wake screen", false)
		{
			Bounds = new Rectangle(Theme.P(16f), Theme.P(284f), Theme.P(130f), Theme.P(28f))
		};
		wake.Click += delegate
		{
			Action wakeRequested = WakeRequested;
			if (wakeRequested != null)
			{
				wakeRequested();
			}
		};
		base.Controls.Add(wake);
	}

	public void Update(byte[] png, List<string[]> rows, string problem)
	{
		Bitmap bitmap = null;
		if (png != null)
		{
			try
			{
				bitmap = new Bitmap(new MemoryStream(png));
			}
			catch (Exception)
			{
				bitmap = null;
			}
		}
		Bitmap bitmap2 = shot;
		shot = bitmap;
		bitmap2?.Dispose();
		if (rows != null)
		{
			stats = rows;
		}
		this.problem = problem ?? string.Empty;
		base.Invalidate();
	}

	public void SetStats(List<string[]> rows)
	{
		if (rows != null)
		{
			stats = rows;
		}
		base.Invalidate();
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		base.OnPaint(e);
		Graphics graphics = e.Graphics;
		Theme.Box(graphics, new RectangleF(1f, 1f, base.Width - 3, base.Height - 3), Theme.P(12f), Theme.Card, Theme.Line);
		Theme.Text(graphics, "SCREEN AND PERFORMANCE", 8.5f, bold: true, Theme.Red, new Rectangle(Theme.P(16f), Theme.P(8f), base.Width - Theme.P(32f), Theme.P(20f)), TextFormatFlags.VerticalCenter);
		int num = Theme.P(30f);
		Rectangle rectangle = new Rectangle(Theme.P(16f), Theme.P(66f), Theme.P(200f), Theme.P(200f));
		Theme.Box(graphics, new RectangleF(rectangle.X, rectangle.Y, rectangle.Width, rectangle.Height), Theme.P(6f), Theme.Black, Theme.Line);
		if (shot != null)
		{
			Rectangle src = new Rectangle(0, 0, shot.Width / 2, shot.Height);
			float num2 = Math.Min((float)rectangle.Width / (float)src.Width, (float)rectangle.Height / (float)src.Height);
			int width = (int)((float)src.Width * num2);
			int height = (int)((float)src.Height * num2);
			int x = rectangle.X + (rectangle.Width - width) / 2;
			int y = rectangle.Y + (rectangle.Height - height) / 2;
			graphics.DrawImage(shot, new Rectangle(x, y, width, height), src, GraphicsUnit.Pixel);
		}
		else
		{
			string text = (string.IsNullOrEmpty(problem) ? "No picture yet.\nThe screen may be waking." : problem);
			Theme.Text(graphics, text, 8f, bold: false, Theme.Dim, rectangle, TextFormatFlags.WordBreak | TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter);
		}
		using (Font font = Theme.F(8.5f, bold: false))
		{
			TextRenderer.DrawText(graphics, "Left eye view.", font, new Rectangle(rectangle.X, rectangle.Bottom + Theme.P(2f), rectangle.Width + Theme.P(20f), Theme.P(16f)), Theme.Dim, TextFormatFlags.NoPrefix);
			int num3 = Theme.P(68f);
			foreach (string[] item in stats)
			{
				TextRenderer.DrawText(graphics, item[0], font, new Rectangle(Theme.P(234f), num3, Theme.P(140f), Theme.P(16f)), Theme.Dim, TextFormatFlags.NoPrefix);
				TextRenderer.DrawText(graphics, item[1], font, new Rectangle(Theme.P(364f), num3, base.Width - Theme.P(380f), Theme.P(16f)), Theme.White, TextFormatFlags.NoPrefix | TextFormatFlags.WordBreak);
				num3 += Theme.P(20f);
			}
			TextRenderer.DrawText(graphics, "The FPS graph is drawn inside the headset, not here.", font, new Rectangle(Theme.P(154f), Theme.P(290f), base.Width - Theme.P(170f), Theme.P(16f)), Theme.Dim, TextFormatFlags.NoPrefix);
		}
	}
}
