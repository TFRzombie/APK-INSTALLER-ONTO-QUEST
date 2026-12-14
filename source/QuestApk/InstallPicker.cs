using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace QuestApk;

// The one step between pressing INSTALL and the download. It shows the ready
// headsets as large buttons, keeps the list live while it is open, and returns
// the chosen serial numbers.
internal class InstallPicker : Form
{
	private readonly Store.App app;

	private readonly Func<List<Headset>> ready;

	private readonly HashSet<string> chosen = new HashSet<string>();

	private readonly List<PickRow> rows = new List<PickRow>();

	private readonly FlowLayoutPanel list;

	private readonly Label count;

	private readonly FlatButton selectAll;

	private readonly FlatButton install;

	private readonly System.Windows.Forms.Timer poll = new System.Windows.Forms.Timer();

	private string signature = string.Empty;

	private bool built;

	[DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
	private static extern int SetWindowTheme(IntPtr h, string app, string id);

	public List<string> SelectedSerials => chosen.ToList();

	public bool CanInstall => chosen.Count > 0;

	public InstallPicker(Store.App app, Func<List<Headset>> ready, IEnumerable<string> preselect)
	{
		this.app = app;
		this.ready = ready;
		if (preselect != null)
		{
			foreach (string serial in preselect)
			{
				chosen.Add(serial);
			}
		}
		Text = "Install on headsets";
		base.AutoScaleMode = AutoScaleMode.None;
		base.FormBorderStyle = FormBorderStyle.None;
		base.StartPosition = FormStartPosition.CenterParent;
		base.ShowInTaskbar = false;
		base.MaximizeBox = false;
		base.MinimizeBox = false;
		base.BackColor = Theme.Black;
		base.ForeColor = Theme.White;
		base.ClientSize = new Size(Theme.P(560f), Theme.P(500f));
		base.KeyPreview = true;
		base.KeyDown += delegate(object s, KeyEventArgs e)
		{
			if (e.KeyCode == Keys.Escape)
			{
				base.DialogResult = DialogResult.Cancel;
				Close();
			}
		};
		Label title = new Label
		{
			Bounds = R(24f, 14f, 460f, 30f),
			Font = Theme.F(15f, bold: true),
			ForeColor = Theme.White,
			UseMnemonic = false,
			Text = "INSTALL ON HEADSETS"
		};
		base.Controls.Add(title);
		FlatButton close = new FlatButton("X", primary: false)
		{
			Bounds = R(514f, 10f, 32f, 28f),
			BackColor = Theme.Card
		};
		close.Click += delegate
		{
			base.DialogResult = DialogResult.Cancel;
			Close();
		};
		base.Controls.Add(close);
		Label appName = new Label
		{
			Bounds = R(24f, 44f, 500f, 26f),
			Font = Theme.F(12f, bold: true),
			ForeColor = Theme.Red,
			UseMnemonic = false,
			Text = app.Name
		};
		base.Controls.Add(appName);
		Label meta = new Label
		{
			Bounds = R(24f, 70f, 500f, 18f),
			Font = Theme.F(8.5f, bold: false),
			ForeColor = Theme.Dim,
			UseMnemonic = false,
			Text = Meta()
		};
		base.Controls.Add(meta);
		Label note = new Label
		{
			Bounds = R(24f, 90f, 512f, 20f),
			Font = Theme.F(9f, bold: false),
			ForeColor = Theme.White,
			UseMnemonic = false,
			Text = "Pick the headset you want. The app downloads and installs by itself."
		};
		base.Controls.Add(note);
		list = new FlowLayoutPanel
		{
			Bounds = R(20f, 116f, 520f, 286f),
			FlowDirection = FlowDirection.TopDown,
			WrapContents = false,
			AutoScroll = true,
			BackColor = Theme.Black
		};
		list.HandleCreated += delegate
		{
			try
			{
				SetWindowTheme(list.Handle, "DarkMode_Explorer", null);
			}
			catch (Exception)
			{
			}
		};
		base.Controls.Add(list);
		count = new Label
		{
			Bounds = R(24f, 410f, 280f, 22f),
			Font = Theme.F(9f, bold: true),
			ForeColor = Theme.White,
			UseMnemonic = false,
			Text = "No headset picked yet."
		};
		base.Controls.Add(count);
		selectAll = new FlatButton("SELECT ALL", primary: false)
		{
			Bounds = R(398f, 406f, 142f, 30f)
		};
		selectAll.Click += delegate
		{
			ToggleAll();
		};
		base.Controls.Add(selectAll);
		FlatButton cancel = new FlatButton("CANCEL", primary: false)
		{
			Bounds = R(120f, 446f, 150f, 42f)
		};
		cancel.Click += delegate
		{
			base.DialogResult = DialogResult.Cancel;
			Close();
		};
		base.Controls.Add(cancel);
		install = new FlatButton("PICK A HEADSET", primary: true)
		{
			Bounds = R(282f, 446f, 230f, 42f),
			Enabled = false
		};
		install.Click += delegate
		{
			if (CanInstall)
			{
				base.DialogResult = DialogResult.OK;
				Close();
			}
		};
		base.Controls.Add(install);
		poll.Interval = 1200;
		poll.Tick += delegate
		{
			RefreshList();
		};
		base.Shown += delegate
		{
			RefreshList();
			poll.Start();
		};
		base.FormClosed += delegate
		{
			poll.Stop();
			poll.Dispose();
		};
		if (chosen.Count == 0)
		{
			List<Headset> heads = ready();
			if (heads.Count == 1)
			{
				chosen.Add(heads[0].Serial);
			}
		}
		RefreshList();
	}

	private string Meta()
	{
		bool paid = string.Equals(app.License, "PAID", StringComparison.OrdinalIgnoreCase);
		string text = paid ? "PAID" : "FREE";
		if (app.Version.Length > 0)
		{
			text = text + "   version " + app.Version;
		}
		if (app.Downloads > 0)
		{
			text = text + "   " + app.Downloads.ToString("N0") + " downloads";
		}
		return text;
	}

	private static Rectangle R(float x, float y, float w, float h)
	{
		return new Rectangle(Theme.P(x), Theme.P(y), Theme.P(w), Theme.P(h));
	}

	private void RefreshList()
	{
		List<Headset> heads = ready();
		string text = string.Join("|", heads.Select((Headset h) => string.Concat(h.Serial, h.State, h.Name)).ToArray());
		if (built && text == signature)
		{
			UpdateCount(heads);
			return;
		}
		built = true;
		signature = text;
		HashSet<string> live = new HashSet<string>(heads.Select((Headset h) => h.Serial));
		chosen.RemoveWhere((string s) => !live.Contains(s));
		if (chosen.Count == 0 && heads.Count == 1)
		{
			chosen.Add(heads[0].Serial);
		}
		list.SuspendLayout();
		foreach (Control item in list.Controls.Cast<Control>().ToList())
		{
			list.Controls.Remove(item);
			item.Dispose();
		}
		rows.Clear();
		if (heads.Count == 0)
		{
			list.Controls.Add(NoHeadset());
		}
		else
		{
			int width = list.Width - SystemInformation.VerticalScrollBarWidth - Theme.P(6f);
			foreach (Headset h in heads)
			{
				Headset head = h;
				PickRow row = new PickRow(h, chosen.Contains(h.Serial), width, delegate
				{
					if (chosen.Contains(head.Serial))
					{
						chosen.Remove(head.Serial);
					}
					else
					{
						chosen.Add(head.Serial);
					}
					UpdateCount(ready());
				});
				rows.Add(row);
				list.Controls.Add(row);
			}
		}
		list.ResumeLayout();
		UpdateCount(heads);
	}

	private Control NoHeadset()
	{
		Surface card = new Surface
		{
			Size = new Size(list.Width - Theme.P(22f), Theme.P(226f)),
			BackColor = Theme.Black,
			Margin = new Padding(0, 0, 0, Theme.P(8f))
		};
		card.Paint += delegate(object s, PaintEventArgs e)
		{
			Theme.Box(e.Graphics, new RectangleF(1f, 1f, card.Width - 3, card.Height - 3), Theme.P(14f), Theme.Card, Theme.Line);
			Theme.Text(e.Graphics, "NO HEADSET IS READY", 11f, bold: true, Theme.White, new Rectangle(Theme.P(18f), Theme.P(14f), card.Width - Theme.P(36f), Theme.P(24f)), TextFormatFlags.Default);
			string steps = "1. Plug the USB cable into the headset and this PC.\n2. Turn the headset on.\n3. Put it on. If it asks, press Allow for USB debugging.\n4. Wait here. This list updates by itself.";
			Theme.Text(e.Graphics, steps, 9f, bold: false, Theme.Dim, new Rectangle(Theme.P(18f), Theme.P(48f), card.Width - Theme.P(36f), Theme.P(112f)), TextFormatFlags.WordBreak);
			Theme.Text(e.Graphics, "Still nothing? Close this window and press DIAGNOSE at the top of the app.", 8.5f, bold: false, Theme.Red, new Rectangle(Theme.P(18f), Theme.P(170f), card.Width - Theme.P(36f), Theme.P(40f)), TextFormatFlags.WordBreak);
		};
		return card;
	}

	private void ToggleAll()
	{
		List<Headset> heads = ready();
		if (heads.Count == 0)
		{
			return;
		}
		if (chosen.Count >= heads.Count)
		{
			chosen.Clear();
		}
		else
		{
			foreach (Headset h in heads)
			{
				chosen.Add(h.Serial);
			}
		}
		foreach (PickRow row in rows)
		{
			row.On = chosen.Contains(row.H.Serial);
		}
		UpdateCount(heads);
	}

	private void UpdateCount(List<Headset> heads)
	{
		int num = chosen.Count;
		count.Text = ((num == 0) ? "No headset picked yet." : (num + ((num == 1) ? " headset picked." : " headsets picked.")));
		selectAll.Text = ((heads.Count > 0 && num >= heads.Count) ? "CLEAR ALL" : "SELECT ALL");
		selectAll.Enabled = heads.Count > 0;
		install.Enabled = num > 0;
		install.Text = ((num == 0) ? "PICK A HEADSET" : ("INSTALL ON " + num + ((num == 1) ? " HEADSET" : " HEADSETS")));
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		base.OnPaint(e);
		using Pen pen = new Pen(Theme.DeepRed);
		e.Graphics.DrawRectangle(pen, 0, 0, base.Width - 1, base.Height - 1);
	}

	private sealed class PickRow : Surface
	{
		public readonly Headset H;

		private readonly Action changed;

		private bool on;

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

		public PickRow(Headset h, bool on, int width, Action changed)
		{
			H = h;
			this.changed = changed;
			this.on = on;
			base.Size = new Size(width, Theme.P(56f));
			BackColor = Theme.Black;
			base.Margin = new Padding(0, 0, 0, Theme.P(6f));
			Cursor = Cursors.Hand;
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
			Theme.Box(graphics, new RectangleF(1f, 1f, base.Width - 3, base.Height - 3), Theme.P(12f), on ? Color.FromArgb(46, 10, 15) : Theme.Card, on ? Theme.Red : Theme.Line);
			Rectangle rectangle = new Rectangle(Theme.P(14f), Theme.P(16f), Theme.P(28f), Theme.P(24f));
			using (SolidBrush brush = new SolidBrush(on ? Theme.Red : Theme.Black))
			{
				graphics.FillRectangle(brush, rectangle);
			}
			using (Pen pen = new Pen(Theme.Red, 2f * Theme.S))
			{
				graphics.DrawRectangle(pen, rectangle);
			}
			if (on)
			{
				// A drawn check reads better than an X, which can look like "off".
				using Pen check = new Pen(Theme.Black, Math.Max(2f, 2.5f * Theme.S))
				{
					StartCap = LineCap.Round,
					EndCap = LineCap.Round
				};
				graphics.DrawLines(check, new PointF[3]
				{
					new PointF((float)rectangle.Left + (float)rectangle.Width * 0.24f, (float)rectangle.Top + (float)rectangle.Height * 0.52f),
					new PointF((float)rectangle.Left + (float)rectangle.Width * 0.43f, (float)rectangle.Top + (float)rectangle.Height * 0.72f),
					new PointF((float)rectangle.Left + (float)rectangle.Width * 0.76f, (float)rectangle.Top + (float)rectangle.Height * 0.28f)
				});
			}
			Theme.Text(graphics, H.Name, 11.5f, bold: true, Theme.White, new Rectangle(Theme.P(54f), Theme.P(7f), base.Width - Theme.P(160f), Theme.P(24f)), TextFormatFlags.Default);
			Theme.Text(graphics, "id: " + H.Serial, 8.5f, bold: false, Theme.Dim, new Rectangle(Theme.P(54f), Theme.P(30f), base.Width - Theme.P(160f), Theme.P(18f)), TextFormatFlags.Default);
			Rectangle badge = new Rectangle(base.Width - Theme.P(96f), Theme.P(16f), Theme.P(78f), Theme.P(22f));
			Theme.Box(graphics, badge, Theme.P(7f), Color.FromArgb(52, 10, 16), Theme.DeepRed);
			Theme.Text(graphics, "READY", 7.5f, bold: true, Theme.Red, badge, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
		}
	}
}
