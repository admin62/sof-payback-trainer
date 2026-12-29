using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

internal class OptionRow : Panel
{
	private readonly int boxSize;

	private readonly int textLeft;

	private readonly Label title;

	private readonly Label summary;

	private readonly Label files;

	private readonly float scale;

	private readonly int pad;

	private bool isChecked;

	private bool mute;

	private bool interactive = true;

	public bool Checked
	{
		get
		{
			return isChecked;
		}
		set
		{
			if (isChecked != value)
			{
				isChecked = value;
				Invalidate();
				if (!mute && this.CheckedChanged != null)
				{
					this.CheckedChanged(this, EventArgs.Empty);
				}
			}
		}
	}

	public event EventHandler CheckedChanged;

	public OptionRow(string titleText, string summaryText, string fileText, int width, float scale)
	{
		this.scale = scale;
		boxSize = ScaleValue(22, scale);
		textLeft = ScaleValue(40, scale);
		pad = ScaleValue(6, scale);
		base.Width = width;
		BackColor = Color.White;
		Cursor = Cursors.Hand;
		title = MakeLabel(titleText, new Font("Malgun Gothic", 13f, FontStyle.Bold), Color.Black, textLeft, pad, width - textLeft - pad);
		summary = MakeLabel(summaryText, new Font("Malgun Gothic", 10.5f), Color.FromArgb(40, 40, 40), textLeft, title.Bottom + ScaleValue(3, scale), width - textLeft - pad);
		files = MakeLabel(fileText, new Font("Malgun Gothic", 9.5f), Color.FromArgb(70, 70, 70), textLeft, summary.Bottom + ScaleValue(3, scale), width - textLeft - pad);
		base.Height = files.Bottom + pad;
		base.Controls.Add(title);
		base.Controls.Add(summary);
		base.Controls.Add(files);
		base.Click += ToggleClick;
		title.Click += ToggleClick;
		summary.Click += ToggleClick;
		files.Click += ToggleClick;
		base.Paint += DrawBox;
	}

	public void SetTexts(string titleText, string summaryText, string fileText)
	{
		title.Text = titleText;
		summary.Text = summaryText;
		files.Text = fileText;
		Reflow();
	}

	public void SetWidth(int width)
	{
		base.Width = Math.Max(width, textLeft + pad + ScaleValue(80, scale));
		Reflow();
	}

	private void Reflow()
	{
		int width = base.Width - textLeft - pad;
		title.Width = width;
		summary.Width = width;
		files.Width = width;
		Fit(title, width);
		summary.Top = title.Bottom + ScaleValue(3, scale);
		Fit(summary, width);
		files.Top = summary.Bottom + ScaleValue(3, scale);
		Fit(files, width);
		base.Height = files.Bottom + pad;
	}

	private static void Fit(Label label, int width)
	{
		Size size = TextRenderer.MeasureText(label.Text, label.Font, new Size(width, 0), TextFormatFlags.TextBoxControl | TextFormatFlags.WordBreak);
		label.Height = Math.Max(label.Font.Height, size.Height);
	}

	public void SetCheckedSilent(bool value)
	{
		mute = true;
		Checked = value;
		mute = false;
		Invalidate();
	}

	public void SetInteractive(bool value)
	{
		interactive = value;
		Cursor = value ? Cursors.Hand : Cursors.Default;
		Color text = value ? Color.Black : Color.FromArgb(140, 140, 140);
		title.ForeColor = text;
		summary.ForeColor = value ? Color.FromArgb(40, 40, 40) : Color.FromArgb(150, 150, 150);
		files.ForeColor = value ? Color.FromArgb(70, 70, 70) : Color.FromArgb(160, 160, 160);
		Invalidate();
	}

	private static int ScaleValue(int value, float scale)
	{
		return (int)Math.Round((float)value * scale);
	}

	private static Label MakeLabel(string text, Font font, Color color, int left, int top, int width)
	{
		Label label = new Label();
		label.Left = left;
		label.Top = top;
		label.Width = width;
		label.Font = font;
		label.ForeColor = color;
		label.BackColor = Color.White;
		label.Text = text;
		label.AutoSize = false;
		Label label2 = label;
		Size size = TextRenderer.MeasureText(text, font, new Size(width, 0), TextFormatFlags.TextBoxControl | TextFormatFlags.WordBreak);
		label2.Height = Math.Max(font.Height, size.Height);
		return label2;
	}

	private void ToggleClick(object sender, EventArgs e)
	{
		if (!interactive)
		{
			return;
		}
		Checked = !Checked;
	}

	private void DrawBox(object sender, PaintEventArgs e)
	{
		int num = ScaleValue(8, (float)boxSize / 22f);
		Rectangle rect = new Rectangle(ScaleValue(4, (float)boxSize / 22f), num, boxSize, boxSize);
		e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
		Color border = interactive ? Color.FromArgb(50, 50, 50) : Color.FromArgb(170, 170, 170);
		Color fill = !interactive ? Color.FromArgb(230, 230, 230) : (isChecked ? Color.FromArgb(30, 110, 200) : Color.White);
		using (Pen pen = new Pen(border, Math.Max(2f, (float)boxSize / 14f)))
		{
			using (SolidBrush brush = new SolidBrush(fill))
			{
				e.Graphics.FillRectangle(brush, rect);
				e.Graphics.DrawRectangle(pen, rect);
			}
		}
		if (!isChecked)
		{
			return;
		}
		using (Pen pen2 = new Pen(interactive ? Color.White : Color.FromArgb(90, 90, 90), Math.Max(3f, (float)boxSize / 8f)))
		{
			pen2.StartCap = LineCap.Round;
			pen2.EndCap = LineCap.Round;
			e.Graphics.DrawLines(pen2, new Point[3]
			{
				new Point(rect.Left + boxSize / 5, rect.Top + boxSize / 2),
				new Point(rect.Left + boxSize * 2 / 5, rect.Bottom - boxSize / 4),
				new Point(rect.Right - boxSize / 5, rect.Top + boxSize / 4)
			});
		}
	}
}
