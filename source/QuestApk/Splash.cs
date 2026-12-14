using System;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace QuestApk;

/// <summary>
/// Loading screen: a black window with the loading video centred on it, shown before the
/// installer window. The clip plays once, then the window closes and the app starts. A click,
/// a key press or the end of the clip closes it early. If the clip cannot play, the app starts
/// straight away, so the splash can never block the installer.
/// </summary>
internal static class Splash
{
	private const string Resource = "splash.mp4";

	private const string TempName = "quest-apk-installer-splash.mp4";

	private const double GuardSeconds = 20.0;

	private static Window window;

	private static bool closing;

	public static void Show()
	{
		string text = Extract();
		if (text == null)
		{
			return;
		}
		try
		{
			Play(text);
		}
		catch (Exception ex)
		{
			Log.Write("splash error: " + ex.Message);
		}
	}

	private static string Extract()
	{
		try
		{
			using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(Resource);
			if (stream == null)
			{
				Log.Write("splash: the video is not in the exe");
				return null;
			}
			string path = Path.Combine(Path.GetTempPath(), TempName);
			if (!File.Exists(path) || new FileInfo(path).Length != stream.Length)
			{
				using FileStream fileStream = File.Create(path);
				stream.CopyTo(fileStream);
			}
			return path;
		}
		catch (Exception ex)
		{
			Log.Write("splash extract error: " + ex.Message);
			return null;
		}
	}

	private static void Play(string path)
	{
		MediaElement video = new MediaElement
		{
			LoadedBehavior = MediaState.Manual,
			UnloadedBehavior = MediaState.Manual,
			Stretch = Stretch.Uniform,
			Volume = 0.7,
			IsMuted = false,
			ScrubbingEnabled = false
		};
		video.MediaEnded += delegate
		{
			Close();
		};
		video.MediaFailed += delegate(object s, ExceptionRoutedEventArgs e)
		{
			Log.Write("splash: the video did not play: " + e.ErrorException.Message);
			Close();
		};
		video.MediaOpened += delegate
		{
			Log.Write("splash: video opened " + video.NaturalVideoWidth + "x" + video.NaturalVideoHeight);
			video.Play();
		};

		Grid root = new Grid
		{
			Background = Brushes.Black
		};
		root.Children.Add(video);

		window = new Window
		{
			Title = "Quest APK Installer",
			WindowStyle = WindowStyle.None,
			ResizeMode = ResizeMode.NoResize,
			WindowState = WindowState.Maximized,
			WindowStartupLocation = WindowStartupLocation.CenterScreen,
			ShowInTaskbar = false,
			Topmost = true,
			Background = Brushes.Black,
			Content = root,
			Cursor = Cursors.Arrow
		};
		window.MouseLeftButtonDown += delegate
		{
			Close();
		};
		window.KeyDown += delegate
		{
			Close();
		};

		window.Loaded += delegate
		{
			// Start here as well as on MediaOpened: an element that is not on screen yet can
			// hold the clip back, which leaves a black silence with no error.
			video.Source = new Uri(path);
			video.Play();
		};

		DispatcherTimer timer = new DispatcherTimer
		{
			Interval = TimeSpan.FromSeconds(GuardSeconds)
		};
		timer.Tick += delegate
		{
			timer.Stop();
			Log.Write("splash: guard timer, frames=" + video.NaturalVideoWidth);
			Close();
		};
		timer.Start();

		// If no frame has arrived after a few seconds, show the installer instead of a black screen.
		DispatcherTimer stall = new DispatcherTimer
		{
			Interval = TimeSpan.FromSeconds(4.0)
		};
		stall.Tick += delegate
		{
			stall.Stop();
			if (video.NaturalVideoWidth < 1)
			{
				Log.Write("splash: no frames after 4 s, skipping the loading video");
				Close();
			}
		};
		stall.Start();

		window.ShowDialog();
		stall.Stop();
		Log.Write("splash: closed, frames=" + video.NaturalVideoWidth);
		timer.Stop();
		try
		{
			video.Stop();
			video.Close();
		}
		catch (Exception)
		{
		}
		window = null;
	}

	private static void Close()
	{
		if (closing)
		{
			return;
		}
		closing = true;
		try
		{
			window?.Close();
		}
		catch (Exception)
		{
		}
		closing = false;
	}
}
