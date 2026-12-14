using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace QuestApk;

// The compatibility dashboard. It is read-only: the only actions are a network
// refresh, a copy of the text, and a link to the project page.
internal class CompatCard : Surface
{
	private readonly List<string[]> rows;

	private readonly string status;

	private readonly int rowWidth;

	private readonly List<int> heights = new List<int>();

	public CompatCard(RootInfo info, int width, Action<string> act)
	{
		rows = Root.DashboardRows(info);
		status = info.Status;
		BackColor = Theme.Black;
		base.Margin = new Padding(0, 0, 0, Theme.P(8f));
		rowWidth = width - Theme.P(32f);
		int num = Theme.P(48f);
		using (Font font = Theme.F(8.5f, bold: false))
		{
			foreach (string[] row in rows)
			{
				int item = TextRenderer.MeasureText(row[1], font, new Size(rowWidth, 2000), TextFormatFlags.NoPrefix | TextFormatFlags.WordBreak).Height + Theme.P(15f);
				heights.Add(item);
				num += item;
			}
		}
		int num2 = Theme.P(34f) + num + Theme.P(4f);
		base.Size = new Size(width, num2 + Theme.P(38f));
		// All button values are already in pixels. Add() must not scale them again.
		int num3 = Theme.P(16f);
		int num4 = Theme.P(8f);
		int num5 = (width - num3 * 2 - num4 * 2) / 3;
		Add("Refresh data", primary: true, num3, num2, num5, "compat-refresh", act);
		Add("Copy dashboard", primary: false, num3 + num5 + num4, num2, num5, "compat-copy", act);
		Add("Project page", primary: false, num3 + (num5 + num4) * 2, num2, num5, "project", act);
	}

	private void Add(string text, bool primary, int x, int y, int w, string key, Action<string> act)
	{
		FlatButton flatButton = new FlatButton(text, primary)
		{
			Bounds = new Rectangle(x, y, w, Theme.P(30f))
		};
		flatButton.Click += delegate
		{
			act(key);
		};
		base.Controls.Add(flatButton);
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		base.OnPaint(e);
		Graphics graphics = e.Graphics;
		Theme.Box(graphics, new RectangleF(1f, 1f, base.Width - 3, base.Height - 3), Theme.P(12f), Theme.Card, Theme.Line);
		Theme.Text(graphics, "ROOT COMPATIBILITY DASHBOARD", 8.5f, bold: true, Theme.Red, new Rectangle(Theme.P(16f), Theme.P(8f), base.Width - Theme.P(150f), Theme.P(20f)), TextFormatFlags.VerticalCenter);
		DrawStatus(graphics);
		int num = Theme.P(38f);
		using Font font = Theme.F(8.5f, bold: false);
		for (int i = 0; i < rows.Count; i++)
		{
			Theme.Text(graphics, rows[i][0], 7.5f, bold: true, Theme.Dim, new Rectangle(Theme.P(16f), num, rowWidth, Theme.P(13f)), TextFormatFlags.VerticalCenter);
			TextRenderer.DrawText(graphics, rows[i][1], font, new Rectangle(Theme.P(16f), num + Theme.P(13f), rowWidth, heights[i]), Theme.White, TextFormatFlags.NoPrefix | TextFormatFlags.WordBreak);
			num += heights[i];
		}
	}

	private void DrawStatus(Graphics graphics)
	{
		Color color = StatusColor();
		Color back = Theme.Black;
		bool flag = status == "SUPPORTED" || status == "UNSUPPORTED" || status == "VERIFICATION REQUIRED" || status == "EXPERIMENTAL";
		if (status == "SUPPORTED")
		{
			back = Theme.White;
		}
		else if (status == "UNSUPPORTED" || status == "VERIFICATION REQUIRED")
		{
			back = Theme.Red;
		}
		using Font font = Theme.F(7.5f, bold: true);
		int num = TextRenderer.MeasureText(status, font).Width + Theme.P(18f);
		Rectangle rectangle = new Rectangle(base.Width - Theme.P(16f) - num, Theme.P(8f), num, Theme.P(20f));
		using (SolidBrush brush = new SolidBrush(flag ? back : Theme.Black))
		{
			graphics.FillRectangle(brush, rectangle);
		}
		using (Pen pen = new Pen(flag ? back : Theme.Line))
		{
			graphics.DrawRectangle(pen, rectangle);
		}
		Theme.Text(graphics, status, 7.5f, bold: true, color, rectangle, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
	}

	private Color StatusColor()
	{
		switch (status)
		{
		case "SUPPORTED":
			return Theme.Black;
		case "UNSUPPORTED":
		case "VERIFICATION REQUIRED":
			return Theme.White;
		case "EXPERIMENTAL":
			return Theme.Red;
		default:
			return Theme.Dim;
		}
	}
}
