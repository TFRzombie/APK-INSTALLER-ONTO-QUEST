using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace QuestApk;

internal class FlatButton : Control
{
	public bool Primary;

	private bool hover;

	private bool down;

	public FlatButton(string text, bool primary)
	{
		Text = text;
		Primary = primary;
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
		hover = (down = false);
		Invalidate();
		base.OnMouseLeave(e);
	}

	protected override void OnMouseDown(MouseEventArgs e)
	{
		down = true;
		Invalidate();
		base.OnMouseDown(e);
	}

	protected override void OnMouseUp(MouseEventArgs e)
	{
		down = false;
		Invalidate();
		base.OnMouseUp(e);
	}

	// Lets the self-test press a button without a mouse. It runs the same Click
	// handlers that a user would run.
	internal void Press()
	{
		if (base.Enabled)
		{
			OnClick(EventArgs.Empty);
		}
	}

	protected override void OnEnabledChanged(EventArgs e)
	{
		Invalidate();
		base.OnEnabledChanged(e);
	}

	protected override void OnTextChanged(EventArgs e)
	{
		Invalidate();
		base.OnTextChanged(e);
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics graphics = e.Graphics;
		graphics.Clear(BackColor);
		graphics.SmoothingMode = SmoothingMode.AntiAlias;
		RectangleF r = new RectangleF(1f, 1f, base.Width - 3, base.Height - 3);
		float radius = Math.Min(Theme.P(12f), r.Height / 2f);
		Color color;
		if (Primary && base.Enabled)
		{
			using (GraphicsPath path = Theme.Round(r, radius))
			{
				using LinearGradientBrush brush = new LinearGradientBrush(new Rectangle(0, 0, base.Width, base.Height), (!hover) ? Theme.Red : Color.FromArgb(255, 110, 120), (!hover) ? Theme.DeepRed : Theme.Red, (!down) ? 90f : 0f);
				graphics.FillPath(brush, path);
			}
			color = Theme.Black;
		}
		else
		{
			Theme.Box(graphics, r, radius, (!hover || !base.Enabled) ? Theme.Card : Theme.Hover, (!base.Enabled) ? Theme.Line : ((!hover) ? Theme.Line : Theme.Red));
			color = ((!base.Enabled) ? Theme.Dim : ((!hover) ? Theme.White : Theme.Red));
		}
		Theme.Text(graphics, Text.ToUpper(), (!Primary) ? 8.5f : 10.5f, bold: true, color, base.ClientRectangle, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
	}
}
