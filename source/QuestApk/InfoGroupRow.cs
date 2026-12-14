using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace QuestApk;

internal class InfoGroupRow : Surface
{
	private readonly InfoGroup group;

	private readonly List<int> heights = new List<int>();

	private readonly int labelWidth;

	private readonly int valueWidth;

	public InfoGroupRow(InfoGroup g, int width)
	{
		group = g;
		BackColor = Theme.Black;
		base.Margin = new Padding(0, 0, 0, Theme.P(8f));
		labelWidth = Theme.P(150f);
		valueWidth = width - labelWidth - Theme.P(36f);
		int num = Theme.P(30f);
		using (Font font = Theme.F(8.5f, bold: false))
		{
			foreach (string[] row in g.Rows)
			{
				int width2 = ((row[0].Length > 0) ? valueWidth : (width - Theme.P(32f)));
				int val = TextRenderer.MeasureText(Soft(row[1]), font, new Size(width2, 2000), TextFormatFlags.NoPrefix | TextFormatFlags.WordBreak).Height;
				int item = Math.Max(Theme.P(19f), val + Theme.P(3f));
				heights.Add(item);
				num += item;
			}
		}
		base.Size = new Size(width, num + Theme.P(10f));
	}

	// Commas and slashes with no space make a value one long word that cannot wrap.
	private static string Soft(string s)
	{
		return s.Replace(", ", ",").Replace(",", ", ").Replace("/ ", "/").Replace("/", "/ ");
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		base.OnPaint(e);
		Graphics graphics = e.Graphics;
		Theme.Box(graphics, new RectangleF(1f, 1f, base.Width - 3, base.Height - 3), Theme.P(12f), Theme.Card, Theme.Line);
		Theme.Text(graphics, group.Title, 8.5f, bold: true, Theme.Red, new Rectangle(Theme.P(16f), Theme.P(8f), base.Width - Theme.P(32f), Theme.P(20f)), TextFormatFlags.VerticalCenter);
		int num = Theme.P(30f);
		for (int i = 0; i < group.Rows.Count; i++)
		{
			string[] array = group.Rows[i];
			int num2 = heights[i];
			if (array[0].Length > 0)
			{
				Theme.Text(graphics, array[0], 8.5f, bold: false, Theme.Dim, new Rectangle(Theme.P(16f), num, labelWidth, num2), TextFormatFlags.VerticalCenter);
				using (Font font = Theme.F(8.5f, bold: false))
				{
					TextRenderer.DrawText(graphics, Soft(array[1]), font, new Rectangle(Theme.P(16f) + labelWidth, num, valueWidth, num2), Theme.White, TextFormatFlags.NoPrefix | TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis);
				}
			}
			else
			{
				Theme.Text(graphics, array[1], 8.5f, bold: false, Theme.White, new Rectangle(Theme.P(16f), num, base.Width - Theme.P(32f), num2), TextFormatFlags.VerticalCenter);
			}
			num += num2;
		}
	}
}
