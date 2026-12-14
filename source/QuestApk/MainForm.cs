using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Management;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace QuestApk;

internal class MainForm : Form
{
	private const int W = 760;

	private const int H = 700;

	private const int Bar = 40;

	private TextBox apk;

	private Surface drop;

	private Surface overlay;

	private Surface body;

	private FlowLayoutPanel list;

	private FlowLayoutPanel rows;

	private FlatButton install;

	private FlatButton selectAll;

	private FlatButton refresh;

	private FlatButton getAdb;

	private FlatButton browse;

	private FlatButton done;

	private FlatButton diagnose;

	private FlatButton find;

	private FlatButton again;

	private FlatButton copy;

	private Surface diag;

	private Surface info;

	private FlowLayoutPanel infoRows;

	private Label infoTitle;

	private FlatButton infoCopy;

	private FlatButton infoAgain;

	private string infoReport = string.Empty;

	private Headset infoFor;

	private Surface tools;

	private Label toolsTitle;

	private Label toolsNote;

	private FlowLayoutPanel toolRows;

	private Headset toolsFor;

	private LiveCard liveCard;

	private volatile bool toolsBusy;

	private System.Windows.Forms.Timer toolsTick = new System.Windows.Forms.Timer();

	private Surface root;

	private Label rootTitle;

	private Label rootNote;

	private FlowLayoutPanel rootRows;

	private Headset rootFor;

	private RootInfo rootInfo;

	private string rootResult = string.Empty;

	private volatile bool rootBusy;

	private Surface dev;

	private Label devTitle;

	private Label devNote;

	private FlowLayoutPanel devRows;

	private Headset devFor;

	private DevStatus devStatus;

	private Surface recovery;

	private Label recoveryTitle;

	private Label recoveryNote;

	private FlowLayoutPanel recoveryRows;

	private bool recoveryBackToRoot;

	private bool recoveryBackToFirmware;

	private Surface firmware;

	private Label firmwareTitle;

	private Label firmwareNote;

	private FlowLayoutPanel firmwareRows;

	private Headset firmwareFor;

	private RootInfo firmwareInfo;

	private bool firmwareBackToRoot;

	private volatile bool firmwareBusy;

	private volatile bool devBusy;

	private string devKey = string.Empty;

	private System.Windows.Forms.Timer devTick = new System.Windows.Forms.Timer();

	private TabButton tabInstall;

	private TabButton tabFind;

	private int tab;

	private Surface store;

	private Label storeTitle;

	private Label storeNote;

	private TextBox storeBox;

	private FlowLayoutPanel storeList;

	private FlatButton storeSearch;

	private volatile bool storeBusy;

	private bool storeLoaded;

	private FlowLayoutPanel storeTargets;

	private FlatButton storeAll;

	private FlatButton storeNone;

	private readonly Dictionary<int, AppRow> storeRows = new Dictionary<int, AppRow>();

	private Store.App sideQuest;

	private FlatButton installSideQuest;

	private volatile bool sideQuestBusy;

	private bool sideQuestRun;

	private bool sideQuestInstalled;

	private string doneLabel = "Done";

	private volatile int storeGen;

	private string storeTargetSig = string.Empty;

	private Action overlayStop;

	private volatile bool rootTask;

	private volatile bool toolsAction;

	private FlowLayoutPanel checks;

	private Label diagTitle;

	private List<Check> lastChecks = new List<Check>();

	private string foundNote;

	private string foundFor;

	private bool finding;

	private Label loadTitle;

	private Label loadSub;

	private Ring ring;

	private string countText = "Looking...";

	private string hintText = string.Empty;

	private string apkText = string.Empty;

	private bool apkGood;

	private Point dragFrom;

	private System.Windows.Forms.Timer poll = new System.Windows.Forms.Timer();

	private System.Windows.Forms.Timer usbDebounce = new System.Windows.Forms.Timer();

	private ManagementEventWatcher usbWatch;

	private int scans;

	private int dots;

	private static Bitmap mark;

	private List<Headset> headsets = new List<Headset>();

	private HashSet<string> selected = new HashSet<string>();

	private string signature;

	private volatile bool scanning;

	private volatile bool busy;

	private volatile bool cancelled;

	private Process terminal;

	protected override CreateParams CreateParams
	{
		get
		{
			CreateParams createParams = base.CreateParams;
			createParams.Style |= 131072;
			return createParams;
		}
	}

	private string ApkPath => apk.Text.Trim().Trim('"');

	public MainForm()
	{
		float val;
		using (Graphics graphics = CreateGraphics())
		{
			val = graphics.DpiX / 96f;
		}
		Rectangle workingArea = Screen.PrimaryScreen.WorkingArea;
		Theme.S = Math.Min(val, Math.Min(((float)workingArea.Height - 16f) / 700f, ((float)workingArea.Width - 16f) / 760f));
		Text = "Quest APK Installer";
		base.AutoScaleMode = AutoScaleMode.None;
		base.FormBorderStyle = FormBorderStyle.None;
		base.ClientSize = new Size(P(760f), P(700f));
		base.StartPosition = FormStartPosition.CenterScreen;
		BackColor = Theme.Black;
		ForeColor = Theme.White;
		try
		{
			base.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
		}
		catch (Exception)
		{
		}
		Surface surface = new Surface
		{
			Bounds = R(1f, 1f, 758f, 40f),
			BackColor = Theme.Black
		};
		surface.Paint += delegate(object s, PaintEventArgs e)
		{
			Theme.Text(e.Graphics, "root@quest-installer:~#", 9f, bold: false, Theme.Red, R(410f, 0f, 250f, 40f), TextFormatFlags.VerticalCenter);
		};
		tabInstall = new TabButton("APK Installer")
		{
			Bounds = R(118f, 0f, 152f, 40f),
			Active = true
		};
		tabInstall.Click += delegate
		{
			SetTab(0);
		};
		surface.Controls.Add(tabInstall);
		tabFind = new TabButton("Find APKs")
		{
			Bounds = R(274f, 0f, 122f, 40f)
		};
		tabFind.Click += delegate
		{
			SetTab(1);
		};
		surface.Controls.Add(tabFind);
		diagnose = new FlatButton("Diagnose", primary: false)
		{
			Bounds = R(8f, 6f, 100f, 28f)
		};
		diagnose.Click += delegate
		{
			Diagnose();
		};
		surface.Controls.Add(diagnose);
		surface.MouseDown += delegate(object s, MouseEventArgs e)
		{
			dragFrom = e.Location;
		};
		surface.MouseMove += delegate(object s, MouseEventArgs e)
		{
			if (e.Button == MouseButtons.Left)
			{
				base.Location = new Point(base.Left + e.X - dragFrom.X, base.Top + e.Y - dragFrom.Y);
			}
		};
		FlatButton flatButton = new FlatButton("X", primary: false)
		{
			Bounds = R(714f, 6f, 36f, 28f)
		};
		FlatButton flatButton2 = new FlatButton("_", primary: false)
		{
			Bounds = R(672f, 6f, 36f, 28f)
		};
		flatButton.Click += delegate
		{
			Close();
		};
		flatButton2.Click += delegate
		{
			base.WindowState = FormWindowState.Minimized;
		};
		surface.Controls.Add(flatButton);
		surface.Controls.Add(flatButton2);
		body = new Surface
		{
			Bounds = R(1f, 41f, 758f, 658f),
			BackColor = Theme.Black
		};
		body.Paint += PaintBody;
		BuildBody();
		BuildOverlay();
		BuildDiag();
		BuildInfo();
		BuildTools();
		BuildRoot();
		BuildDev();
		BuildStore();
		BuildRecovery();
		BuildFirmware();
		base.Controls.Add(surface);
		base.Controls.Add(diag);
		base.Controls.Add(info);
		base.Controls.Add(tools);
		base.Controls.Add(root);
		base.Controls.Add(dev);
		base.Controls.Add(store);
		base.Controls.Add(recovery);
		base.Controls.Add(firmware);
		base.Controls.Add(overlay);
		base.Controls.Add(body);
		Control[] array = new Control[5] { this, body, drop, apk, list };
		foreach (Control control in array)
		{
			control.AllowDrop = true;
			control.DragEnter += delegate(object s, DragEventArgs e)
			{
				if (!busy && e.Data.GetDataPresent(DataFormats.FileDrop))
				{
					e.Effect = DragDropEffects.Copy;
				}
			};
			control.DragDrop += delegate(object s, DragEventArgs e)
			{
				if (!busy)
				{
					apk.Text = ((string[])e.Data.GetData(DataFormats.FileDrop))[0];
				}
			};
		}
		poll.Interval = 1500;
		poll.Tick += delegate
		{
			Scan();
		};
		usbDebounce.Interval = 400;
		usbDebounce.Tick += delegate
		{
			usbDebounce.Stop();
			Scan();
		};
		base.Shown += delegate
		{
			Adb.Path = Adb.Find();
			// Watch the official release notes in the background. A failed check
			// keeps the saved list and its date.
			ThreadPool.QueueUserWorkItem(delegate
			{
				CompatDb.RefreshIfOld(CompatDb.RefreshAfterHours);
			});
			CheckApk();
			Scan();
			poll.Start();
			WatchUsb();
			List<string> list = History.Load();
			if (list.Count > 0)
			{
				if (File.Exists(list[0]))
				{
					apk.Text = list[0];
				}
				else
				{
					FindNewest();
				}
			}
			base.ActiveControl = browse;
		};
		base.FormClosing += delegate(object s, FormClosingEventArgs e)
		{
			if (busy && MessageBox.Show(this, "An install or download is still running. Quit anyway?", Text, MessageBoxButtons.YesNo) != DialogResult.Yes)
			{
				e.Cancel = true;
			}
			else
			{
				cancelled = true;
				toolsTick.Stop();
				devTick.Stop();
				KillTerminal();
				Adb.KillAll();
				try
				{
					usbWatch?.Stop();
					usbWatch?.Dispose();
				}
				catch (Exception)
				{
				}
			}
		};
	}

	private static int P(float v)
	{
		return Theme.P(v);
	}

	private static Rectangle R(float x, float y, float w, float h)
	{
		return new Rectangle(P(x), P(y), P(w), P(h));
	}

