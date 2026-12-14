using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace QuestApk;

internal class Surface : Panel
{
	public Surface()
	{
		DoubleBuffered = true;
		SetStyle(ControlStyles.ResizeRedraw, value: true);
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
		base.OnPaint(e);
	}
}
