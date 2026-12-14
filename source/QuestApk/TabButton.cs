using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace QuestApk;

internal class TabButton : Control
{
	public bool Active;

	private bool hover;

	public TabButton(string text)
	{
		Text = text;
		Cursor = Cursors.Hand;
		BackColor = Theme.Black;
		SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, value: true);
	}

	protected override void OnMouseEnter(EventArgs e)
	{
		hover = true;
		Invalidate();
		base.OnMouseEnter(e);
	}

	protected override void OnMouseLeave(EventArgs e)
	{
		hover = false;
		Invalidate();
		base.OnMouseLeave(e);
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics graphics = e.Graphics;
		graphics.Clear(BackColor);
		graphics.SmoothingMode = SmoothingMode.AntiAlias;
		if (Active)
		{
			using SolidBrush brush = new SolidBrush(Theme.Hover);
			graphics.FillRectangle(brush, 0, 0, base.Width, base.Height);
		}
		Color color = (Active ? Theme.White : (hover ? Theme.Red : Theme.Dim));
		Theme.Text(graphics, Text.ToUpper(), 8.5f, bold: true, color, new Rectangle(0, 0, base.Width, base.Height - Theme.P(3f)), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
		using (Pen pen = new Pen(Active ? Theme.Red : Theme.Line, Active ? Math.Max(2f, 2f * Theme.S) : 1f))
		{
			graphics.DrawLine(pen, 0, base.Height - 1, base.Width, base.Height - 1);
		}
	}
}
