using System;
using System.Drawing;
using System.Windows.Forms;

namespace QuestApk;

internal class CheckRow : Surface
{
	private readonly Check c;

	public CheckRow(Check check, int width, Action<string> act)
	{
		CheckRow checkRow = this;
		c = check;
		BackColor = Theme.Black;
		base.Margin = new Padding(0, 0, 0, Theme.P(8f));
		int num = width - Theme.P((c.Fix != null) ? 236 : 100);
		using (Font font = Theme.F(8.5f, bold: false))
		{
			int num2 = TextRenderer.MeasureText(c.Detail, font, new Size(num, 1000), TextFormatFlags.NoPrefix | TextFormatFlags.WordBreak).Height;
			base.Size = new Size(width, Math.Max(Theme.P(56f), num2 + Theme.P(38f)));
		}
		if (c.Fix != null)
		{
			FlatButton flatButton = new FlatButton(c.Fix, primary: false)
			{
				BackColor = Theme.Card,
				Bounds = new Rectangle(width - Theme.P(146f), (base.Height - Theme.P(30f)) / 2, Theme.P(134f), Theme.P(30f))
			};
			flatButton.Click += delegate
			{
				act(checkRow.c.Action);
			};
			base.Controls.Add(flatButton);
		}
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		base.OnPaint(e);
		Graphics graphics = e.Graphics;
		Color border = ((c.Level == Level.Fail) ? Theme.White : ((c.Level != Level.Warn) ? Theme.Line : Theme.Dim));
		Theme.Box(graphics, new RectangleF(1f, 1f, base.Width - 3, base.Height - 3), Theme.P(12f), Theme.Card, border);
		Rectangle rectangle = new Rectangle(Theme.P(12f), Theme.P(10f), Theme.P(56f), Theme.P(22f));
		Theme.Box(graphics, rectangle, Theme.P(7f), (c.Level == Level.Ok) ? Theme.Red : ((c.Level != Level.Fail) ? Theme.Black : Theme.White), (c.Level != 0) ? Theme.White : Theme.Red);
		Theme.Text(graphics, (c.Level == Level.Ok) ? "OK" : ((c.Level != Level.Warn) ? "FIX" : "CHECK"), 7.5f, bold: true, (c.Level != Level.Warn) ? Theme.Black : Theme.White, rectangle, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
		int num = base.Width - Theme.P((c.Fix != null) ? 236 : 100);
		Theme.Text(graphics, c.Title, 9.5f, bold: true, Theme.White, new Rectangle(Theme.P(80f), Theme.P(8f), num, Theme.P(22f)), TextFormatFlags.Default);
		using Font font = Theme.F(8.5f, bold: false);
		TextRenderer.DrawText(graphics, c.Detail, font, new Rectangle(Theme.P(80f), Theme.P(31f), num, base.Height - Theme.P(34f)), Theme.Dim, TextFormatFlags.NoPrefix | TextFormatFlags.WordBreak);
	}
}