	[DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
	private static extern int SetWindowTheme(IntPtr h, string app, string id);

	private static void DarkScroll(Control c)
	{
		c.HandleCreated += delegate
		{
			try
			{
				SetWindowTheme(c.Handle, "DarkMode_Explorer", null);
			}
			catch (Exception)
			{
			}
		};
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		base.OnPaint(e);
		using Pen pen = new Pen(Theme.DeepRed);
		e.Graphics.DrawRectangle(pen, 0, 0, base.Width - 1, base.Height - 1);
	}

	private void PaintBody(object sender, PaintEventArgs e)
	{
		Graphics graphics = e.Graphics;
		Theme.Grid(graphics, body.Width, body.Height);
		Theme.Glow(graphics, R(-220f, -200f, 700f, 400f), Theme.Red, 60);
		Theme.Text(graphics, "QUEST//INSTALLER_", 23f, bold: true, Theme.White, R(22f, 10f, 600f, 44f), TextFormatFlags.VerticalCenter);
		Bitmap bitmap = Mark();
		if (bitmap != null)
		{
			graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
			graphics.DrawImage(bitmap, R(676f, 6f, 52f, 52f));
		}
		using (SolidBrush brush = new SolidBrush(Theme.Red))
		{
			graphics.FillRectangle(brush, P(28f), P(56f), P(300f), P(2f));
		}
		Theme.Text(graphics, "> sideload --payload app.apk --target headsets", 9f, bold: false, Theme.Red, R(24f, 62f, 600f, 22f), TextFormatFlags.VerticalCenter);
		Step(graphics, "01", "SELECT PAYLOAD (APK)", 96);
		Step(graphics, "02", "TARGETS", 222);
		Theme.Text(graphics, countText, 8.5f, bold: false, Theme.Dim, R(150f, 222f, 340f, 26f), TextFormatFlags.VerticalCenter);
		using (Pen pen = new Pen(Theme.Line))
		{
			graphics.DrawLine(pen, P(28f), P(562f), P(730f), P(562f));
		}
		Theme.Text(graphics, hintText, 9f, bold: false, Theme.Dim, R(28f, 578f, 390f, 56f), TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
	}

	private static Bitmap Mark()
	{
		if (mark != null)
		{
			return mark;
		}
		try
		{
			using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("logo.png");
			if (stream != null)
			{
				mark = new Bitmap(stream);
			}
		}
		catch (Exception)
		{
		}
		return mark;
	}

	private void Step(Graphics g, string n, string label, int y)
	{
		Rectangle rectangle = R(28f, y + 2, 28f, 22f);
		using (SolidBrush brush = new SolidBrush(Theme.Red))
		{
			g.FillRectangle(brush, rectangle);
		}
		Theme.Text(g, n, 8.5f, bold: true, Theme.Black, rectangle, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
		Theme.Text(g, label, 9.5f, bold: true, Theme.White, R(62f, y, 220f, 26f), TextFormatFlags.VerticalCenter);
	}

	private FlatButton Button(Control parent, string text, bool primary, float x, float y, float w, float h)
	{
		FlatButton flatButton = new FlatButton(text, primary);
		flatButton.Bounds = R(x, y, w, h);
		FlatButton flatButton2 = flatButton;
		parent.Controls.Add(flatButton2);
		return flatButton2;
	}

	private void BuildBody()
	{
		drop = new Surface
		{
			Bounds = R(26f, 130f, 706f, 80f),
			BackColor = Theme.Black
		};
		drop.Paint += delegate(object s, PaintEventArgs e)
		{
			Graphics graphics = e.Graphics;
			using (GraphicsPath path = Theme.Round(new RectangleF(1f, 1f, drop.Width - 3, drop.Height - 3), P(14f)))
			{
				using SolidBrush brush = new SolidBrush(Theme.Card);
				using Pen pen = new Pen((!apkGood) ? Theme.Dim : Theme.Red, 1.5f * Theme.S);
				if (!apkGood)
				{
					pen.DashStyle = DashStyle.Dash;
				}
				graphics.FillPath(brush, path);
				graphics.DrawPath(pen, path);
			}
			Rectangle rectangle = R(14f, 16f, 48f, 48f);
			Theme.Box(graphics, rectangle, P(10f), (!apkGood) ? Theme.Black : Theme.Red, (!apkGood) ? Theme.Line : Theme.Red);
			Theme.Text(graphics, "APK", 8.5f, bold: true, (!apkGood) ? Theme.Red : Theme.Black, rectangle, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
			Theme.Text(graphics, apkText, 8.5f, apkGood, (!apkGood) ? Theme.Dim : Theme.Red, R(74f, 49f, 620f, 22f), TextFormatFlags.Default);
		};
		Surface frame = new Surface
		{
			Bounds = R(74f, 12f, 390f, 34f),
			BackColor = Theme.Card
		};
		frame.Paint += delegate(object s, PaintEventArgs e)
		{
			Theme.Box(e.Graphics, new RectangleF(0f, 0f, frame.Width - 1, frame.Height - 1), P(8f), Theme.Black, Theme.Line);
		};
		apk = new TextBox
		{
			BorderStyle = BorderStyle.None,
			BackColor = Theme.Black,
			ForeColor = Theme.White,
			Font = Theme.F(10f, bold: false),
			Bounds = R(10f, 8f, 370f, 20f)
		};
		apk.TextChanged += delegate
		{
			CheckApk();
		};
		frame.Controls.Add(apk);
		drop.Controls.Add(frame);
		find = Button(drop, "Find newest APK", primary: false, 476f, 12f, 128f, 34f);
		find.BackColor = Theme.Card;
		find.Click += delegate
		{
			FindNewest();
		};
		browse = Button(drop, "Browse", primary: false, 612f, 12f, 82f, 34f);
		browse.BackColor = Theme.Card;
		browse.Click += delegate
		{
			using OpenFileDialog openFileDialog = new OpenFileDialog
			{
				Filter = "Android app (*.apk)|*.apk",
				Title = "Choose an APK"
			};
			List<string> list2 = History.Load();
			if (list2.Count > 0 && Directory.Exists(Path.GetDirectoryName(list2[0])))
			{
				openFileDialog.InitialDirectory = Path.GetDirectoryName(list2[0]);
			}
			if (openFileDialog.ShowDialog(this) == DialogResult.OK)
			{
				apk.Text = openFileDialog.FileName;
				History.Add(openFileDialog.FileName);
			}
		};
		body.Controls.Add(drop);
		selectAll = Button(body, "Select all", primary: false, 500f, 220f, 112f, 30f);
		selectAll.Click += delegate
		{
			List<DeviceCard> list = (from c in this.list.Controls.OfType<DeviceCard>()
				where c.Ready
				select c).ToList();
			bool flag = list.All((DeviceCard c) => c.Checked);
			foreach (DeviceCard item in list)
			{
				item.Checked = !flag;
			}
		};
		refresh = Button(body, "Refresh", primary: false, 620f, 220f, 110f, 30f);
		refresh.Click += delegate
		{
			signature = null;
			Scan();
		};
		list = new FlowLayoutPanel
		{
			Bounds = R(26f, 260f, 720f, 298f),
			FlowDirection = FlowDirection.TopDown,
			WrapContents = false,
			AutoScroll = true,
			BackColor = Theme.Black
		};
		DarkScroll(list);
		body.Controls.Add(list);
		getAdb = Button(body, "DOWNLOAD ADB FROM GOOGLE", primary: true, 440f, 578f, 290f, 56f);
		getAdb.Click += delegate
		{
			DownloadAdb();
		};
		getAdb.Visible = false;
		install = Button(body, "INSTALL APK ONTO HEADSET", primary: true, 440f, 578f, 290f, 56f);
		install.Click += delegate
		{
			Install();
		};
	}

	private void BuildOverlay()
	{
		overlay = new Surface
		{
			Bounds = R(1f, 41f, 758f, 658f),
			BackColor = Theme.Black,
			Visible = false
		};
		ring = new Ring
		{
			Bounds = R(20f, 8f, 718f, 192f)
		};
		overlay.Controls.Add(ring);
		loadTitle = new Label
		{
			Bounds = R(20f, 204f, 720f, 36f),
			Font = Theme.F(17f, bold: true),
			ForeColor = Theme.White,
			TextAlign = ContentAlignment.MiddleCenter,
			UseMnemonic = false
		};
		loadSub = new Label
		{
			Bounds = R(20f, 242f, 720f, 40f),
			Font = Theme.F(9.5f, bold: false),
			ForeColor = Theme.Dim,
			TextAlign = ContentAlignment.TopCenter,
			UseMnemonic = false
		};
		overlay.Controls.Add(loadTitle);
		overlay.Controls.Add(loadSub);
		rows = new FlowLayoutPanel
		{
			Bounds = R(80f, 292f, 620f, 290f),
			FlowDirection = FlowDirection.TopDown,
			WrapContents = false,
			AutoScroll = true,
			BackColor = Theme.Black
		};
		DarkScroll(rows);
		overlay.Controls.Add(rows);
		done = Button(overlay, "Cancel", primary: false, 270f, 592f, 220f, 46f);
		done.Click += delegate
		{
			if (busy)
			{
				cancelled = true;
				loadTitle.Text = "Cancelling...";
				KillTerminal();
				Adb.KillAll();
				Action stop = overlayStop;
				if (stop != null)
				{
					stop();
				}
			}
			else
			{
				ShowPanel(null);
				if (sideQuestRun)
				{
					sideQuestRun = false;
					doneLabel = "Done";
					done.Text = doneLabel;
					if (sideQuestInstalled)
					{
						storeNote.Text = "SideQuest is installed. Open it from Unknown Sources in your headset.";
					}
					sideQuestInstalled = false;
				}
				signature = null;
				Scan();
			}
		};
	}

	private void BuildDiag()
	{
		diag = new Surface
		{
			Bounds = R(1f, 41f, 758f, 658f),
			BackColor = Theme.Black,
			Visible = false
		};
		diagTitle = new Label
		{
			Bounds = R(28f, 14f, 700f, 34f),
			Font = Theme.F(17f, bold: true),
			ForeColor = Theme.White,
			UseMnemonic = false
		};
		diag.Controls.Add(diagTitle);
		checks = new FlowLayoutPanel
		{
			Bounds = R(28f, 62f, 716f, 512f),
			FlowDirection = FlowDirection.TopDown,
			WrapContents = false,
			AutoScroll = true,
			BackColor = Theme.Black
		};
		DarkScroll(checks);
		diag.Controls.Add(checks);
		FlatButton flatButton = Button(diag, "Back", primary: false, 28f, 590f, 110f, 46f);
		flatButton.Click += delegate
		{
			ShowPanel(null);
			signature = null;
			Scan();
		};
		FlatButton flatButton2 = Button(diag, "Recovery center", primary: false, 146f, 590f, 150f, 46f);
		flatButton2.Click += delegate
		{
			OpenRecovery(fromRoot: false);
		};
		FlatButton flatButton3 = Button(diag, "Firmware", primary: false, 304f, 590f, 150f, 46f);
		flatButton3.Click += delegate
		{
			OpenFirmware(fromRoot: false);
		};
		copy = Button(diag, "Copy report", primary: false, 462f, 590f, 130f, 46f);
		copy.Click += delegate
		{
			try
			{
				Clipboard.SetText(Doctor.Report(lastChecks));
				copy.Text = "Copied";
			}
			catch (Exception)
			{
				copy.Text = "Copy failed";
			}
		};
		again = Button(diag, "Run again", primary: true, 600f, 590f, 128f, 46f);
		again.Click += delegate
		{
			Diagnose();
		};
	}

	private void BuildInfo()
	{
		info = new Surface
		{
			Bounds = R(1f, 41f, 758f, 658f),
			BackColor = Theme.Black,
			Visible = false
		};
		infoTitle = new Label
		{
			Bounds = R(28f, 14f, 716f, 34f),
			Font = Theme.F(15f, bold: true),
			ForeColor = Theme.White,
			UseMnemonic = false
		};
		info.Controls.Add(infoTitle);
		infoRows = new FlowLayoutPanel
		{
			Bounds = R(26f, 58f, 720f, 518f),
			FlowDirection = FlowDirection.TopDown,
			WrapContents = false,
			AutoScroll = true,
			BackColor = Theme.Black
		};
		DarkScroll(infoRows);
		info.Controls.Add(infoRows);
		FlatButton flatButton = Button(info, "Back", primary: false, 28f, 592f, 150f, 44f);
		flatButton.Click += delegate
		{
			CloseInfo();
		};
		infoCopy = Button(info, "Copy report", primary: false, 388f, 592f, 160f, 44f);
		infoCopy.Click += delegate
		{
			try
			{
				Clipboard.SetText(infoReport);
				infoCopy.Text = "Copied";
			}
			catch (Exception)
			{
				infoCopy.Text = "Copy failed";
			}
		};
		infoAgain = Button(info, "Read again", primary: true, 556f, 592f, 172f, 44f);
		infoAgain.Click += delegate
		{
			if (infoFor != null)
			{
				OpenInfo(infoFor);
			}
		};
	}

	private void OpenInfo(Headset h)
	{
		if (busy || h == null)
		{
			return;
		}
		infoFor = h;
		ShowPanel(info);
		infoTitle.Text = "READING " + h.Name.ToUpperInvariant() + "...";
		infoReport = string.Empty;
		infoCopy.Enabled = false;
		infoCopy.Text = "Copy report";
		infoAgain.Enabled = false;
		ClearInfo();
		Row row = new Row(infoRows.Width - SystemInformation.VerticalScrollBarWidth - P(6f))
		{
			Title = h.Name + "   " + h.Serial
		};
		row.Set(1, "Reading the headset. This takes a few seconds.");
		infoRows.Controls.Add(row);
		ThreadPool.QueueUserWorkItem(delegate
		{
			List<InfoGroup> groups = Info.Read(h);
			Ui(delegate
			{
				if (!info.Visible || infoFor != h)
				{
					return;
				}
				infoTitle.Text = h.Name.ToUpperInvariant() + "   " + h.Serial;
				infoReport = Info.Report(groups, h);
				ClearInfo();
				int num = infoRows.Width - SystemInformation.VerticalScrollBarWidth - P(6f);
				foreach (InfoGroup group in groups)
				{
					if (group.Rows.Count > 0 && group.Show)
					{
						infoRows.Controls.Add(new InfoGroupRow(group, num));
					}
				}
				infoCopy.Enabled = true;
				infoAgain.Enabled = true;
			});
		});
	}

	private void ClearInfo()
	{
		foreach (Control item in infoRows.Controls.Cast<Control>().ToList())
		{
			infoRows.Controls.Remove(item);
			item.Dispose();
		}
	}

	private void CloseInfo()
	{
		ShowPanel(null);
		signature = null;
		Scan();
	}

	private void BuildTools()
	{
		tools = new Surface
		{
			Bounds = R(1f, 41f, 758f, 658f),
			BackColor = Theme.Black,
			Visible = false
		};
		toolsTitle = new Label
		{
			Bounds = R(28f, 12f, 700f, 30f),
			Font = Theme.F(15f, bold: true),
			ForeColor = Theme.White,
			UseMnemonic = false
		};
		tools.Controls.Add(toolsTitle);
		toolsNote = new Label
		{
			Bounds = R(28f, 44f, 716f, 16f),
			Font = Theme.F(8.5f, bold: false),
			ForeColor = Theme.Dim,
			UseMnemonic = false,
			Text = string.Empty
		};
		tools.Controls.Add(toolsNote);
		toolRows = new FlowLayoutPanel
		{
			Bounds = R(26f, 62f, 720f, 516f),
			FlowDirection = FlowDirection.TopDown,
			WrapContents = false,
			AutoScroll = true,
			BackColor = Theme.Black
		};
		DarkScroll(toolRows);
		tools.Controls.Add(toolRows);
		FlatButton flatButton = Button(tools, "Back", primary: false, 28f, 592f, 150f, 44f);
		flatButton.Click += delegate
		{
			CloseTools();
		};
		toolsTick.Interval = 2000;
		toolsTick.Tick += delegate
		{
			RefreshLive();
		};
	}

	private void OpenTools(Headset h)
	{
		if (!busy && h != null)
		{
			toolsFor = h;
			ShowPanel(tools);
			toolsTitle.Text = "TOOLS // " + h.Name.ToUpperInvariant();
			toolsNote.Text = string.Empty;
			FillTools();
			toolsTick.Start();
		}
	}

	private void FillTools()
	{
		if (toolsFor == null)
		{
			return;
		}
		ClearToolRows();
		Headset h = toolsFor;
		Row row = new Row(toolRows.Width - SystemInformation.VerticalScrollBarWidth - P(6f))
		{
			Title = h.Name + "   " + h.Serial
		};
		row.Set(1, "Reading settings from the headset...");
		toolRows.Controls.Add(row);
		ThreadPool.QueueUserWorkItem(delegate
		{
			string keep = Tools.KeepState(h.Serial);
			bool overlay = Tools.OverlayOn(h.Serial);
			bool? updates = Tools.UpdatesStoppedOrNull(h.Serial);
			Ui(delegate
			{
				if (tools.Visible && toolsFor == h)
				{
					BuildToolCards(h, keep, overlay, updates);
				}
			});
		});
	}

	private void BuildToolCards(Headset h, string keep, bool overlay, bool? updatesStopped)
	{
		int num = toolRows.Width - SystemInformation.VerticalScrollBarWidth - P(6f);
		ClearToolRows();
		toolRows.Controls.Add(new ToolCard("STOP SYSTEM UPDATES", "Turns off the headset's own system updater. The headset keeps the software it has now. This does not remove games, apps or saves.\n\nYou can allow updates again at any time. Do not stop updates while an update is downloading or installing.", "Updates: " + (updatesStopped.HasValue ? (updatesStopped.Value ? "STOPPED" : "on") : "unknown. Check the cable."), new string[2][]
		{
			new string[2] { "Stop updates", "updates-off" },
			new string[2] { "Allow updates", "updates-on" }
		}, DoTool, num));
		toolRows.Controls.Add(new ToolCard("KEEP SCREEN ON", "The headset sleeps after a few minutes. These buttons stop that. It uses more battery and the headset gets warmer.\n\nUntil restart: the screen is woken every 15 seconds, and it stops by itself when the headset restarts.\nForever: changes the headset's own sleep settings, and it stays after a restart until you press Turn off.", keep, new string[3][]
		{
			new string[2] { "Until restart", "keep-until" },
			new string[2] { "Forever", "keep-forever" },
			new string[2] { "Turn off", "keep-off" }
		}, DoTool, num));
		toolRows.Controls.Add(new ToolCard("FPS AND STATS OVERLAY", "Uses Meta's OVR Metrics service that is already inside the headset. Nothing new is installed. It draws an FPS graph over games.\n\nThe setting clears when the headset restarts, so turn it on again after a restart. The graph may only appear after a headset restart. Ping is shown in the screen card below, not inside the headset.", "Overlay: " + (overlay ? "on" : "off"), new string[2][]
		{
			new string[2] { "Turn overlay on", "overlay-on" },
			new string[2] { "Turn overlay off", "overlay-off" }
		}, DoTool, num));
		liveCard = new LiveCard(num);
		liveCard.WakeRequested = delegate
		{
			DoTool("wake");
		};
		toolRows.Controls.Add(liveCard);
		RefreshLive();
	}

	private void DoTool(string key)
	{
		Headset h = toolsFor;
		if (h == null || busy)
		{
			return;
		}
		if (key == "wake")
		{
			if (toolsAction)
			{
				return;
			}
			toolsAction = true;
			toolsNote.Text = "Waking the headset...";
			ThreadPool.QueueUserWorkItem(delegate
			{
				Tools.Wake(h.Serial);
				Ui(delegate
				{
					toolsAction = false;
					if (tools.Visible && toolsFor == h)
					{
						toolsNote.Text = string.Empty;
						RefreshLive();
					}
				});
			});
			return;
		}
		if (toolsAction)
		{
			return;
		}
		if (key == "updates-off" && MessageBox.Show(this, "Stop system updates on this headset?\n\nThe headset keeps the software it has now. Games and apps are not removed. You can allow updates again at any time.\n\nDo this only when no update is downloading.", "Stop updates", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
		{
			toolsNote.Text = "No change. Updates are still on.";
			return;
		}
		toolsAction = true;
		toolsNote.Text = "Working on the headset...";
		ThreadPool.QueueUserWorkItem(delegate
		{
			string value = key switch
			{
				"keep-until" => Tools.KeepUntilRestart(h.Serial), 
				"keep-forever" => Tools.KeepForever(h.Serial), 
				"keep-off" => Tools.KeepOff(h.Serial), 
				"overlay-on" => Tools.Overlay(h.Serial, on: true), 
				"updates-off" => Tools.Updates(h.Serial, stop: true), 
				"updates-on" => Tools.Updates(h.Serial, stop: false), 
				_ => Tools.Overlay(h.Serial, on: false), 
			};
			Ui(delegate
			{
				toolsAction = false;
				if (tools.Visible && toolsFor == h)
				{
					toolsNote.Text = value;
					FillTools();
				}
			});
		});
	}

	private void RefreshLive()
	{
		if (!tools.Visible || toolsFor == null || toolsBusy)
		{
			return;
		}
		toolsBusy = true;
		Headset h = toolsFor;
		ThreadPool.QueueUserWorkItem(delegate
		{
			string state = Tools.ScreenState(h.Serial);
			bool awake = state.Equals("ON", StringComparison.OrdinalIgnoreCase) || state.Equals("Awake", StringComparison.OrdinalIgnoreCase);
			if (!awake)
			{
				string problem = ((state.Length == 0) ? "The headset did not answer.\nCheck the cable." : "The screen is asleep.\nPress Wake screen,\nthen wait a few seconds.");
				Ui(delegate
				{
					toolsBusy = false;
					if (tools.Visible && toolsFor == h && liveCard != null)
					{
						liveCard.Update(null, null, problem);
					}
				});
				return;
			}
			// Only ask for a picture when the display says it is on. A screencap on a
			// sleeping display can wait for many seconds and stall this card.
			byte[] png = Tools.Shot(h.Serial);
			string shot = ((png != null) ? string.Empty : "The screen is on.\nWaiting for the picture...");
			Ui(delegate
			{
				if (tools.Visible && toolsFor == h && liveCard != null)
				{
					liveCard.Update(png, null, shot);
				}
			});
			if (png == null)
			{
				Ui(delegate
				{
					toolsBusy = false;
				});
				return;
			}
			// The picture is already on screen. The stats can arrive a moment later
			// without holding it back.
			List<string[]> perf = Tools.Perf(h.Serial);
			Ui(delegate
			{
				toolsBusy = false;
				if (tools.Visible && toolsFor == h && liveCard != null)
				{
					liveCard.SetStats(perf);
				}
			});
		});
	}

	private void ClearToolRows()
	{
		foreach (Control item in toolRows.Controls.Cast<Control>().ToList())
		{
			toolRows.Controls.Remove(item);
			item.Dispose();
		}
	}

	private void CloseTools()
	{
		toolsTick.Stop();
		toolsFor = null;
		liveCard = null;
		ShowPanel(null);
		signature = null;
		Scan();
	}

	private void BuildRoot()
	{
		root = new Surface
		{
			Bounds = R(1f, 41f, 758f, 658f),
			BackColor = Theme.Black,
			Visible = false
		};
		rootTitle = new Label
		{
			Bounds = R(28f, 12f, 700f, 30f),
			Font = Theme.F(15f, bold: true),
			ForeColor = Theme.White,
			UseMnemonic = false
		};
		root.Controls.Add(rootTitle);
		rootNote = new Label
		{
			Bounds = R(28f, 44f, 716f, 38f),
			Font = Theme.F(10f, bold: true),
			ForeColor = Theme.White,
			UseMnemonic = false,
			Text = string.Empty
		};
		root.Controls.Add(rootNote);
		rootRows = new FlowLayoutPanel
		{
			Bounds = R(26f, 86f, 720f, 492f),
			FlowDirection = FlowDirection.TopDown,
			WrapContents = false,
			AutoScroll = true,
			BackColor = Theme.Black
		};
		DarkScroll(rootRows);
		root.Controls.Add(rootRows);
		FlatButton flatButton = Button(root, "Back", primary: false, 28f, 592f, 150f, 44f);
		flatButton.Click += delegate
		{
			CloseRoot();
		};
	}

	private void OpenRoot(Headset h)
	{
		if (!busy && h != null)
		{
			rootFor = h;
			rootResult = string.Empty;
			ShowPanel(root);
			rootTitle.Text = "ROOT // " + h.Name.ToUpperInvariant();
			rootNote.Text = string.Empty;
			FillRoot();
		}
	}

	private void FillRoot()
	{
		Headset h = rootFor;
		if (h == null || rootBusy)
		{
			return;
		}
		rootBusy = true;
		ClearRootRows();
		Row row = new Row(rootRows.Width - SystemInformation.VerticalScrollBarWidth - P(6f))
		{
			Title = h.Name + "   " + h.Serial
		};
		row.Set(1, "Checking the headset and the build list...");
		rootRows.Controls.Add(row);
		ThreadPool.QueueUserWorkItem(delegate
		{
			CompatDb.RefreshIfOld(CompatDb.RefreshAfterHours);
			RootInfo info = Root.Check(h.Serial);
			Ui(delegate
			{
				rootBusy = false;
				if (root.Visible && rootFor == h)
				{
					rootInfo = info;
					BuildRootCards(h, info);
				}
			});
		});
	}

	private void BuildRootCards(Headset h, RootInfo info)
	{
		int num = rootRows.Width - SystemInformation.VerticalScrollBarWidth - P(6f);
		ClearRootRows();
		rootRows.Controls.Add(new CompatCard(info, num, DoRoot));
		if (rootResult.Length > 0)
		{
			rootRows.Controls.Add(new ToolCard("LAST ONE CLICK RUN", rootResult, string.Empty, new string[0][], DoRoot, num));
		}
		bool afterRoot = info.Rooted || rootResult.StartsWith("Root is on");
		string allStatus;
		string[][] allActions;
		if (rootTask)
		{
			allStatus = "Running. The line at the top of the screen shows the current step.";
			allActions = new string[0][];
		}
		else if (info.Rooted)
		{
			allStatus = "Root is active now. The next card has the notes.";
			allActions = new string[3][]
			{
				new string[2] { "Open Magisk", "magisk" },
				new string[2] { "Open root app", "launch" },
				new string[2] { "Check again", "check" }
			};
		}
		else if (!info.Supported)
		{
			allStatus = "Blocked on this build.";
			allActions = new string[1][]
			{
				new string[2] { "Check again", "check" }
			};
		}
		else if (!info.Cable)
		{
			allStatus = (h.Serial.Contains(":") ? "Wi-Fi entry. Plug in the USB cable and pick the USB entry." : "Plug in the USB cable to start.");
			allActions = new string[1][]
			{
				new string[2] { "Check again", "check" }
			};
		}
		else
		{
			allStatus = (Root.HasApk ? "Ready. The root app file is downloaded." : "Ready. The root app downloads on the first run (about 20 MB).");
			allActions = new string[1][]
			{
				new string[2] { "Do everything", "all" }
			};
		}
		string allText = (!info.Supported ? ("COMPATIBILITY: " + info.Status + ". " + ((info.Compat == null) ? string.Empty : info.Compat.Summary) + "\n\nNOTHING is downloaded or installed on this build. The dashboard at the top shows every source and date. The SAFE ROOT CHECK card below has the full report.") : ((afterRoot && !rootTask) ? "Root is on. You do not need this card now. If the headset restarts, root is gone; after a new check this card shows the full steps again." : "ONE PRESS DOES EVERY PC STEP. You only tap in the headset.\n\nPLUG IN THE USB CABLE FIRST. Root does not start without it. Keep it in the whole time. The PC uses it to install the app and to wait for root.\n\nRoot can crash or damage the headset. The root app is an exploit, not a Meta feature.\n\nThe app checks the build, checks Wi-Fi, downloads the root app if it is missing, installs it, opens Singularity in the headset, and waits 5 minutes for root.\n\nWHAT YOU DO IN THE HEADSET:\n1. Put the headset on. The app opens Singularity for you.\n2. If Singularity does not show, go Home > Library (the grid icon) > Unknown Sources (the menu at the top right) > Singularity.\n3. Tap SETUP WIRELESS ADB. Tap Allow on every prompt.\n4. Tap ROOT NOW. Tap Grant.\n5. The headset restarts by itself. This is normal.\n6. After the restart, open Sing Magisk: Home > Library > Unknown Sources > Sing Magisk. Tap Grant for Singularity and for ADB.\n\nThe line at the top of this screen tells you the current step. Root is TEMPORARY: a restart removes it."));
		string allTitle = ((afterRoot && !rootTask) ? "ROOT IS ON" : "ONE CLICK ROOT");
		rootRows.Controls.Add(new ToolCard(allTitle, allText, allStatus, allActions, DoRoot, num));
		if (!info.Supported)
		{
			rootRows.Controls.Add(new ToolCard("SAFE ROOT CHECK", "Status: " + info.Status + ". " + ((info.Compat == null) ? string.Empty : info.Compat.NextStep) + "\n\nThis card is read-only. It does not download, install, downgrade or change anything. The project page has the live build list.", "Read-only. Nothing here changes the headset.", new string[4][]
			{
				new string[2] { "Copy safety report", "safety-copy" },
				new string[2] { "Project page", "project" },
				new string[2] { "Guide", "guide" },
				new string[2] { "Check again", "check" }
			}, DoRoot, num));
			rootRows.Controls.Add(new ToolCard("SAFE ROOT REPORT", Root.SafeReport(info, h), string.Empty, new string[0][], DoRoot, num));
		}
		if (afterRoot)
		{
			rootRows.Controls.Add(new ToolCard("AFTER ROOT", "Root is on. These are the notes for using it.\n\n1. Keep the USB cable in. The PC uses it for the root shell, the app backup and installs.\n2. If the headset restarts, wait for the Home screen. This is normal.\n3. Open Sing Magisk: Home > Library > Unknown Sources > Sing Magisk. Tap Grant for Singularity. Tap Grant again if the headset asks to let ADB use root.\n4. Open the root app again: Home > Library > Unknown Sources > Singularity.\n5. Root is TEMPORARY. After every restart, open Singularity and tap ROOT NOW again. Then open Sing Magisk and tap Grant.\n6. On the PC, these now work: Root shell (a root command window), Back up apps (copies every app file to Documents), Wireless ADB on/off (no cable), and installing APKs.", "The root stays on until the headset restarts.", new string[0][], DoRoot, num));
		}
		string status = "Status: " + info.Status + "\nModel: " + Root.Name(info.Model) + " (" + info.Model + ")\nFirmware: " + info.Build + " / Android " + info.Android + "\nMethod: " + info.Method + "\nBootloader: " + info.Boot + "\nRoot now: " + info.Root + "\nUSB cable: " + (info.Cable ? "in" : (h.Serial.Contains(":") ? "Wi-Fi entry - use the USB entry" : "OUT - plug it in to root")) + "\n\n" + info.Support + "\n\nData: " + info.DataOrigin + ", verified " + info.CheckedOn + ".";
		rootRows.Controls.Add(new ToolCard("THIS HEADSET", status, string.Empty, new string[2][]
		{
			new string[2] { "Check again", "check" },
			new string[2] { "Copy report", "copy" }
		}, DoRoot, num));
		string status2 = (info.Supported ? (Root.HasApk ? "Root app file: downloaded. Press Install root app." : "Root app file: not downloaded.") : "Locked: compatibility is " + info.Status + ", so the app does not offer the root app.");
		string[][] array = (info.Supported ? (Root.HasApk ? new string[3][]
		{
			new string[2] { "Install root app", "install" },
			new string[2] { "Guide", "guide" },
			new string[2] { "Project page", "project" }
		} : new string[3][]
		{
			new string[2] { "Download root app", "download" },
			new string[2] { "Guide", "guide" },
			new string[2] { "Project page", "project" }
		}) : new string[2][]
		{
			new string[2] { "Guide", "guide" },
			new string[2] { "Project page", "project" }
		});
		rootRows.Controls.Add(new ToolCard("ROOT YOUR QUEST", "Root gives apps and ADB full control of the headset. The public root app is an exploit, not a Meta feature. Root can crash or damage the headset. Root is TEMPORARY: it is gone when the headset restarts, until you run the root app again.\n\nONE CLICK ROOT above does the PC work and shows the headset steps. It needs the USB cable. The buttons here are the manual fallback.", status2, array, DoRoot, num));
		string[][] array2 = (info.Rooted ? new string[3][]
		{
			new string[2] { "Root shell", "shell" },
			new string[2] { "Back up apps", "backup" },
			new string[2] { "Check again", "check" }
		} : new string[2][]
		{
			new string[2] { "Back up apps", "backup" },
			new string[2] { "Check again", "check" }
		});
		rootRows.Controls.Add(new ToolCard("ON THE HEADSET", "Back up apps copies each installed app file to this PC. Root shell opens a command window already in the root shell; it needs root. Check again reads the headset after you press Root Now.", info.Rooted ? "Root is active now." : "No root now. Root shell turns on when the headset has root.", array2, DoRoot, num));
		rootRows.Controls.Add(new ToolCard("ON THE PC", "Wireless ADB lets ADB work without the cable; the headset must be on Wi-Fi. The ADB window opens a command prompt with ADB ready and the backup folder as its place. Reboot restarts the headset, and temporary root is lost.", string.Empty, new string[4][]
		{
			new string[2] { "Wireless ADB on", "wifi-on" },
			new string[2] { "Wireless ADB off", "wifi-off" },
			new string[2] { "ADB window", "pc" },
			new string[2] { "Reboot", "reboot" }
		}, DoRoot, num));
		rootRows.Controls.Add(new ToolCard("FIRMWARE & RECOVERY", "Read-only firmware status for this headset: current build, supported builds, rollback status, official recovery options, data-loss warnings, and ADB and USB checks.\n\nMeta has no general firmware downgrade tool. The app does not flash, downgrade, unlock, erase or bypass anything.", "Rollback status: " + Firmware.Decide(info, info.Ptc).Status + ". No firmware is downloaded or installed.", new string[1][]
		{
			new string[2] { "Open firmware center", "firmware" }
		}, DoRoot, num));
		rootRows.Controls.Add(new ToolCard("RECOVERY CENTER", "Official Meta pages for a headset that will not start: factory reset, the boot screen, ADB and USB help, and the difference between a software fault and a hardware fault.\n\nThis card only opens pages. It does not reset, flash, unlock or erase anything. No recovery is promised.", "Data loss warning: a factory reset erases all data on the headset.", new string[1][]
		{
			new string[2] { "Open recovery center", "recovery" }
		}, DoRoot, num));
	}

	private void DoRoot(string key)
	{
		Headset h = rootFor;
		if (h == null || busy)
		{
			return;
		}
		// A run owns the screen; a second press must not clear its live card.
		if (rootTask)
		{
			return;
		}
		switch (key)
		{
		case "check":
			FillRoot();
			return;
		case "firmware":
			OpenFirmware(fromRoot: true);
			return;
		case "recovery":
			OpenRecovery(fromRoot: true);
			return;
		case "compat-refresh":
			if (rootTask)
			{
				return;
			}
			rootTask = true;
			rootNote.Text = "Checking the live build list...";
			ThreadPool.QueueUserWorkItem(delegate
			{
				CompatDb.Refresh(true);
				Ui(delegate
				{
					rootTask = false;
					if (root.Visible && rootFor == h)
					{
						rootNote.Text = "Build list checked. Reading the headset...";
						FillRoot();
					}
				});
			});
			return;
		case "compat-copy":
			if (rootInfo != null)
			{
				try
				{
					Clipboard.SetText(Root.DashboardText(rootInfo) + "\nPREPARATION CHECK\n" + string.Join("\n", rootInfo.Prep.ToArray()));
					rootNote.Text = "Dashboard copied.";
				}
				catch (Exception)
				{
					rootNote.Text = "Copy failed.";
				}
			}
			return;
		case "safety-copy":
			if (rootInfo != null)
			{
				try
				{
					Clipboard.SetText(Root.SafeReport(rootInfo, h));
					rootNote.Text = "Safety report copied.";
				}
				catch (Exception)
				{
					rootNote.Text = "Copy failed.";
				}
			}
			return;
		case "copy":
			if (rootInfo != null)
			{
				try
				{
					Clipboard.SetText(Root.Report(rootInfo, h));
					rootNote.Text = "Root report copied.";
				}
				catch (Exception)
				{
					rootNote.Text = "Copy failed.";
				}
			}
			return;
		case "guide":
			Root.OpenUrl(Root.GuideUrl);
			rootNote.Text = "Guide opened in your browser.";
			return;
		case "project":
			Root.OpenUrl(Root.ProjectUrl);
			rootNote.Text = "Project page opened in your browser.";
			return;
		case "shell":
			Root.RootShell(h.Serial);
			rootNote.Text = "Opened a root shell window on the PC.";
			return;
		case "pc":
			Root.AdbWindow(h.Serial);
			rootNote.Text = "Opened an ADB window on the PC.";
			return;
		case "reboot":
			if (MessageBox.Show(this, "Restart the headset now? Temporary root is lost.", Text, MessageBoxButtons.YesNo) == DialogResult.Yes)
			{
				rootNote.Text = Root.Reboot(h.Serial);
			}
			return;
		case "magisk":
			rootNote.Text = Root.OpenActivity(h.Serial, Root.MagiskActivity, "Singularity-Magisk");
			return;
		case "launch":
			rootNote.Text = Root.OpenActivity(h.Serial, Root.MainActivity, "the root app");
			return;
		case "all":
			if (rootTask)
			{
				return;
			}
			if (rootInfo != null && !rootInfo.Supported)
			{
				rootNote.Text = "Blocked: " + rootInfo.Status + ". Nothing will run.";
				return;
			}
			if (rootInfo != null && !rootInfo.Cable)
			{
				rootNote.Text = Root.CableNeeded(h.Serial);
				return;
			}
			rootTask = true;
			Root.RunCancel = false;
			rootResult = string.Empty;
			rootNote.Text = "NOW: Checking the build...";
			if (rootInfo != null)
			{
				BuildRootCards(h, rootInfo);
			}
			ThreadPool.QueueUserWorkItem(delegate
			{
				string value = Root.OneClick(h.Serial, 300, delegate(string m)
				{
					Ui(delegate
					{
						if (root.Visible)
						{
							rootNote.Text = "NOW: " + m;
						}
					});
				});
				Ui(delegate
				{
					rootTask = false;
					if (root.Visible && rootFor == h)
					{
						rootResult = value;
						rootNote.Text = value.StartsWith("Root is on") ? "Root is on. The AFTER ROOT card has the notes." : "Finished. See LAST ONE CLICK RUN above.";
						FillRoot();
					}
				});
			});
			return;
		}
		if (rootTask)
		{
			return;
		}
		if (key == "install" && rootInfo != null && !rootInfo.Cable)
		{
			rootNote.Text = Root.CableNeeded(h.Serial, "Install root app");
			return;
		}
		if (key == "download" && MessageBox.Show(this, "Download the third-party root app (about 20 MB) from the project's GitHub page?\n\nIt is an exploit. Root can crash or damage the headset.", Text, MessageBoxButtons.YesNo) != DialogResult.Yes)
		{
			return;
		}
		if (key == "install" && MessageBox.Show(this, "Install the root app on the headset?\n\nOnly do this when the build check says supported. Root can crash or damage the headset.", Text, MessageBoxButtons.YesNo) != DialogResult.Yes)
		{
			return;
		}
		string text = "Working...";
		if (key == "backup")
		{
			Root.BackupCancel = false;
			text = "Backing up app files...";
		}
		rootTask = true;
		rootNote.Text = text;
		ThreadPool.QueueUserWorkItem(delegate
		{
			string value = key switch
			{
				"download" => Root.DownloadApk(delegate(int p)
				{
					Ui(delegate
					{
						if (root.Visible)
						{
							rootNote.Text = "Downloading the root app... " + p + "%";
						}
					});
				}), 
				"install" => Root.InstallApk(h.Serial), 
				"backup" => Root.BackupApps(h.Serial, int.MaxValue, delegate(int n, int total)
				{
					Ui(delegate
					{
						if (root.Visible)
						{
							rootNote.Text = "Backing up app files... " + n + " of " + total;
						}
					});
				}), 
				"wifi-on" => Root.WifiOn(h.Serial), 
				"wifi-off" => Root.WifiOff(h.Serial), 
				_ => "Unknown action", 
			};
			Ui(delegate
			{
				rootTask = false;
				if (root.Visible && rootFor == h)
				{
					rootNote.Text = value;
					FillRoot();
				}
			});
		});
	}

	private void BuildRecovery()
	{
		recovery = new Surface
		{
			Bounds = R(1f, 41f, 758f, 658f),
			BackColor = Theme.Black,
			Visible = false
		};
		recoveryTitle = new Label
		{
			Bounds = R(28f, 12f, 700f, 30f),
			Font = Theme.F(15f, bold: true),
			ForeColor = Theme.White,
			UseMnemonic = false
		};
		recovery.Controls.Add(recoveryTitle);
		recoveryNote = new Label
		{
			Bounds = R(28f, 44f, 716f, 16f),
			Font = Theme.F(8.5f, bold: false),
			ForeColor = Theme.Dim,
			UseMnemonic = false,
			Text = "Read-only. Official pages. Nothing here changes the headset."
		};
		recovery.Controls.Add(recoveryNote);
		recoveryRows = new FlowLayoutPanel
		{
			Bounds = R(26f, 66f, 720f, 512f),
			FlowDirection = FlowDirection.TopDown,
			WrapContents = false,
			AutoScroll = true,
			BackColor = Theme.Black
		};
		DarkScroll(recoveryRows);
		recovery.Controls.Add(recoveryRows);
		FlatButton flatButton = Button(recovery, "Back", primary: false, 28f, 592f, 150f, 44f);
		flatButton.Click += delegate
		{
			CloseRecovery();
		};
	}

	private void OpenRecovery(bool fromRoot, bool fromFirmware = false)
	{
		if (busy)
		{
			return;
		}
		recoveryBackToRoot = fromRoot && rootFor != null;
		recoveryBackToFirmware = fromFirmware;
		recoveryTitle.Text = "RECOVERY CENTER";
		recoveryNote.Text = "Read-only. Official pages. Nothing here changes the headset.";
		ClearRecoveryRows();
		int num = recoveryRows.Width - SystemInformation.VerticalScrollBarWidth - P(6f);
		foreach (ToolCard card in Recovery.Cards(num, DoRecovery))
		{
			recoveryRows.Controls.Add(card);
		}
		ShowPanel(recovery);
	}

	private void DoRecovery(string key)
	{
		if (key == "back")
		{
			CloseRecovery();
			return;
		}
		if (key == "copy")
		{
			try
			{
				Clipboard.SetText(Recovery.Report());
				recoveryNote.Text = "Recovery information copied.";
			}
			catch (Exception)
			{
				recoveryNote.Text = "Copy failed.";
			}
			return;
		}
		string url = Recovery.Url(key);
		if (url.Length > 0)
		{
			Root.OpenUrl(url);
			recoveryNote.Text = "Opened the official page in your browser.";
		}
	}

	private void ClearRecoveryRows()
	{
		foreach (Control item in recoveryRows.Controls.Cast<Control>().ToList())
		{
			recoveryRows.Controls.Remove(item);
			item.Dispose();
		}
	}

	private void CloseRecovery()
	{
		if (recoveryBackToFirmware)
		{
			recoveryBackToFirmware = false;
			ShowPanel(firmware);
			return;
		}
		if (recoveryBackToRoot && rootFor != null)
		{
			ShowPanel(root);
			FillRoot();
			return;
		}
		ShowPanel(null);
		signature = null;
		Scan();
	}

	private void BuildFirmware()
	{
		firmware = new Surface
		{
			Bounds = R(1f, 41f, 758f, 658f),
			BackColor = Theme.Black,
			Visible = false
		};
		firmwareTitle = new Label
		{
			Bounds = R(28f, 12f, 700f, 30f),
			Font = Theme.F(15f, bold: true),
			ForeColor = Theme.White,
			UseMnemonic = false,
			Text = "FIRMWARE & RECOVERY"
		};
		firmware.Controls.Add(firmwareTitle);
		firmwareNote = new Label
		{
			Bounds = R(28f, 44f, 716f, 16f),
			Font = Theme.F(8.5f, bold: false),
			ForeColor = Theme.Dim,
			UseMnemonic = false,
			Text = "Read-only. No firmware is downloaded, flashed, downgraded or erased."
		};
		firmware.Controls.Add(firmwareNote);
		firmwareRows = new FlowLayoutPanel
		{
			Bounds = R(26f, 66f, 720f, 512f),
			FlowDirection = FlowDirection.TopDown,
			WrapContents = false,
			AutoScroll = true,
			BackColor = Theme.Black
		};
		DarkScroll(firmwareRows);
		firmware.Controls.Add(firmwareRows);
		FlatButton flatButton = Button(firmware, "Back", primary: false, 28f, 592f, 150f, 44f);
		flatButton.Click += delegate
		{
			CloseFirmware();
		};
	}

	private void OpenFirmware(bool fromRoot)
	{
		if (busy)
		{
			return;
		}
		firmwareBackToRoot = fromRoot && rootFor != null;
		firmwareFor = rootFor;
		firmwareInfo = rootInfo;
		firmwareNote.Text = "Read-only. No firmware is downloaded, flashed, downgraded or erased.";
		if (firmwareFor == null)
		{
			firmwareNote.Text = "No headset selected. Open the Root screen and press Check for live diagnostics.";
			BuildFirmwareCards();
		}
		else if (firmwareInfo == null)
		{
			FillFirmware();
		}
		else
		{
			BuildFirmwareCards();
		}
		ShowPanel(firmware);
		ThreadPool.QueueUserWorkItem(delegate
		{
			MetaRelease.RefreshIfOld(6);
			Ui(delegate
			{
				if (firmware.Visible)
				{
					BuildFirmwareCards();
				}
			});
		});
	}

	private void BuildFirmwareCards()
	{
		ClearFirmwareRows();
		int num = firmwareRows.Width - SystemInformation.VerticalScrollBarWidth - P(6f);
		string ptc = Firmware.NormalizePtc(firmwareInfo?.Ptc ?? Firmware.LoadPtc());
		foreach (ToolCard card in Firmware.Cards(firmwareInfo, firmwareFor, ptc, num, DoFirmware))
		{
			firmwareRows.Controls.Add(card);
		}
	}

	private void FillFirmware()
	{
		Headset h = firmwareFor;
		if (h == null)
		{
			firmwareNote.Text = "No headset selected. Open the Root screen and press Check.";
			return;
		}
		if (firmwareBusy)
		{
			return;
		}
		firmwareBusy = true;
		firmwareNote.Text = "Reading the headset. This is read-only...";
		ClearFirmwareRows();
		ThreadPool.QueueUserWorkItem(delegate
		{
			RootInfo info = Root.Check(h.Serial);
			Ui(delegate
			{
				firmwareBusy = false;
				if (firmware.Visible && firmwareFor == h)
				{
					firmwareInfo = info;
					BuildFirmwareCards();
					firmwareNote.Text = "Read-only diagnostics finished. Nothing was changed.";
				}
			});
		});
	}

	private void DoFirmware(string key)
	{
		if (key == "back")
		{
			CloseFirmware();
			return;
		}
		if (key == "firmware-copy" || key == "copy-firmware")
		{
			try
			{
				Clipboard.SetText(Firmware.Report(firmwareInfo, firmwareFor));
				firmwareNote.Text = "Firmware report copied. It changed nothing.";
			}
			catch (Exception)
			{
				firmwareNote.Text = "Copy failed.";
			}
			return;
		}
		if (key == "copy-diag")
		{
			try
			{
				Clipboard.SetText(Firmware.Diagnostics(firmwareInfo, firmwareFor));
				firmwareNote.Text = "Read-only diagnostics copied.";
			}
			catch (Exception)
			{
				firmwareNote.Text = "Copy failed.";
			}
			return;
		}
		if (key == "ptc-on" || key == "ptc-off" || key == "ptc-unknown")
		{
			string value = key.Substring(4);
			bool saved = Firmware.SavePtc(value);
			if (firmwareInfo != null)
			{
				firmwareInfo.Ptc = Firmware.NormalizePtc(value);
			}
			BuildFirmwareCards();
			firmwareNote.Text = saved ? "PTC status saved as " + Firmware.PtcLabel(value) + ". This is your answer, not an ADB reading. Nothing on the headset changed." : "Could not save the PTC status. Check the app data folder.";
			return;
		}
		if (key == "backup-check")
		{
			BuildFirmwareCards();
			firmwareNote.Text = "Backup checked. It counts app files only; it is not a full user-data backup. Nothing on the headset changed.";
			return;
		}
		if (key == "meta-refresh")
		{
			firmwareNote.Text = "Reading Meta's official release note. This is read-only...";
			ThreadPool.QueueUserWorkItem(delegate
			{
				MetaRelease.Refresh();
				Ui(delegate
				{
					if (firmware.Visible)
					{
						BuildFirmwareCards();
						firmwareNote.Text = "Meta release note read. It gives a version, not an exact public build.";
					}
				});
			});
			return;
		}
		if (key == "firmware-refresh")
		{
			FillFirmware();
			return;
		}
		if (key == "compat-refresh")
		{
			firmwareNote.Text = "Refreshing supported firmware. This is read-only...";
			ThreadPool.QueueUserWorkItem(delegate
			{
				CompatDb.Refresh(force: true);
				Ui(delegate
				{
					if (firmware.Visible)
					{
						if (firmwareFor != null)
						{
							FillFirmware();
						}
						else
						{
							BuildFirmwareCards();
						}
						firmwareNote.Text = "Supported firmware refreshed. Nothing on the headset changed.";
					}
				});
			});
			return;
		}
		if (key == "copy-compat")
		{
			try
			{
				Clipboard.SetText(Firmware.SupportedText());
				firmwareNote.Text = "Supported firmware text copied.";
			}
			catch (Exception)
			{
				firmwareNote.Text = "Copy failed.";
			}
			return;
		}
		if (key == "recovery")
		{
			OpenRecovery(fromRoot: false, fromFirmware: true);
			return;
		}
		if (key == "doctor")
		{
			CloseFirmware();
			Diagnose();
			return;
		}
		string url = Firmware.Url(key);
		if (url.Length > 0)
		{
			Root.OpenUrl(url);
			firmwareNote.Text = "Opened the official page in your browser. Nothing on the headset changed.";
		}
	}

	private void ClearFirmwareRows()
	{
		foreach (Control item in firmwareRows.Controls.Cast<Control>().ToList())
		{
			firmwareRows.Controls.Remove(item);
			item.Dispose();
		}
	}

	private void CloseFirmware()
	{
		if (firmwareBackToRoot && rootFor != null)
		{
			ShowPanel(root);
			FillRoot();
			return;
		}
		ShowPanel(null);
		signature = null;
		Scan();
	}

	private void ClearRootRows()
	{
		foreach (Control item in rootRows.Controls.Cast<Control>().ToList())
		{
			rootRows.Controls.Remove(item);
			item.Dispose();
		}
	}

	private void CloseRoot()
	{
		Root.BackupCancel = true;
		Root.RunCancel = true;
		rootTask = false;
		rootFor = null;
		rootInfo = null;
		ShowPanel(null);
		signature = null;
		Scan();
	}

	private void BuildDev()
	{
		dev = new Surface
		{
			Bounds = R(1f, 41f, 758f, 658f),
			BackColor = Theme.Black,
			Visible = false
		};
		devTitle = new Label
		{
			Bounds = R(28f, 12f, 700f, 30f),
			Font = Theme.F(15f, bold: true),
			ForeColor = Theme.White,
			UseMnemonic = false
		};
		dev.Controls.Add(devTitle);
		devNote = new Label
		{
			Bounds = R(28f, 44f, 716f, 16f),
			Font = Theme.F(8.5f, bold: false),
			ForeColor = Theme.Dim,
			UseMnemonic = false,
			Text = string.Empty
		};
		dev.Controls.Add(devNote);
		devRows = new FlowLayoutPanel
		{
			Bounds = R(26f, 62f, 720f, 516f),
			FlowDirection = FlowDirection.TopDown,
			WrapContents = false,
			AutoScroll = true,
			BackColor = Theme.Black
		};
		DarkScroll(devRows);
		dev.Controls.Add(devRows);
		FlatButton flatButton = Button(dev, "Back", primary: false, 28f, 592f, 150f, 44f);
		flatButton.Click += delegate
		{
			CloseDev();
		};
		devTick.Interval = 3000;
		devTick.Tick += delegate
		{
			FillDev();
		};
	}

	private void OpenDev(Headset h)
	{
		if (!busy && h != null)
		{
			devFor = h;
			devKey = string.Empty;
			ShowPanel(dev);
			devTitle.Text = "DEVELOPER MODE // " + h.Name.ToUpperInvariant();
			devNote.Text = string.Empty;
			FillDev();
			devTick.Start();
		}
	}

	private void FillDev()
	{
		Headset h = devFor;
		if (h == null || devBusy || !dev.Visible)
		{
			return;
		}
		devBusy = true;
		ThreadPool.QueueUserWorkItem(delegate
		{
			DevStatus devStatus = DevMode.Check(h);
			string text = devStatus.Kind + "|" + devStatus.Serial + "|" + devStatus.Text;
			bool rebuild = text != devKey;
			devKey = text;
			Ui(delegate
			{
				devBusy = false;
				if (dev.Visible && devFor == h)
				{
					this.devStatus = devStatus;
					if (rebuild)
					{
						if (devNote.Text == "Checking...")
						{
							devNote.Text = string.Empty;
						}
						BuildDevCards(h, devStatus);
					}
				}
			});
		});
	}

	private void BuildDevCards(Headset h, DevStatus s)
	{
		int num = devRows.Width - SystemInformation.VerticalScrollBarWidth - P(6f);
		ClearDevRows();
		devRows.Controls.Add(new ToolCard("NOW", s.Text + "\n\nThis screen checks again every 3 seconds while it is open.", string.Empty, new string[1][]
		{
			new string[2] { "Check now", "check" }
		}, DoDev, num));
		devRows.Controls.Add(new ToolCard("TURN IT ON", DevMode.Steps + "\n\nMeta must switch developer mode on. The PC cannot do it: until the switch is on, the headset ignores ADB.", "Phone app page and the Meta developer dashboard are opened in your browser.", new string[3][]
		{
			new string[2] { "Phone steps", "phone" },
			new string[2] { "Meta dashboard", "dashboard" },
			new string[2] { "Copy steps", "copy" }
		}, DoDev, num));
		devRows.Controls.Add(new ToolCard("REPAIR ADB SETTINGS", "Sends the developer and ADB settings to the headset with ADB. It cannot switch Meta's developer mode on by itself, and it cannot help while ADB is blocked. Use the phone steps above first.", (s.Serial.Length > 0) ? ("ADB link: " + s.Serial) : "No ADB link yet.", new string[1][]
		{
			new string[2] { "Repair ADB now", "force" }
		}, DoDev, num));
	}

	private void DoDev(string key)
	{
		Headset h = devFor;
		if (h == null || busy)
		{
			return;
		}
		switch (key)
		{
		case "check":
			devNote.Text = "Checking...";
			devKey = string.Empty;
			FillDev();
			return;
		case "dashboard":
			Root.OpenUrl(DevMode.DashboardUrl);
			devNote.Text = "Meta developer dashboard opened in your browser.";
			return;
		case "phone":
			Root.OpenUrl(DevMode.HelpUrl);
			devNote.Text = "Developer mode steps opened in your browser.";
			return;
		case "copy":
			try
			{
				Clipboard.SetText(DevMode.Steps);
				devNote.Text = "Steps copied.";
			}
			catch (Exception)
			{
				devNote.Text = "Copy failed.";
			}
			return;
		}
		string text = (devStatus != null) ? devStatus.Serial : string.Empty;
		if (text.Length == 0)
		{
			devNote.Text = "No ADB link, so there is nothing to send. Turn developer mode on in the phone app first.";
			return;
		}
		devNote.Text = "Trying to force the ADB settings...";
		ThreadPool.QueueUserWorkItem(delegate
		{
			string value = DevMode.Force(text);
			Ui(delegate
			{
				if (dev.Visible && devFor == h)
				{
					devNote.Text = value;
					FillDev();
				}
			});
		});
	}

	private void ClearDevRows()
	{
		foreach (Control item in devRows.Controls.Cast<Control>().ToList())
		{
			devRows.Controls.Remove(item);
			item.Dispose();
		}
	}

	private void CloseDev()
	{
		devTick.Stop();
		devFor = null;
		devStatus = null;
		ShowPanel(null);
		signature = null;
		Scan();
	}

	private void SetTab(int which)
	{
		if (busy || overlay.Visible)
		{
			return;
		}
		// Leave the hidden screens asleep instead of running their timers.
		if (tools.Visible)
		{
			toolsTick.Stop();
		}
		if (dev.Visible)
		{
			devTick.Stop();
		}
		if (root.Visible)
		{
			Root.BackupCancel = true;
		}
		tab = which;
		tabInstall.Active = which == 0;
		tabFind.Active = which == 1;
		tabInstall.Invalidate();
		tabFind.Invalidate();
		ShowPanel(null);
		SyncSelection();
		if (which == 1)
		{
			LoadSideQuest();
			if (!storeLoaded || storeList.Controls.Count == 0)
			{
				StoreSearch();
			}
		}
	}

	private void BuildStore()
	{
		store = new Surface
		{
			Bounds = R(1f, 41f, 758f, 658f),
			BackColor = Theme.Black,
			Visible = false
		};
		storeTitle = new Label
		{
			Bounds = R(28f, 12f, 700f, 30f),
			Font = Theme.F(15f, bold: true),
			ForeColor = Theme.White,
			UseMnemonic = false,
			Text = "FIND APKS // SIDEQUEST"
		};
		store.Controls.Add(storeTitle);
		storeNote = new Label
		{
			Bounds = R(28f, 44f, 716f, 16f),
			Font = Theme.F(8.5f, bold: false),
			ForeColor = Theme.Dim,
			UseMnemonic = false,
			Text = "1. Find an app.   2. Press INSTALL.   3. Pick your headset. The app does the rest."
		};
		store.Controls.Add(storeNote);
		Surface frame = new Surface
		{
			Bounds = R(28f, 66f, 380f, 36f),
			BackColor = Theme.Card
		};
		frame.Paint += delegate(object s, PaintEventArgs e)
		{
			Theme.Box(e.Graphics, new RectangleF(0f, 0f, frame.Width - 1, frame.Height - 1), P(8f), Theme.Black, Theme.Line);
		};
		storeBox = new TextBox
		{
			BorderStyle = BorderStyle.None,
			BackColor = Theme.Black,
			ForeColor = Theme.White,
			Font = Theme.F(10f, bold: false),
			Bounds = R(10f, 8f, 360f, 20f)
		};
		storeBox.KeyDown += delegate(object s, KeyEventArgs e)
		{
			if (e.KeyCode == Keys.Enter)
			{
				e.SuppressKeyPress = true;
				StoreSearch();
			}
		};
		frame.Controls.Add(storeBox);
		store.Controls.Add(frame);
		storeSearch = Button(store, "Search", primary: true, 416f, 66f, 124f, 36f);
		storeSearch.Click += delegate
		{
			StoreSearch();
		};
		FlatButton flatButton5 = Button(store, "Use newest APK", primary: false, 548f, 66f, 172f, 36f);
		flatButton5.Click += delegate
		{
			FindNewest();
			SetTab(0);
		};
		Label targetLabel = new Label
		{
			Bounds = R(28f, 104f, 80f, 28f),
			Font = Theme.F(8.5f, bold: true),
			ForeColor = Theme.Red,
			UseMnemonic = false,
			Text = "INSTALL TO"
		};
		store.Controls.Add(targetLabel);
		storeTargets = new FlowLayoutPanel
		{
			Bounds = R(106f, 100f, 500f, 52f),
			FlowDirection = FlowDirection.LeftToRight,
			WrapContents = false,
			AutoScroll = true,
			BackColor = Theme.Black,
			Padding = new Padding(0, P(4f), 0, 0)
		};
		DarkScroll(storeTargets);
		store.Controls.Add(storeTargets);
		storeAll = Button(store, "All", primary: false, 614f, 104f, 50f, 28f);
		storeAll.Click += delegate
		{
			foreach (Headset h in headsets.Where((Headset h2) => h2.State == State.Ready))
			{
				selected.Add(h.Serial);
			}
			SyncSelection();
		};
		storeNone = Button(store, "None", primary: false, 670f, 104f, 50f, 28f);
		storeNone.Click += delegate
		{
			foreach (Headset h in headsets.Where((Headset h2) => h2.State == State.Ready))
			{
				selected.Remove(h.Serial);
			}
			SyncSelection();
		};
		storeList = new FlowLayoutPanel
		{
			Bounds = R(26f, 158f, 720f, 334f),
			FlowDirection = FlowDirection.TopDown,
			WrapContents = false,
			AutoScroll = true,
			BackColor = Theme.Black
		};
		DarkScroll(storeList);
		store.Controls.Add(storeList);
		sideQuest = Store.SideQuest();
		Label label = new Label
		{
			Bounds = R(28f, 500f, 400f, 16f),
			Font = Theme.F(8.5f, bold: true),
			ForeColor = Theme.Red,
			UseMnemonic = false,
			Text = "SIDEQUEST AND MORE PLACES"
		};
		store.Controls.Add(label);
		installSideQuest = Button(store, "CHECKING SIDEQUEST", primary: true, 28f, 520f, 190f, 32f);
		installSideQuest.Click += delegate
		{
			SideQuestInstall();
		};
		FlatButton flatButton2 = Button(store, "itch.io VR", primary: false, 232f, 520f, 150f, 32f);
		flatButton2.Click += delegate
		{
			Root.OpenUrl("https://itch.io/games/tag-vr");
		};
		FlatButton flatButton3 = Button(store, "GitHub Quest", primary: false, 390f, 520f, 150f, 32f);
		flatButton3.Click += delegate
		{
			Root.OpenUrl("https://github.com/topics/quest");
		};
		FlatButton flatButton4 = Button(store, "Meta store", primary: false, 548f, 520f, 172f, 32f);
		flatButton4.Click += delegate
		{
			Root.OpenUrl("https://www.meta.com/experiences/quest/");
		};
		Label label2 = new Label
		{
			Bounds = R(28f, 558f, 716f, 40f),
			Font = Theme.F(8f, bold: false),
			ForeColor = Theme.Dim,
			UseMnemonic = false,
			Text = "INSTALL SIDEQUEST puts the SideQuest app on your headset. The other buttons open a web page. Only download apps you have the right to use."
		};
		store.Controls.Add(label2);
	}

	private void StoreSearch()
	{
		if (storeBusy)
		{
			storeNote.Text = "A search is already running. Wait for it to finish.";
			return;
		}
		storeBusy = true;
		storeGen++;
		int gen = storeGen;
		string query = storeBox.Text.Trim();
		storeNote.Text = (query.Length == 0) ? "Loading new apps..." : "Searching SideQuest for " + query + "...";
		ThreadPool.QueueUserWorkItem(delegate
		{
			List<Store.App> apps = null;
			string error = null;
			try
			{
				apps = Store.Search(query, 40);
			}
			catch (Exception ex)
			{
				error = ex.Message;
			}
			Ui(delegate
			{
				storeBusy = false;
				// Results that arrive after the user leaves the tab are thrown away,
				// so the next visit starts a fresh search instead of showing an empty list.
				if (!store.Visible || gen != storeGen)
				{
					storeLoaded = false;
					return;
				}
				storeLoaded = apps != null;
				ClearStore();
				if (apps == null)
				{
					storeNote.Text = "SideQuest did not answer: " + error;
					return;
				}
				string text2 = ((query.Length == 0) ? "new apps" : ("\"" + query + "\""));
					storeNote.Text = ((apps.Count == 0) ? ("No Quest apps found for " + text2 + ". Try another word.") : (apps.Count + " apps for " + text2 + ". Press INSTALL and pick your headset."));
				int num = storeList.Width - SystemInformation.VerticalScrollBarWidth - P(6f);
				foreach (Store.App app in apps)
				{
					AppRow row = new AppRow(app, num, StoreInstall, StorePage, StoreRetry);
					storeRows[app.Id] = row;
					storeList.Controls.Add(row);
				}
				// The list answer has no file link. Read each app page in the
				// background, a few at a time, and turn its button on when the file
				// link arrives. A failed read leaves the safe PAGE action working.
				ThreadPool.QueueUserWorkItem(delegate
				{
					Parallel.ForEach(apps, new ParallelOptions
					{
						MaxDegreeOfParallelism = 4
					}, delegate(Store.App app)
					{
						CheckStoreApp(app, gen);
					});
				});
			});
		});
	}

	private void CheckStoreApp(Store.App app, int gen)
	{
		string json = string.Empty;
		for (int attempt = 0; attempt < 2 && gen == storeGen; attempt++)
		{
			try
			{
				json = Store.Detail(app.Id);
				break;
			}
			catch (Exception)
			{
				Thread.Sleep(400);
			}
		}
		if (gen != storeGen)
		{
			return;
		}
		string apk = ((json.Length > 0) ? Store.ApkFromDetail(json) : string.Empty);
		string version = Store.VersionFromDetail(json);
		bool failed = (json.Length == 0);
		Ui(delegate
		{
			if (gen == storeGen && storeRows.TryGetValue(app.Id, out AppRow row) && row != null && !row.IsDisposed)
			{
				app.Version = version;
				if (failed)
				{
					row.SetFailure();
				}
				else
				{
					row.SetDetail(apk);
				}
			}
		});
	}

	private void StoreRetry(Store.App app)
	{
		if (busy || app == null)
		{
			return;
		}
		int gen = storeGen;
		if (!storeRows.TryGetValue(app.Id, out AppRow row) || row == null || row.IsDisposed)
		{
			return;
		}
		row.BeginCheck();
		ThreadPool.QueueUserWorkItem(delegate
		{
			CheckStoreApp(app, gen);
		});
	}

	private void StorePage(Store.App app)
	{
		if (busy || app == null)
		{
			return;
		}
		Root.OpenUrl(app.Url);
		storeNote.Text = "Page opened in your browser. Not every app has a direct file.";
	}

	// The SideQuest app is installed from its own SideQuest catalog entry. The
	// file link changes with every release, so the detail answer is read first
	// and the package name is checked before the button turns on.
	private void LoadSideQuest()
	{
		if (sideQuest == null || sideQuestBusy || sideQuest.ApkUrl.Length > 0)
		{
			return;
		}
		sideQuestBusy = true;
		if (installSideQuest != null)
		{
			installSideQuest.Text = "CHECKING SIDEQUEST";
			installSideQuest.Enabled = false;
			installSideQuest.Invalidate();
		}
		ThreadPool.QueueUserWorkItem(delegate
		{
			string json = string.Empty;
			string error = string.Empty;
			try
			{
				json = Store.Detail(Store.SideQuestId);
			}
			catch (Exception ex)
			{
				error = ex.Message;
			}
			string apk = ((json.Length > 0) ? Store.ApkFromDetail(json) : string.Empty);
			string version = Store.VersionFromDetail(json);
			bool ok = Store.IsSideQuestDetail(json);
			Ui(delegate
			{
				sideQuestBusy = false;
				if (ok)
				{
					sideQuest.ApkUrl = apk;
					sideQuest.Version = version;
					if (installSideQuest != null)
					{
						installSideQuest.Text = "INSTALL SIDEQUEST";
						installSideQuest.Enabled = true;
						installSideQuest.Invalidate();
					}
				}
				else
				{
					sideQuest.ApkUrl = string.Empty;
					storeNote.Text = "SideQuest could not be checked: " + ((error.Length > 0) ? error : "the app file was not found.") + " Press RETRY SIDEQUEST.";
					if (installSideQuest != null)
					{
						installSideQuest.Text = "RETRY SIDEQUEST";
						installSideQuest.Enabled = true;
						installSideQuest.Invalidate();
					}
				}
			});
		});
	}

	// Yes, then the headset, then the panel. The terminal does the download and
	// the install; this method only asks the two questions.
	private void SideQuestInstall()
	{
		if (busy || sideQuest == null)
		{
			return;
		}
		if (sideQuest.ApkUrl.Length == 0)
		{
			if (!sideQuestBusy)
			{
				storeNote.Text = "Getting the SideQuest download link...";
				LoadSideQuest();
			}
			return;
		}
		if (Adb.Path == null)
		{
			MessageBox.Show(this, "This PC needs ADB first. Open the APK Installer tab and press DOWNLOAD ADB. Then come back and press INSTALL SIDEQUEST.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
			SetTab(0);
			return;
		}
		if (MessageBox.Show(this, "Install the SideQuest app in your headset?\n\nThe app downloads SideQuest and installs it on the headset you pick.\n\nPress YES to pick a headset.", "Install SideQuest", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
		{
			storeNote.Text = "No change. SideQuest was not installed.";
			return;
		}
		List<Headset> ready = headsets.Where((Headset h) => h.State == State.Ready).ToList();
		List<string> preselect = selected.Where((string s) => ready.Any((Headset h) => h.Serial == s)).ToList();
		if (preselect.Count == 0 && ready.Count == 1)
		{
			preselect.Add(ready[0].Serial);
		}
		using InstallPicker picker = new InstallPicker(sideQuest, () => headsets.Where((Headset h) => h.State == State.Ready).ToList(), preselect);
		if (picker.ShowDialog(this) != DialogResult.OK)
		{
			storeNote.Text = "No change. SideQuest was not installed.";
			return;
		}
		List<string> chosen = picker.SelectedSerials;
		if (chosen.Count == 0)
		{
			return;
		}
		selected.Clear();
		foreach (string serial in chosen)
		{
			selected.Add(serial);
		}
		SyncSelection();
		List<Headset> targets = headsets.Where((Headset h) => h.State == State.Ready && chosen.Contains(h.Serial)).ToList();
		if (targets.Count == 0)
		{
			storeNote.Text = "The headset disconnected. Plug it in and press INSTALL SIDEQUEST again.";
			return;
		}
		DownloadAndInstall(sideQuest, targets, "SIDEQUEST INSTALLED");
	}

	private void StoreInstall(Store.App app)
	{
		if (busy || app == null)
		{
			return;
		}
		if (Adb.Path == null)
		{
			MessageBox.Show(this, "This PC needs ADB first. Open the APK Installer tab and press DOWNLOAD ADB. Then come back and press INSTALL.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
			SetTab(0);
			return;
		}
		if (string.Equals(app.License, "PAID", StringComparison.OrdinalIgnoreCase))
		{
			storeNote.Text = "This app is paid. The app has no checkout; use OPEN PAGE.";
			return;
		}
		if (app.ApkUrl.Length == 0)
		{
			StorePage(app);
			return;
		}
		List<Headset> ready = headsets.Where((Headset h) => h.State == State.Ready).ToList();
		List<string> preselect = selected.Where((string s) => ready.Any((Headset h) => h.Serial == s)).ToList();
		if (preselect.Count == 0 && ready.Count == 1)
		{
			preselect.Add(ready[0].Serial);
		}
		using InstallPicker picker = new InstallPicker(app, () => headsets.Where((Headset h) => h.State == State.Ready).ToList(), preselect);
		if (picker.ShowDialog(this) != DialogResult.OK)
		{
			return;
		}
		List<string> chosen = picker.SelectedSerials;
		if (chosen.Count == 0)
		{
			return;
		}
		selected.Clear();
		foreach (string serial in chosen)
		{
			selected.Add(serial);
		}
		SyncSelection();
		List<Headset> targets = headsets.Where((Headset h) => h.State == State.Ready && chosen.Contains(h.Serial)).ToList();
		if (targets.Count == 0)
		{
			storeNote.Text = "The headset disconnected. Plug it in and press INSTALL again.";
			return;
		}
		DownloadAndInstall(app, targets);
	}

	private void DownloadAndInstall(Store.App app, List<Headset> targets, string installedTitle = null)
	{
		string curl = Path.Combine(Environment.SystemDirectory, "curl.exe");
		if (!File.Exists(curl))
		{
			MessageBox.Show(this, "This PC has no curl.exe, so the app cannot download. Update Windows, then try again.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
			return;
		}
		string folder = Path.Combine(Adb.DataDir, "store");
		string file = Path.Combine(folder, app.Id + ".apk");
		try
		{
			Directory.CreateDirectory(folder);
			if (File.Exists(file))
			{
				File.Delete(file);
			}
		}
		catch (Exception ex)
		{
			MessageBox.Show(this, "The old download could not be cleared: " + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
			return;
		}
		Deploy(file, targets, app.Name, app.ApkUrl, installedTitle);
	}

	private static string Short(string text, int max)
	{
		if (text == null)
		{
			return string.Empty;
		}
		return (text.Length <= max) ? text : (text.Substring(0, max - 3) + "...");
	}

	private void BuildStoreTargets()
	{
		if (storeTargets == null)
		{
			return;
		}
		storeTargets.SuspendLayout();
		foreach (Control item in storeTargets.Controls.Cast<Control>().ToList())
		{
			storeTargets.Controls.Remove(item);
			item.Dispose();
		}
		List<Headset> ready = headsets.Where((Headset h) => h.State == State.Ready).ToList();
		foreach (Headset h in ready)
		{
			Headset head = h;
			storeTargets.Controls.Add(new TargetChip(h, selected.Contains(h.Serial), delegate
			{
				if (selected.Contains(head.Serial))
				{
					selected.Remove(head.Serial);
				}
				else
				{
					selected.Add(head.Serial);
				}
				SyncSelection();
			}));
		}
		if (ready.Count == 0)
		{
			Label none = new Label
			{
				Bounds = new Rectangle(Theme.P(8f), Theme.P(6f), Theme.P(330f), Theme.P(18f)),
				Font = Theme.F(8f, bold: false),
				ForeColor = Theme.Dim,
				UseMnemonic = false,
				Text = "No ready headset. Plug in a Quest and wait."
			};
			storeTargets.Controls.Add(none);
		}
		storeTargets.ResumeLayout();
	}

	private void SyncSelection()
	{
		foreach (DeviceCard card in list.Controls.OfType<DeviceCard>())
		{
			card.Checked = card.Ready && selected.Contains(card.H.Serial);
		}
		UpdateButtons();
	}

	private void ClearStore()
	{
		storeRows.Clear();
		foreach (Control item in storeList.Controls.Cast<Control>().ToList())
		{
			storeList.Controls.Remove(item);
			item.Dispose();
		}
	}

	private void SetDiagBusy(bool on)
	{
		diagnose.Enabled = !on;
		copy.Enabled = !on;
		again.Enabled = !on;
	}

	private void Diagnose()
	{
		if (busy)
		{
			return;
		}
		ShowPanel(diag);
		ClearChecks();
		diagTitle.Text = "> RUNNING DIAGNOSTICS...";
		SetDiagBusy(true);
		copy.Text = "Copy report";
		string path = ApkPath;
		ThreadPool.QueueUserWorkItem(delegate
		{
			List<Check> result = Doctor.Run(path);
			Ui(delegate
			{
				lastChecks = result;
				SetDiagBusy(false);
				if (diag.Visible)
				{
					int num = result.Count((Check c) => c.Level == Level.Fail);
					int num2 = result.Count((Check c) => c.Level == Level.Warn);
					diagTitle.Text = ((num > 0) ? (num + ((num != 1) ? " problems found" : " problem found")) : ((num2 <= 0) ? "Everything looks good" : "Working, with things to check"));
					ClearChecks();
					int num3 = checks.Width - SystemInformation.VerticalScrollBarWidth - P(6f);
					foreach (Check item in result.OrderByDescending((Check c) => c.Level))
					{
						checks.Controls.Add(new CheckRow(item, num3, Fix));
					}
					UpdateButtons();
				}
			});
		});
	}

	private void ClearChecks()
	{
		foreach (Control item in checks.Controls.Cast<Control>().ToList())
		{
			checks.Controls.Remove(item);
			item.Dispose();
		}
	}

	private void Fix(string action)
	{
		if (busy)
		{
			return;
		}
		switch (action)
		{
		case "help-dev":
			Help(State.NeedsDevMode);
			break;
		case "help-auth":
			Help(State.Unauthorized);
			break;
		case "driver":
			try
			{
				Process.Start("https://developers.meta.com/horizon/downloads/package/oculus-adb-drivers/");
				break;
			}
			catch (Exception)
			{
				MessageBox.Show(this, "https://developers.meta.com/horizon/downloads/package/oculus-adb-drivers/", "Open this page");
				break;
			}
		case "download":
			if (MessageBox.Show(this, "Download ADB from Google? This means you accept Google's Android SDK license.", Text, MessageBoxButtons.YesNo) == DialogResult.Yes)
			{
				DownloadAdb();
			}
			break;
		case "find":
			ShowPanel(null);
			FindNewest();
			break;
		case "restart":
		{
			diagTitle.Text = "Restarting ADB...";
			ClearChecks();
			SetDiagBusy(true);
			ThreadPool.QueueUserWorkItem(delegate
			{
				Adb.Run("kill-server", 10000);
				Adb.Run("start-server", 20000);
				Ui(delegate
				{
					Diagnose();
				});
			});
			break;
		}
		}
	}

	private void FindNewest()
	{
		if (finding)
		{
			return;
		}
		finding = true;
		find.Enabled = false;
		find.Text = "Searching...";
		string before = ApkPath;
		ThreadPool.QueueUserWorkItem(delegate
		{
			Found f = null;
			try
			{
				f = Finder.Newest();
			}
			catch (Exception ex)
			{
				Log.Write("ERROR APK search: " + ex.Message);
			}
			Ui(delegate
			{
				finding = false;
				find.Enabled = true;
				find.Text = "Find newest APK";
				if (!(ApkPath != before))
				{
					if (f == null)
					{
						apkText = "No APK found. Click Browse to pick it once, and that folder is remembered.";
						drop.Invalidate();
					}
					else
					{
						foundFor = f.Path;
						foundNote = "-  newest of " + f.Total + ", " + f.When.ToString("MMM d, h:mm tt");
						apk.Text = f.Path;
						CheckApk();
						apk.SelectionStart = apk.Text.Length;
					}
				}
			});
		});
	}

	private bool ApkOk()
	{
		return ApkPath.EndsWith(".apk", StringComparison.OrdinalIgnoreCase) && File.Exists(ApkPath);
	}

	private static bool IsApk(string path)
	{
		try
		{
			using ZipArchive zip = ZipFile.OpenRead(path);
			return zip.GetEntry("AndroidManifest.xml") != null;
		}
		catch (Exception)
		{
			return false;
		}
	}

	private void CheckApk()
	{
		apkGood = ApkOk();
		if (ApkPath.Length == 0)
		{
			apkText = "Drag an APK here, paste its file location, or click Browse.";
		}
		else if (apkGood)
		{
			apkText = "✓  " + Path.GetFileName(ApkPath) + "   " + ((double)new FileInfo(ApkPath).Length / 1048576.0).ToString("0.0") + " MB" + ((!(ApkPath == foundFor)) ? string.Empty : ("   " + foundNote));
		}
		else
		{
			apkText = "No APK file found at that location.";
		}
		drop.Invalidate();
		UpdateButtons();
	}

	private void UpdateButtons()
	{
		List<string> list = (from h in headsets
			where h.State == State.Ready
			select h.Serial).ToList();
		int num = list.Count((string s) => selected.Contains(s));
		bool flag = Adb.Path == null;
		getAdb.Visible = flag;
		install.Visible = !flag;
		install.Enabled = num > 0 && ApkOk();
		selectAll.Enabled = list.Count > 0;
		selectAll.Text = ((list.Count <= 0 || num != list.Count) ? "Select all" : "Select none");
		hintText = (flag ? "ADB (Android's install tool) is needed. Downloading it means you accept Google's Android SDK license." : ((!ApkOk()) ? "Choose an APK file to continue. Click a headset for its details." : ((num != 0) ? (num + ((num != 1) ? " headsets selected." : " headset selected.") + " A terminal will open and show every step.") : "Click a headset for its details. Click its square to pick it for install.")));
		if (storeTargets != null)
		{
			foreach (TargetChip chip in storeTargets.Controls.OfType<TargetChip>())
			{
				chip.On = selected.Contains(chip.Serial);
			}
		}
		body.Invalidate(R(0f, 560f, 760f, 90f));
	}

	private void WatchUsb()
	{
		// Windows tells us when a USB device comes or goes, so a headset shows up in about a
		// second instead of waiting for the next poll.
		try
		{
			usbWatch = new ManagementEventWatcher(new WqlEventQuery("SELECT * FROM Win32_DeviceChangeEvent"));
			usbWatch.EventArrived += delegate
			{
				Ui(delegate
				{
					usbDebounce.Stop();
					usbDebounce.Start();
				});
			};
			usbWatch.Start();
		}
		catch (Exception ex)
		{
			Log.Write("usb watch off: " + ex.Message);
			usbWatch = null;
		}
	}

	private void Scan()
	{
		if (scanning || busy || diag.Visible || info.Visible || tools.Visible || root.Visible || dev.Visible)
		{
			return;
		}
		scanning = true;
		scans++;
		ThreadPool.QueueUserWorkItem(delegate
		{
			List<Headset> found = null;
			try
			{
				found = Adb.Scan();
			}
			catch (Exception)
			{
			}
			Ui(delegate
			{
				scanning = false;
				if (found != null && !busy)
				{
					Show(found);
				}
			});
		});
	}

	private void Ui(Action a)
	{
		try
		{
			if (base.IsHandleCreated && !base.IsDisposed)
			{
				BeginInvoke(a);
			}
		}
		catch (InvalidOperationException)
		{
		}
	}

	private void Show(List<Headset> found)
	{
		string text = string.Join("|", found.Select((Headset h) => string.Concat(h.Serial, h.State, h.Name)).ToArray());
		headsets = found;
		if (text != signature)
		{
			signature = text;
			list.SuspendLayout();
			foreach (Control item in list.Controls.Cast<Control>().ToList())
			{
				list.Controls.Remove(item);
				item.Dispose();
			}
			int num = list.Width - SystemInformation.VerticalScrollBarWidth - P(6f);
			foreach (Headset item2 in found)
			{
				Headset head = item2;
				DeviceCard card = null;
				card = new DeviceCard(item2, selected.Contains(item2.Serial), num, delegate
				{
					if (card.Checked)
					{
						selected.Add(head.Serial);
					}
					else
					{
						selected.Remove(head.Serial);
					}
					UpdateButtons();
				}, delegate
				{
					Help(head.State);
				}, delegate
				{
					OpenInfo(head);
				}, delegate
				{
					OpenTools(head);
				}, delegate
				{
					OpenRoot(head);
				}, delegate
				{
					OpenDev(head);
				});
				list.Controls.Add(card);
			}
			Log.Write("scan: " + found.Count + " headset(s) " + text);
			if (found.Count == 0)
			{
				Surface empty = new Surface
				{
					Size = new Size(num, P(160f)),
					BackColor = Theme.Black
				};
				empty.Paint += delegate(object s, PaintEventArgs e)
				{
					Theme.Box(e.Graphics, new RectangleF(1f, 1f, empty.Width - 3, empty.Height - 3), P(14f), Theme.Card, Theme.Line);
					Theme.Text(e.Graphics, "No headsets found", 11f, bold: true, Theme.White, new Rectangle(0, P(46f), empty.Width, P(24f)), TextFormatFlags.HorizontalCenter);
					Theme.Text(e.Graphics, "Plug in a Quest and turn it on. The list updates by itself.", 9f, bold: false, Theme.Dim, new Rectangle(0, P(78f), empty.Width, P(24f)), TextFormatFlags.HorizontalCenter);
				};
				list.Controls.Add(empty);
			}
			list.ResumeLayout();
		}
		string targetSig = string.Join("|", found.Where((Headset h) => h.State == State.Ready).Select((Headset h) => h.Serial + h.Name).ToArray());
		if (targetSig != storeTargetSig)
		{
			storeTargetSig = targetSig;
			BuildStoreTargets();
		}
		int num2 = found.Count((Headset h) => h.State == State.Ready);
		if (found.Count == 0)
		{
			dots = (dots + 1) % 4;
			countText = "[looking for a headset" + new string('.', dots) + "]";
		}
		else
		{
			countText = "[" + num2 + " ready / " + (found.Count - num2) + " need attention]";
		}
		// Scan fast while nothing is ready; a found headset does not need a tight loop.
		int interval = ((num2 > 0) ? 3000 : 1500);
		if (poll.Interval != interval)
		{
			poll.Interval = interval;
		}
		body.Invalidate(R(145f, 215f, 345f, 40f));
		UpdateButtons();
	}

	private void Help(State s)
	{
		MessageBox.Show(this, s switch
		{
			State.NeedsDevMode => "Turn on Developer Mode:\n\n" + DevMode.Steps + "\n\nAlready on? Try another USB cable or port, or install the Oculus ADB Drivers from Meta's developer site.", 
			State.Unauthorized => "Put the headset on. In the \"Allow USB debugging?\" window, tick \"Always allow from this computer\" and choose Allow.\n\nNo window? Unplug the cable and plug it in again.", 
			_ => "Unplug the headset, restart it, and plug it back in.", 
		}, "How to fix");
	}

	private void ShowOverlay(string title, string sub)
	{
		overlayStop = null;
		rows.Controls.Clear();
		loadTitle.Text = title;
		loadSub.Text = sub;
		ring.Value = 0.0;
		ring.Center = string.Empty;
		ring.Spin(on: true);
		done.Text = "Cancel";
		ShowPanel(overlay);
	}

	// One place decides which full-screen panel is on top, so two can never stack.
	private void ShowPanel(Control panel)
	{
		body.Visible = panel == null && tab == 0;
		store.Visible = panel == store || (panel == null && tab == 1);
		overlay.Visible = panel == overlay;
		if (ring != null)
		{
			// The code rain keeps falling while the panel is open, including the
			// finish screen. It stops when the panel closes.
			if (panel == overlay)
			{
				ring.Start();
			}
			else
			{
				ring.Stop();
			}
		}
		diag.Visible = panel == diag;
		info.Visible = panel == info;
		tools.Visible = panel == tools;
		root.Visible = panel == root;
		dev.Visible = panel == dev;
		recovery.Visible = panel == recovery;
		firmware.Visible = panel == firmware;
	}

	private void Finish(string title, string sub)
	{
		busy = false;
		ring.Spin(on: false);
		loadTitle.Text = title;
		loadSub.Text = sub;
		done.Text = doneLabel;
		base.WindowState = FormWindowState.Normal;
		Activate();
	}

	private void KillTerminal()
	{
		Process process = terminal;
		try
		{
			if (process == null || process.HasExited)
			{
				return;
			}
			ProcessStartInfo processStartInfo = new ProcessStartInfo("taskkill", "/T /F /PID " + process.Id);
			processStartInfo.UseShellExecute = false;
			processStartInfo.CreateNoWindow = true;
			using Process process2 = Process.Start(processStartInfo);
			process2.WaitForExit(5000);
		}
		catch (Exception)
		{
			try
			{
				process.Kill();
			}
			catch (Exception)
			{
			}
		}
	}

	private List<Headset> Targets()
	{
		return headsets.Where((Headset h) => h.State == State.Ready && selected.Contains(h.Serial)).ToList();
	}

	private void Install()
	{
		List<Headset> targets = Targets();
		if (!ApkOk() || targets.Count == 0)
		{
			return;
		}
		string apkPath = Path.GetFullPath(ApkPath);
		History.Add(apkPath);
		Deploy(apkPath, targets, null, null);
	}

	private void Deploy(string apkPath, List<Headset> targets, string appName, string url, string installedTitle = null)
	{
		if (targets.Count == 0)
		{
			return;
		}
		bool downloading = !string.IsNullOrEmpty(url);
		string work = Path.Combine(Adb.DataDir, "run-" + DateTime.Now.Ticks);
		busy = true;
		cancelled = false;
		// The SideQuest flow owns the finish button only once the panel opens.
		// An early return before this point leaves the normal Done label alone.
		if (installedTitle != null)
		{
			doneLabel = "GO BACK";
			sideQuestRun = true;
			sideQuestInstalled = false;
		}
		string name = appName ?? Path.GetFileNameWithoutExtension(apkPath);
		string title = (downloading ? ("DOWNLOADING & INSTALLING " + Short(name, 20).ToUpperInvariant() + "...") : ((appName == null) ? "INSTALLING APK..." : ("INSTALLING " + Short(name, 26).ToUpperInvariant() + "...")));
		string sub = (downloading ? ("The terminal shows the download percent and time left.\nThen the app installs on " + targets.Count + ((targets.Count == 1) ? " headset." : " headsets.")) : ((appName == null) ? "Watch the terminal window. It shows every step.\nKeep the headset plugged in." : ("Installing on " + targets.Count + ((targets.Count == 1) ? " headset." : " headsets.") + "\nWatch the terminal window. It shows every step.")));
		ShowOverlay(title, sub);
		ring.Center = (downloading ? string.Empty : ("0/" + targets.Count));
		List<Row> status = targets.Select((Headset h) => new Row(rows.Width - SystemInformation.VerticalScrollBarWidth - P(6f))
		{
			Title = h.Name + "   " + h.Serial
		}).ToList();
		if (downloading)
		{
			foreach (Row row in status)
			{
				row.Set(0, "Waiting for the download...");
			}
		}
		rows.Controls.AddRange(status.ToArray());
		try
		{
			Directory.CreateDirectory(work);
			string path = Path.Combine(work, "install.bat");
			File.WriteAllText(path, Terminal.Script(targets, name, url), Encoding.ASCII);
			string fileName = Environment.GetEnvironmentVariable("ComSpec") ?? "cmd.exe";
			ProcessStartInfo processStartInfo = new ProcessStartInfo(fileName, Terminal.Command(path));
			processStartInfo.UseShellExecute = false;
			processStartInfo.WorkingDirectory = work;
			processStartInfo.EnvironmentVariables["ADB"] = Adb.Path;
			processStartInfo.EnvironmentVariables["APK"] = apkPath;
			processStartInfo.EnvironmentVariables["WORK"] = work;
			processStartInfo.EnvironmentVariables["URL"] = url ?? string.Empty;
			processStartInfo.EnvironmentVariables["CURL"] = Path.Combine(Environment.SystemDirectory, "curl.exe");
			terminal = Process.Start(processStartInfo);
		}
		catch (Exception ex)
		{
			Log.Write("ERROR Could not open the terminal: " + ex.Message);
			Finish("Could not open the terminal", ex.Message + "\nClick Diagnose at the top left.");
			return;
		}
		System.Windows.Forms.Timer watch = new System.Windows.Forms.Timer
		{
			Interval = 300
		};
		bool fileChecked = !downloading;
		watch.Tick += delegate
		{
			bool hasExited = terminal.HasExited;
			if (downloading && File.Exists(Path.Combine(work, "download.failed")))
			{
				watch.Stop();
				watch.Dispose();
				foreach (Row row in status)
				{
					if (row.Phase < 2)
					{
						row.Set(3, "The download did not finish.");
					}
				}
				if (installedTitle != null)
				{
					SideQuestReset();
				}
				Finish("DOWNLOAD FAILED", "The terminal shows what happened. Check the internet, then press Done and try again.");
				DeleteWorkWhenDone(work);
				return;
			}
			// The terminal waits after the download. Only this check lets it
			// touch a headset, so a web page named .apk never reaches pm install.
			if (downloading && !fileChecked && File.Exists(Path.Combine(work, "download.done")))
			{
				fileChecked = true;
				if (!IsApk(apkPath))
				{
					try
					{
						File.WriteAllText(Path.Combine(work, "stop.txt"), "stop");
					}
					catch (Exception)
					{
					}
					try
					{
						File.Delete(apkPath);
					}
					catch (Exception)
					{
					}
					foreach (Row row in status)
					{
						if (row.Phase < 2)
						{
							row.Set(3, "The download was not an app file.");
						}
					}
					watch.Stop();
					watch.Dispose();
					if (installedTitle != null)
					{
						SideQuestReset();
					}
					Finish("NO APK FILE", "The link did not return an app file. Use OPEN PAGE to open the app page.");
					DeleteWorkWhenDone(work);
					return;
				}
				try
				{
					File.WriteAllText(Path.Combine(work, "go.txt"), "go");
				}
				catch (Exception)
				{
				}
			}
			int num = 0;
			int num2 = 0;
			for (int i = 0; i < targets.Count; i++)
			{
				if (File.Exists(Path.Combine(work, i + ".done")))
				{
					string text = string.Empty;
					try
					{
						text = File.ReadAllText(Path.Combine(work, i + ".txt"));
					}
					catch (IOException)
					{
					}
					bool flag = text.Contains("Success");
					num++;
					if (flag)
					{
						num2++;
					}
					status[i].Set((!flag) ? 3 : 2, (!flag) ? ("FAILED: " + Adb.Explain(text)) : "Installed. Find it under Unknown Sources in the headset.");
				}
				else if (hasExited)
				{
					status[i].Set(3, (!cancelled) ? "Stopped: the terminal was closed before this finished." : "Cancelled.");
				}
				else if (File.Exists(Path.Combine(work, i + ".start")))
				{
					status[i].Set(1, "Copying and installing...");
				}
			}
			ring.Value = (double)num / (double)targets.Count;
			if (num > 0 || !downloading)
			{
				ring.Center = num + "/" + targets.Count;
			}
			if (num == targets.Count || hasExited)
			{
				watch.Stop();
				watch.Dispose();
				bool badFile = (downloading && !cancelled && num == targets.Count && !IsApk(apkPath));
				bool stopped = (hasExited && num < targets.Count && !cancelled);
				for (int j = 0; j < targets.Count; j++)
				{
					if (status[j].Phase == 3 && !cancelled)
					{
						Log.Write("ERROR " + targets[j].Name + ": " + status[j].Status);
					}
				}
				if (badFile)
				{
					try
					{
						File.Delete(apkPath);
					}
					catch (Exception)
					{
					}
					if (installedTitle != null)
					{
						SideQuestReset();
					}
					Finish("NO APK FILE", "The link did not return an app file. Use OPEN PAGE to open the app page.");
				}
				else
				{
					string title2 = (cancelled ? "CANCELLED" : (stopped ? "STOPPED" : ((num2 == 0) ? "INSTALL FAILED" : ((num2 != targets.Count) ? "INSTALLED ON SOME HEADSETS" : (installedTitle ?? "APP INSTALLED")))));
					string doneText = (stopped ? "The terminal closed before every headset finished. Press " + doneLabel + " and try again." : (num2 + " of " + targets.Count + ((targets.Count == 1) ? " headset" : " headsets") + " installed." + ((num2 == targets.Count) ? (" Press " + doneLabel + ".") : " Read the red rows.")));
					sideQuestInstalled = (!cancelled && !stopped && num2 == targets.Count && installedTitle != null);
					Finish(title2, doneText);
				}
				DeleteWorkWhenDone(work);
			}
		};
		watch.Start();
	}

	// A failed SideQuest download can be a changed or expired CDN link. Clear
	// the saved link so the next press reads the app detail again.
	private void SideQuestReset()
	{
		if (sideQuest == null)
		{
			return;
		}
		sideQuest.ApkUrl = string.Empty;
		if (installSideQuest != null)
		{
			installSideQuest.Text = "RETRY SIDEQUEST";
			installSideQuest.Invalidate();
		}
	}

	private void DeleteWorkWhenDone(string work)
	{
		try
		{
			Process process = terminal;
			if (process == null || process.HasExited)
			{
				Directory.Delete(work, recursive: true);
				return;
			}
			process.EnableRaisingEvents = true;
			process.Exited += delegate
			{
				try
				{
					Directory.Delete(work, recursive: true);
				}
				catch (Exception)
				{
				}
			};
		}
		catch (Exception)
		{
			try
			{
				Directory.Delete(work, recursive: true);
			}
			catch (Exception)
			{
			}
		}
	}

	private void DownloadAdb()
	{
		busy = true;
		cancelled = false;
		ShowOverlay("Downloading ADB...", "From dl.google.com (one time only)");
		string zip = Path.Combine(Adb.DataDir, "platform-tools.zip");
		WebClient wc = null;
		EventHandler stop = delegate
		{
			if (wc != null && busy)
			{
				wc.CancelAsync();
			}
		};
		try
		{
			Directory.CreateDirectory(Adb.DataDir);
			if (Adb.Path != null)
			{
				Adb.Run("kill-server", 10000);
			}
			ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
			wc = new WebClient();
			done.Click += stop;
			wc.DownloadProgressChanged += delegate(object s, DownloadProgressChangedEventArgs e)
			{
				Ui(delegate
				{
					ring.Value = (double)e.ProgressPercentage / 100.0;
					ring.Center = e.ProgressPercentage + "%";
				});
			};
			wc.DownloadFileCompleted += delegate(object s, AsyncCompletedEventArgs e)
			{
				Ui(delegate
				{
					done.Click -= stop;
					if (e.Cancelled)
					{
						Finish("CANCELLED", string.Empty);
					}
					else
					{
						try
						{
							if (e.Error != null)
							{
								throw e.Error;
							}
							string path = Path.Combine(Adb.DataDir, "platform-tools");
							if (Directory.Exists(path))
							{
								Directory.Delete(path, recursive: true);
							}
							ZipFile.ExtractToDirectory(zip, Adb.DataDir);
							File.Delete(zip);
							Adb.Path = Adb.Find();
							if (Adb.Path == null)
							{
								throw new Exception("adb.exe was not in the download.");
							}
							Finish("ADB is ready", "The app looks for headsets by itself.");
						}
						catch (Exception ex2)
						{
							Log.Write("ERROR ADB download failed: " + ex2.Message);
							Finish("Download failed", ex2.Message);
						}
						UpdateButtons();
					}
				});
			};
			wc.DownloadFileAsync(new Uri("https://dl.google.com/android/repository/platform-tools-latest-windows.zip"), zip);
		}
		catch (Exception ex)
		{
			Finish("Download failed", ex.Message);
		}
	}
}
