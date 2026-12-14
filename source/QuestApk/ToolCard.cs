using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace QuestApk;

internal class ToolCard : Surface
{
	private readonly string title;

	private readonly string description;

	private readonly string status;

	public ToolCard(string title, string description, string status, string[][] actions, Action<string> act, int width)
	{
		this.title = title;
		this.description = description;
		this.status = status;
		BackColor = Theme.Black;
		base.Margin = new Padding(0, 0, 0, Theme.P(8f));
		int num = Theme.P(16f);
		int num2 = 0;
		using (Font font = Theme.F(8.5f, bold: false))
		{
			// A long report must be measured and drawn in full. A 1000 px box cut the
			// end of the safe report off the card before.
			num2 = TextRenderer.MeasureText(description, font, new Size(width - Theme.P(32f), 20000), TextFormatFlags.NoPrefix | TextFormatFlags.WordBreak).Height;
		}
		int num3 = Theme.P(32f) + num2 + ((status.Length > 0) ? (Theme.P(10f) + Theme.P(15f) * (status.Split('\n').Length + 1)) : 0) + Theme.P(12f);
		int num4 = Theme.P(38f);
		base.Size = new Size(width, num3 + num4);
		if (actions.Length != 0)
		{
			int num5 = (width - Theme.P(32f) - Theme.P(8f) * (actions.Length - 1)) / actions.Length;
			int num6 = num3;
			for (int i = 0; i < actions.Length; i++)
			{
				FlatButton flatButton = new FlatButton(actions[i][0], i == 0)
				{
					Bounds = new Rectangle(Theme.P(16f) + i * (num5 + Theme.P(8f)), num6, num5, Theme.P(30f))
				};
				string key = actions[i][1];
				flatButton.Click += delegate
				{
					act(key);
				};
				base.Controls.Add(flatButton);
			}
		}
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		base.OnPaint(e);
		Graphics graphics = e.Graphics;
		Theme.Box(graphics, new RectangleF(1f, 1f, base.Width - 3, base.Height - 3), Theme.P(12f), Theme.Card, Theme.Line);
		Theme.Text(graphics, title, 8.5f, bold: true, Theme.Red, new Rectangle(Theme.P(16f), Theme.P(8f), base.Width - Theme.P(32f), Theme.P(20f)), TextFormatFlags.VerticalCenter);
		int num = Theme.P(30f);
		using (Font font = Theme.F(8.5f, bold: false))
		{
			int height = TextRenderer.MeasureText(description, font, new Size(base.Width - Theme.P(32f), 20000), TextFormatFlags.NoPrefix | TextFormatFlags.WordBreak).Height;
			TextRenderer.DrawText(graphics, description, font, new Rectangle(Theme.P(16f), num, base.Width - Theme.P(32f), height + Theme.P(8f)), Theme.White, TextFormatFlags.NoPrefix | TextFormatFlags.WordBreak);
			num += height + Theme.P(8f);
			if (status.Length > 0)
			{
				TextRenderer.DrawText(graphics, status, font, new Rectangle(Theme.P(16f), num, base.Width - Theme.P(32f), 1000), Theme.Dim, TextFormatFlags.NoPrefix | TextFormatFlags.WordBreak);
			}
		}
	}
}
