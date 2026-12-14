using System;
using System.Drawing;
using System.Windows.Forms;

namespace QuestApk;

internal class AppRow : Surface
{
	private readonly Store.App app;

	private readonly Action<Store.App> install;

	private readonly Action<Store.App> page;

	private readonly Action<Store.App> retry;

	private readonly FlatButton action;

	private bool hover;

	private bool failed;

	public AppRow(Store.App app, int width, Action<Store.App> install, Action<Store.App> page, Action<Store.App> retry)
	{
		this.app = app;
		this.install = install;
		this.page = page;
		this.retry = retry;
		base.Size = new Size(width, Theme.P(64f));
		BackColor = Theme.Black;
		base.Margin = new Padding(0, 0, 0, Theme.P(6f));
		Cursor = Cursors.Hand;
		action = new FlatButton("CHECKING", primary: false)
		{
			Bounds = new Rectangle(width - Theme.P(108f), Theme.P(6f), Theme.P(92f), Theme.P(26f)),
			BackColor = Theme.Card,
			Enabled = false
		};
		action.Click += delegate
		{
			if (failed)
			{
				retry(app);
			}
			else if (!string.IsNullOrEmpty(app.ApkUrl))
			{
				install(app);
			}
			else
			{
				page(app);
			}
		};
		base.Controls.Add(action);
		FlatButton pageButton = new FlatButton("OPEN PAGE", primary: false)
		{
			Bounds = new Rectangle(width - Theme.P(108f), Theme.P(36f), Theme.P(92f), Theme.P(22f)),
			BackColor = Theme.Card
		};
		pageButton.Click += delegate
		{
			page(app);
		};
		base.Controls.Add(pageButton);
	}

	// The detail answer is checked in the background. Until it arrives the row
	// says so, and the button does nothing it cannot keep.
	public void BeginCheck()
	{
		if (base.IsDisposed)
		{
			return;
		}
		failed = false;
		app.ApkUrl = string.Empty;
		action.Text = "CHECKING";
		action.Primary = false;
		action.Enabled = false;
		action.Invalidate();
		Invalidate();
	}

	public void SetDetail(string apkUrl)
	{
		if (base.IsDisposed)
		{
			return;
		}
		failed = false;
		// A paid app has no install button here. The app has no checkout, so the
		// page is the only honest route for it.
		app.ApkUrl = (string.Equals(app.License, "PAID", StringComparison.OrdinalIgnoreCase) ? string.Empty : (apkUrl ?? string.Empty));
		action.Enabled = true;
		action.Text = ((app.ApkUrl.Length > 0) ? "INSTALL" : "NO FILE");
		action.Primary = app.ApkUrl.Length > 0;
		action.Invalidate();
		Invalidate();
	}

	// A failed detail read is not the same as an app with no file. Say so and
	// let the button try the read again.
	public void SetFailure()
	{
		if (base.IsDisposed)
		{
			return;
		}
		failed = true;
		app.ApkUrl = string.Empty;
		action.Text = "CHECK FAILED";
		action.Primary = false;
		action.Enabled = true;
		action.Invalidate();
		Invalidate();
	}

	protected override void OnMouseClick(MouseEventArgs e)
	{
		if (!e.Button.Equals(MouseButtons.Left))
		{
			base.OnMouseClick(e);
			return;
		}
		if (failed)
		{
			retry(app);
		}
		else if (!string.IsNullOrEmpty(app.ApkUrl))
		{
			// The whole row installs when there is a direct file. PAGE is still the
			// separate button for the app page.
			install(app);
		}
		else
		{
			page(app);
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
		Theme.Box(graphics, new RectangleF(1f, 1f, base.Width - 3, base.Height - 3), Theme.P(12f), hover ? Theme.Hover : Theme.Card, hover ? Theme.DeepRed : Theme.Line);
		int num = base.Width - Theme.P(128f);
		bool paid = string.Equals(app.License, "PAID", StringComparison.OrdinalIgnoreCase);
		Theme.Text(graphics, app.Name, 10f, bold: true, Theme.White, new Rectangle(Theme.P(14f), Theme.P(4f), num, Theme.P(20f)), TextFormatFlags.Default);
		string s = "by " + ((app.Author.Length > 0) ? app.Author : "unknown") + "   " + (paid ? "PAID" : "FREE") + "   " + app.Downloads.ToString("N0") + " downloads";
		Theme.Text(graphics, s, 7.5f, bold: false, Theme.Dim, new Rectangle(Theme.P(14f), Theme.P(24f), num, Theme.P(14f)), TextFormatFlags.Default);
		Theme.Text(graphics, app.Summary, 8f, bold: false, Theme.Dim, new Rectangle(Theme.P(14f), Theme.P(40f), num, Theme.P(16f)), TextFormatFlags.Default);
	}
}
