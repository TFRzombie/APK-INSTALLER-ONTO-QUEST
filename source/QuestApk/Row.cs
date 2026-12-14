using System.Drawing;
using System.Windows.Forms;

namespace QuestApk;

internal class Row : Surface
{
	public string Title;

	public string Status = "Waiting...";

	public int Phase;

	public Row(int width)
	{
		base.Size = new Size(width, Theme.P(64f));
		BackColor = Theme.Black;
		base.Margin = new Padding(0, 0, 0, Theme.P(8f));
	}

	public void Set(int phase, string status)
	{
		Phase = phase;
		Status = status;
		Invalidate();
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		base.OnPaint(e);
		Graphics graphics = e.Graphics;
		Color color = ((Phase == 2 || Phase == 1) ? Theme.Red : ((Phase != 3) ? Theme.Dim : Theme.White));
		Theme.Box(graphics, new RectangleF(1f, 1f, base.Width - 3, base.Height - 3), Theme.P(12f), Theme.Card, (Phase == 1 || Phase == 2) ? Theme.DeepRed : ((Phase != 3) ? Theme.Line : Theme.White));
		Theme.Text(graphics, (Phase == 2) ? "[+]" : ((Phase == 3) ? "[!]" : ((Phase != 1) ? "[ ]" : "[*]")), 9f, bold: true, color, new Rectangle(Theme.P(8f), Theme.P(20f), Theme.P(32f), Theme.P(22f)), TextFormatFlags.Default);
		Theme.Text(graphics, Title, 9.5f, bold: true, Theme.White, new Rectangle(Theme.P(40f), Theme.P(6f), base.Width - Theme.P(52f), Theme.P(20f)), TextFormatFlags.Default);
		Theme.Text(graphics, Status, 8.5f, bold: false, color, new Rectangle(Theme.P(40f), Theme.P(27f), base.Width - Theme.P(52f), Theme.P(34f)), TextFormatFlags.WordBreak);
	}
}
