using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace QuestApk;

internal static class Program
{
	[DllImport("user32.dll")]
	private static extern bool SetProcessDPIAware();

	[STAThread]
	private static void Main(string[] args)
	{
		if (args != null)
		{
			foreach (string text in args)
			{
				if (text.Equals("--selftest", StringComparison.OrdinalIgnoreCase))
				{
					Environment.ExitCode = SelfTest.Run();
					return;
				}
				if (text.Equals("--compatcheck", StringComparison.OrdinalIgnoreCase))
				{
					Environment.ExitCode = SelfTest.Live();
					return;
				}
				if (text.Equals("--check", StringComparison.OrdinalIgnoreCase))
				{
					Environment.ExitCode = SelfTest.Device();
					return;
				}
				if (text.Equals("--sidequestcheck", StringComparison.OrdinalIgnoreCase))
				{
					Environment.ExitCode = SelfTest.SideQuestLive();
					return;
				}
			}
		}
		try
		{
			SetProcessDPIAware();
		}
		catch (Exception)
		{
		}
		Application.EnableVisualStyles();
		Application.SetCompatibleTextRenderingDefault(defaultValue: false);
		Application.ThreadException += delegate(object s, ThreadExceptionEventArgs e)
		{
			Log.Write("ERROR crash: " + e.Exception);
			MessageBox.Show("Something went wrong:\n" + e.Exception.Message + "\n\nClick Diagnose at the top left to check the app.", "Quest APK Installer");
		};
		AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs e)
		{
			Log.Write("ERROR crash: " + e.ExceptionObject);
		};
		// The loading video plays before the installer window. It closes itself when the clip
		// ends or when the user clicks, so this call always returns.
		Splash.Show();
		MainForm mainForm = new MainForm();
		mainForm.Shown += delegate
		{
			// The splash held the foreground, so Windows can leave the installer window behind
			// another app. Hold it on top just long enough for the user to see it, then let
			// Windows treat it as a normal window again.
			mainForm.Activate();
			mainForm.BringToFront();
			mainForm.TopMost = true;
			System.Windows.Forms.Timer release = new System.Windows.Forms.Timer
			{
				Interval = 1200
			};
			release.Tick += delegate
			{
				release.Stop();
				release.Dispose();
				mainForm.TopMost = false;
			};
			release.Start();
		};
		Application.Run(mainForm);
	}
}
