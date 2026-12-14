using System;
using System.Drawing;
using System.Windows.Forms;

namespace QuestApk;

internal class DeviceCard : Surface
{
	public Headset H;

	private bool isChecked;

	private bool hover;

	private readonly Action changed;

	private readonly Action info;

	private readonly Action openTools;

	private readonly Action openRoot;

	private readonly Action openDev;

	private readonly Action help;

	public bool Ready => H.State == State.Ready;

	public bool Checked
	{
		get
		{
			return isChecked;
		}
		set
		{
			if (Ready && isChecked != value)
			{
				isChecked = value;
				Invalidate();
				changed();
			}
		}
	}

	public DeviceCard(Headset h, bool selected, int width, Action changed, Action help, Action info, Action openTools, Action openRoot, Action openDev)
	{
		H = h;
		this.changed = changed;
		this.info = info;
		this.openTools = openTools;
		this.openRoot = openRoot;
		this.openDev = openDev;
		this.help = help;
		isChecked = selected && h.State == State.Ready;
		base.Size = new Size(width, Theme.P(64f));
		BackColor = Theme.Black;
		base.Margin = new Padding(0, 0, 0, Theme.P(8f));
		if (Ready)
		{
			Cursor = Cursors.Hand;
			FlatButton toolsButton = new FlatButton("Tools", primary: false)
			{
				Bounds = new Rectangle(width - Theme.P(96f), Theme.P(38f), Theme.P(80f), Theme.P(22f)),
				BackColor = Theme.Card
			};
			toolsButton.Click += delegate
			{
				openTools();
			};
			base.Controls.Add(toolsButton);
			FlatButton rootButton = new FlatButton("Root", primary: false)
			{
				Bounds = new Rectangle(width - Theme.P(184f), Theme.P(38f), Theme.P(80f), Theme.P(22f)),
				BackColor = Theme.Card
			};
			rootButton.Click += delegate
			{
				openRoot();
			};
			base.Controls.Add(rootButton);
			return;
		}
		FlatButton devButton = new FlatButton("Dev mode", primary: false)
		{
			Bounds = new Rectangle(width - Theme.P(216f), Theme.P(32f), Theme.P(96f), Theme.P(26f)),
			BackColor = Theme.Card
		};
		devButton.Click += delegate
		{
			openDev();
		};
		base.Controls.Add(devButton);
		FlatButton flatButton = new FlatButton("How to fix", primary: false)
		{
			Bounds = new Rectangle(width - Theme.P(112f), Theme.P(32f), Theme.P(96f), Theme.P(26f)),
			BackColor = Theme.Card
		};
		flatButton.Click += delegate
		{
			help();
		};
		base.Controls.Add(flatButton);
	}

	protected override void OnMouseClick(MouseEventArgs e)
	{
		if (Ready)
		{
			// The square picks the headset for install. The rest of the card opens its details.
			Rectangle box = new Rectangle(Theme.P(10f), Theme.P(12f), Theme.P(50f), Theme.P(40f));
			if (box.Contains(e.Location))
			{
				Checked = !Checked;
			}
			else
			{
				info?.Invoke();
			}
		}
		else
		{
			// No details without ADB, so a click on a headset that needs work shows the fix.
			if (e.X > Theme.P(60f))
			{
				help?.Invoke();
			}
		}
		base.OnMouseClick(e);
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
		base.OnPaint(e);
		Graphics graphics = e.Graphics;
		RectangleF r = new RectangleF(1f, 1f, base.Width - 3, base.Height - 3);
		Theme.Box(graphics, r, Theme.P(14f), isChecked ? Color.FromArgb(46, 10, 15) : ((!hover || !Ready) ? Theme.Card : Theme.Hover), isChecked ? Theme.Red : ((!hover || !Ready) ? Theme.Line : Theme.DeepRed));
		Rectangle rectangle = new Rectangle(Theme.P(16f), Theme.P(20f), Theme.P(28f), Theme.P(24f));
		using (SolidBrush brush = new SolidBrush((!isChecked) ? Theme.Black : Theme.Red))
		{
			graphics.FillRectangle(brush, rectangle);
		}
		using (Pen pen = new Pen((!Ready) ? Theme.White : Theme.Red, 2f * Theme.S))
		{
			graphics.DrawRectangle(pen, rectangle);
		}
		Theme.Text(graphics, (!Ready) ? "!" : ((!isChecked) ? string.Empty : "X"), 10f, bold: true, (!isChecked) ? Theme.White : Theme.Black, rectangle, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
		int num = base.Width - Theme.P(266f);
		Theme.Text(graphics, H.Name, 11.5f, bold: true, Theme.White, new Rectangle(Theme.P(60f), Theme.P(8f), num, Theme.P(26f)), TextFormatFlags.Default);
		Theme.Text(graphics, "id: " + H.Serial, 8.5f, bold: false, Theme.Dim, new Rectangle(Theme.P(60f), Theme.P(35f), num, Theme.P(20f)), TextFormatFlags.Default);
		string s = (Ready ? "READY" : ((H.State == State.NeedsDevMode) ? "NEEDS DEV MODE" : ((H.State != State.Unauthorized) ? "OFFLINE" : "ALLOW USB DEBUGGING")));
		int num2 = Theme.P(Ready ? 80 : ((H.State != State.Unauthorized) ? 130 : 170));
		Rectangle rectangle2 = new Rectangle(base.Width - num2 - Theme.P(16f), Theme.P((!Ready) ? 4 : 12), num2, Theme.P((!Ready) ? 23 : 22));
		Theme.Box(graphics, rectangle2, Theme.P(7f), (!Ready) ? Theme.Black : Color.FromArgb(52, 10, 16), (!Ready) ? Theme.Dim : Theme.DeepRed);
		Theme.Text(graphics, s, 7.5f, bold: true, (!Ready) ? Theme.White : Theme.Red, rectangle2, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
	}
}
