using System;
using System.Drawing;
using System.Windows.Forms;

namespace QuestApk;

// A small on/off chip for one ready headset. It uses the same selection set as
// the checkboxes on the APK Installer tab, so both screens always agree.
internal class TargetChip : Surface
{
	private readonly string label;

	private readonly Action changed;

	private bool on;

	public string Serial;

	public TargetChip(Headset headset, bool on, Action changed)
	{
		Serial = headset.Serial;
		this.on = on;
		this.changed = changed;
		string tail = ((headset.Serial.Length <= 4) ? headset.Serial : headset.Serial.Substring(headset.Serial.Length - 4));
		label = headset.Name + " " + tail;
		using (Font font = Theme.F(8.5f, bold: false))
		{
			int width = TextRenderer.MeasureText(label, font).Width + Theme.P(42f);
			base.Size = new Size(Math.Max(Theme.P(96f), Math.Min(width, Theme.P(210f))), Theme.P(28f));
		}
		BackColor = Theme.Black;
		base.Margin = new Padding(0, 0, Theme.P(6f), 0);
		Cursor = Cursors.Hand;
	}

	public bool On
	{
		get
		{
			return on;
		}
		set
		{
			if (on != value)
			{
				on = value;
				Invalidate();
			}
		}
	}

	protected override void OnMouseClick(MouseEventArgs e)
	{
		if (e.Button == MouseButtons.Left)
		{
			on = !on;
			Invalidate();
			changed?.Invoke();
		}
		base.OnMouseClick(e);
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		base.OnPaint(e);
		Graphics graphics = e.Graphics;
		Theme.Box(graphics, new RectangleF(1f, 1f, base.Width - 3, base.Height - 3), Theme.P(9f), on ? Color.FromArgb(46, 10, 15) : Theme.Card, on ? Theme.Red : Theme.Line);
		Rectangle box = new Rectangle(Theme.P(8f), Theme.P(7f), Theme.P(14f), Theme.P(14f));
		using (SolidBrush brush = new SolidBrush(on ? Theme.Red : Theme.Black))
		{
			graphics.FillRectangle(brush, box);
		}
		using (Pen pen = new Pen(on ? Theme.Red : Theme.Dim, 1f * Theme.S))
		{
			graphics.DrawRectangle(pen, box);
		}
		if (on)
		{
			Theme.Text(graphics, "X", 7.5f, bold: true, Theme.Black, box, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
		}
		Theme.Text(graphics, label, 8.5f, on, on ? Theme.White : Theme.Dim, new Rectangle(Theme.P(28f), 0, base.Width - Theme.P(34f), base.Height), TextFormatFlags.VerticalCenter | TextFormatFlags.Default);
	}
}
