using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace QuestApk;

internal class Ring : Control
{
	private int tick;

	public double Value;

	public string Center = string.Empty;

	public bool Spinning;

	private Timer t = new Timer();

	internal bool Flowing => t.Enabled;

	public Ring()
	{
		SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, value: true);
		BackColor = Theme.Black;
		t.Interval = 60;
		t.Tick += delegate
		{
			tick++;
			Invalidate();
		};
		Disposed += delegate
		{
			t.Dispose();
		};
	}

	// The rain runs while the panel is on screen. The finish screen keeps it
	// moving; only the white spinning arcs stop with the run.
	public void Start()
	{
		t.Enabled = true;
	}

	public void Stop()
	{
		t.Enabled = false;
	}

	// Only the white arcs are switched by a run. The rain keeps falling while
	// the panel is on screen.
	public void Spin(bool on)
	{
		Spinning = on;
		Invalidate();
	}

	// The rain head for one column. Every tick moves it down; the column speed
	// comes from 7 % 3 so the columns do not fall in a straight line.
	internal static int RainOffset(int tick, int column)
	{
		return tick * (1 + column * 7 % 3) / 2 + column * 13;
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics graphics = e.Graphics;
		graphics.Clear(BackColor);
		int num = Theme.P(16f);
		int num2 = base.Width / num;
		int num3 = base.Height / num;
		using (Font font = Theme.F(8f, bold: false))
		{
			for (int i = 0; i < num2; i++)
			{
				int num4 = RainOffset(tick, i) % (num3 + 8);
				for (int j = 0; j < 7; j++)
				{
					int num5 = num4 - j;
					if (num5 >= 0 && num5 < num3)
					{
						char c = "0123456789ABCDEF"[(i * 31 + num5 * 17 + ((j == 0) ? tick : 0)) % 16];
						using SolidBrush brush = new SolidBrush((j != 0) ? Color.FromArgb(110 - j * 15, Theme.Red) : Color.FromArgb(150, Theme.White));
						graphics.DrawString(c.ToString(), font, brush, i * num, num5 * num);
					}
				}
			}
		}
		graphics.SmoothingMode = SmoothingMode.AntiAlias;
		float num6 = base.Height - Theme.P(12f);
		float num7 = Theme.P(12f);
		RectangleF rect = new RectangleF(((float)base.Width - num6) / 2f, Theme.P(6f), num6, num6);
		using (SolidBrush brush2 = new SolidBrush(Theme.Black))
		{
			graphics.FillEllipse(brush2, rect);
		}
		RectangleF rect2 = RectangleF.Inflate(rect, -Theme.P(18f), -Theme.P(18f));
		for (int k = 0; k < 40; k++)
		{
			using Pen pen = new Pen((!((double)k < Value * 40.0)) ? Theme.Line : Theme.Red, num7);
			graphics.DrawArc(pen, rect2, -90 + k * 9, 6f);
		}
		if (Spinning)
		{
			using Pen pen2 = new Pen(Theme.White, Theme.P(2f));
			RectangleF rect3 = RectangleF.Inflate(rect2, Theme.P(13f), Theme.P(13f));
			graphics.DrawArc(pen2, rect3, tick * 11 % 360, 50f);
			graphics.DrawArc(pen2, rect3, (tick * 11 + 180) % 360, 50f);
		}
		Theme.Text(graphics, Center, 22f, bold: true, Theme.Red, base.ClientRectangle, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
	}
}
