using System;
using System.Drawing;
using System.Windows.Forms;

internal class TrainerForm : Form
{
	private OptionRow[] rows;

	private Label status;

	private Label note;

	private Panel moreHint;

	private Label moreHintText;

	private Label languageLabel;

	private Timer liveTimer;

	private ComboBox language;

	private bool busy;

	private float scale = 1f;

	private int pad;

	private int rowWidth;

	private bool layoutReady;

	private bool layingOut;

	public TrainerForm()
	{
		Text = "Payback Trainer";
		try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
		base.FormBorderStyle = FormBorderStyle.Sizable;
		base.MaximizeBox = true;
		base.MinimizeBox = true;
		AutoScroll = true;
		base.StartPosition = FormStartPosition.CenterScreen;
		DoubleBuffered = true;
		Font = new Font("Malgun Gothic", 10.5f);
		BackColor = Color.White;
		scale = ReadScale();
		pad = S(24);
		rowWidth = S(860);
		languageLabel = new Label
		{
			Left = pad,
			Top = pad,
			AutoSize = true,
			Font = new Font("Malgun Gothic", 12f, FontStyle.Bold)
		};
		language = new ComboBox
		{
			DropDownStyle = ComboBoxStyle.DropDownList,
			Font = new Font("Malgun Gothic", 12f),
			Width = S(280),
			Height = S(36)
		};
		language.Items.AddRange(Lang.Names);
		language.Width = S(320);
		language.SelectedIndex = Lang.Index;
		language.Left = pad + S(120);
		language.Top = pad - S(2);
		base.Controls.Add(languageLabel);
		base.Controls.Add(language);
		rows = new OptionRow[14];
		for (int i = 0; i < rows.Length; i++)
		{
			rows[i] = new OptionRow("", "", "", rowWidth, scale);
			base.Controls.Add(rows[i]);
		}
		status = new Label
		{
			Left = pad,
			Width = rowWidth,
			Height = S(72),
			Font = new Font("Malgun Gothic", 10.5f)
		};
		base.Controls.Add(status);
		note = new Label
		{
			Left = pad,
			Width = rowWidth,
			Height = S(56),
			Font = new Font("Malgun Gothic", 9.5f)
		};
		base.Controls.Add(note);
		moreHint = new Panel
		{
			Height = S(36),
			BackColor = Color.FromArgb(220, 220, 220),
			Visible = false,
			Cursor = Cursors.Hand
		};
		moreHintText = new Label
		{
			Dock = DockStyle.Fill,
			TextAlign = ContentAlignment.MiddleCenter,
			Font = new Font("Malgun Gothic", 10.5f),
			ForeColor = Color.FromArgb(50, 50, 50),
			BackColor = Color.FromArgb(220, 220, 220),
			Cursor = Cursors.Hand
		};
		moreHint.Controls.Add(moreHintText);
		moreHint.Click += ScrollMore;
		moreHintText.Click += ScrollMore;
		moreHint.Paint += DrawMoreHint;
		base.Controls.Add(moreHint);
		liveTimer = new Timer();
		liveTimer.Interval = 40;
		liveTimer.Tick += delegate
		{
			LiveAssist.Tick(base.Handle);
		};
		MinimumSize = new Size(S(520), S(420));
		Rectangle work = Screen.FromPoint(Cursor.Position).WorkingArea;
		int width = Math.Min(rowWidth + pad * 2, Math.Max(S(520), work.Width - S(80)));
		base.ClientSize = new Size(width, S(640));
		ApplyLanguage();
		int content = status.Bottom + pad;
		int height = Math.Min(content, Math.Max(S(420), work.Height - S(80)));
		base.ClientSize = new Size(width, height);
		LayoutContent();
		layoutReady = true;
		try
		{
			busy = true;
			Program.NormalizeDgVoodoo();
			Program.RepairWeaponKeys();
			Program.RefreshGrace();
			Program.RefreshView();
			if (Program.Patch11Installed())
			{
				Program.RefreshGameOptions();
			}
			rows[0].Checked = Program.Patch11Installed();
			rows[1].Checked = Program.MouseInstalled();
			rows[2].Checked = Program.ViolenceInstalled();
			rows[3].Checked = Program.FpsInstalled();
			rows[4].Checked = Program.CorpseInstalled();
			rows[5].Checked = Program.ResolutionInstalled();
			rows[6].Checked = Program.GraceInstalled();
			rows[7].Checked = Program.DgVoodooInstalled();
			rows[8].Checked = Program.ViewInstalled();
			rows[9].Checked = Program.FnKeysInstalled();
			rows[10].Checked = Program.WeaponKeysInstalled();
			rows[11].Checked = Program.CrosshairInstalled();
			rows[12].Checked = Program.JumpInstalled();
			rows[13].Checked = Program.TraceInstalled();
			RefreshLocks();
		}
		catch (Exception ex)
		{
			status.Text = Lang.Translate(ex.Message);
		}
		finally
		{
			busy = false;
		}
		for (int i = 0; i < rows.Length; i++)
		{
			int id = i;
			rows[i].CheckedChanged += delegate
			{
				Toggle(id);
			};
		}
		language.SelectedIndexChanged += delegate
		{
			if (busy) return;
			Lang.Set(Lang.CodeAt(language.SelectedIndex));
			ApplyLanguage();
			base.Focus();
		};
		language.MouseWheel += LanguageWheel;
	}

	private void ApplyLanguage()
	{
		languageLabel.Text = Lang.T("lang");
		language.Left = languageLabel.Right + S(16);
		language.Top = languageLabel.Top - S(2);
		rows[0].SetTexts(Lang.T("p11-title"), Lang.T("p11-summary"), Lang.T("p11-files"));
		rows[1].SetTexts(Lang.T("mouse-title"), Lang.T("mouse-summary"), Lang.T("mouse-files"));
		rows[2].SetTexts(Lang.T("violence-title"), Lang.T("violence-summary"), Lang.T("violence-files"));
		rows[3].SetTexts(Lang.T("fps-title"), Lang.T("fps-summary"), Lang.T("fps-files"));
		rows[4].SetTexts(Lang.T("corpse-title"), Lang.T("corpse-summary"), Lang.T("corpse-files"));
		rows[5].SetTexts(Lang.T("res-title"), Lang.T("res-summary"), Lang.T("res-files"));
		rows[6].SetTexts(Lang.T("grace-title"), Lang.T("grace-summary"), Lang.T("grace-files"));
		rows[7].SetTexts(Lang.T("dg-title"), Lang.T("dg-summary"), Lang.T("dg-files"));
		rows[8].SetTexts(Lang.T("view-title"), Lang.T("view-summary"), Lang.T("view-files"));
		rows[9].SetTexts(Lang.T("fn-title"), Lang.T("fn-summary"), Lang.T("fn-files"));
		rows[10].SetTexts(Lang.T("weap-title"), Lang.T("weap-summary"), Lang.T("weap-files"));
		rows[11].SetTexts(Lang.T("cross-title"), Lang.T("cross-summary"), Lang.T("jump-files"));
		rows[12].SetTexts(Lang.T("jump-title"), Lang.T("jump-summary"), Lang.T("jump-files"));
		rows[13].SetTexts(Lang.T("trace-title"), Lang.T("trace-summary"), Lang.T("trace-files"));
		RefreshLocks();
		status.Text = Lang.T("idle");
		note.Text = Lang.T("live-note");
		moreHintText.Text = Lang.T("more-below");
		LayoutContent();
	}

	protected override void OnLoad(EventArgs e)
	{
		base.OnLoad(e);
		// The native scrollbars now exist, but the first frame is still hidden.
		LayoutContent();
		Rectangle work = Screen.FromControl(this).WorkingArea;
		Location = new Point(work.Left + Math.Max(0, (work.Width - Width) / 2),
			work.Top + Math.Max(0, (work.Height - Height) / 2));
		liveTimer.Start();
	}

	protected override void OnFormClosed(FormClosedEventArgs e)
	{
		if (liveTimer != null)
		{
			liveTimer.Stop();
		}
		LiveAssist.Stop();
		base.OnFormClosed(e);
	}

	protected override void OnResize(EventArgs e)
	{
		base.OnResize(e);
		if (layoutReady)
		{
			LayoutContent();
		}
	}

	protected override Point ScrollToControl(Control activeControl)
	{
		return base.DisplayRectangle.Location;
	}

	protected override void OnScroll(ScrollEventArgs se)
	{
		base.OnScroll(se);
		PlaceMoreHint();
	}

	protected override void OnMouseWheel(MouseEventArgs e)
	{
		base.OnMouseWheel(e);
		PlaceMoreHint();
	}

	private void LanguageWheel(object sender, MouseEventArgs e)
	{
		if (language.DroppedDown)
		{
			return;
		}
		HandledMouseEventArgs handled = e as HandledMouseEventArgs;
		if (handled != null)
		{
			handled.Handled = true;
		}
		OnMouseWheel(e);
	}

	private void LayoutContent()
	{
		if (layingOut || rows == null || status == null || note == null || moreHint == null)
		{
			return;
		}
		layingOut = true;
		try
		{
			int scrollY = -base.AutoScrollPosition.Y;
			base.AutoScrollPosition = new Point(0, 0);
			LayoutOnce();
			LayoutOnce();
			if (scrollY > 0)
			{
				base.AutoScrollPosition = new Point(0, scrollY);
			}
			PlaceMoreHint();
		}
		finally
		{
			layingOut = false;
		}
	}

	private void LayoutOnce()
	{
		int width = Math.Max(S(240), base.ClientSize.Width - pad * 2);
		rowWidth = width;
		language.Left = languageLabel.Right + S(16);
		language.Top = languageLabel.Top - S(2);
		int comboWidth = Math.Max(S(160), Math.Min(S(320), base.ClientSize.Width - language.Left - pad));
		language.Width = comboWidth;
		int y = Math.Max(language.Bottom, languageLabel.Bottom) + S(16);
		note.Left = pad;
		note.Width = width;
		note.Top = y;
		FitNote();
		y = note.Bottom + S(16);
		for (int i = 0; i < rows.Length; i++)
		{
			rows[i].SetWidth(width);
			rows[i].Left = pad;
			rows[i].Top = y;
			y += rows[i].Height + S(12);
		}
		status.Left = pad;
		status.Width = width;
		status.Top = y + S(4);
		FitStatus();
		base.AutoScrollMinSize = new Size(0, status.Bottom + pad);
		if (IsHandleCreated) ShowScrollBar(base.Handle, 0, false);
		PlaceMoreHint();
	}

	private void PlaceMoreHint()
	{
		if (moreHint == null || status == null)
		{
			return;
		}
		int scrollY = -base.AutoScrollPosition.Y;
		int contentBottom = Math.Max(base.AutoScrollMinSize.Height, status.Bottom + scrollY + pad);
		bool moreBelow = contentBottom > scrollY + base.ClientSize.Height + S(2);
		moreHint.Visible = moreBelow;
		if (!moreBelow)
		{
			return;
		}
		moreHint.Height = S(36);
		moreHint.Left = 0;
		moreHint.Width = base.ClientSize.Width;
		moreHint.Top = base.ClientSize.Height - moreHint.Height;
		moreHint.BringToFront();
		if (base.AutoScrollMinSize.Height != contentBottom)
		{
			base.AutoScrollMinSize = new Size(0, contentBottom);
		}
	}

	private void DrawMoreHint(object sender, PaintEventArgs e)
	{
		using (Pen pen = new Pen(Color.FromArgb(170, 170, 170)))
		{
			e.Graphics.DrawLine(pen, 0, 0, moreHint.Width, 0);
		}
	}

	private void ScrollMore(object sender, EventArgs e)
	{
		int next = -base.AutoScrollPosition.Y + Math.Max(S(80), base.ClientSize.Height / 2);
		base.AutoScrollPosition = new Point(0, next);
		PlaceMoreHint();
	}

	[System.Runtime.InteropServices.DllImport("user32.dll")]
	private static extern bool ShowScrollBar(IntPtr hWnd, int wBar, bool bShow);

	private void FitStatus()
	{
		Size size = TextRenderer.MeasureText(status.Text, status.Font, new Size(status.Width, 0), TextFormatFlags.TextBoxControl | TextFormatFlags.WordBreak);
		status.Height = Math.Max(S(36), size.Height);
	}

	private void FitNote()
	{
		Size size = TextRenderer.MeasureText(note.Text, note.Font, new Size(note.Width, 0), TextFormatFlags.TextBoxControl | TextFormatFlags.WordBreak);
		note.Height = Math.Max(S(36), size.Height);
	}

	private static float ReadScale()
	{
		// CreateGraphics() here would create a window at the default 300x300 size.
		using (Graphics graphics = Graphics.FromHwnd(IntPtr.Zero))
		{
			return Math.Max(1f, graphics.DpiX / 96f);
		}
	}

	private int S(int value)
	{
		return (int)Math.Round((float)value * scale);
	}

	private static bool Installed(int id)
	{
		switch (id)
		{
		case 0:
			return Program.Patch11Installed();
		case 1:
			return Program.MouseInstalled();
		case 2:
			return Program.ViolenceInstalled();
		case 3:
			return Program.FpsInstalled();
		case 4:
			return Program.CorpseInstalled();
		case 5:
			return Program.ResolutionInstalled();
		case 6:
			return Program.GraceInstalled();
		case 7:
			return Program.DgVoodooInstalled();
		case 8:
			return Program.ViewInstalled();
		case 9:
			return Program.FnKeysInstalled();
		case 10:
			return Program.WeaponKeysInstalled();
		case 11:
			return Program.CrosshairInstalled();
		case 12:
			return Program.JumpInstalled();
		default:
			return Program.TraceInstalled();
		}
	}

	private void Toggle(int id)
	{
		if (busy)
		{
			return;
		}
		busy = true;
		OptionRow optionRow = rows[id];
		try
		{
			if (id != 0 && !Program.Patch11Installed())
			{
				throw new InvalidOperationException("먼저 1.1 패치를 적용해야 합니다.");
			}
			if (id == 0 && !optionRow.Checked)
			{
				throw new InvalidOperationException("1.1 패치는 되돌릴 수 없습니다.");
			}
			switch (id)
			{
			case 0:
				Program.Patch11(true);
				break;
			case 1:
				Program.PatchMouse(optionRow.Checked);
				break;
			case 2:
				Program.PatchViolence(optionRow.Checked);
				break;
			case 3:
				Program.PatchFps(optionRow.Checked);
				break;
			case 4:
				Program.PatchCorpse(optionRow.Checked);
				break;
			case 5:
				Program.PatchResolution(optionRow.Checked);
				break;
			case 6:
				Program.PatchGrace(optionRow.Checked);
				break;
			case 7:
				Program.PatchDgVoodoo(optionRow.Checked);
				break;
			case 8:
				Program.PatchView(optionRow.Checked);
				break;
			case 9:
				Program.PatchFnKeys(optionRow.Checked);
				break;
			case 10:
				Program.PatchWeaponKeys(optionRow.Checked);
				break;
			case 11:
				Program.PatchCrosshair(optionRow.Checked);
				break;
			case 12:
				Program.PatchJump(optionRow.Checked);
				break;
			default:
				Program.PatchTrace(optionRow.Checked);
				break;
			}
			status.Text = optionRow.Checked ? Lang.T("applied") : Lang.T("removed");
			RefreshLocks();
			FitStatus();
		}
		catch (Exception ex)
		{
			status.Text = Lang.Translate(ex.Message);
			try
			{
				optionRow.SetCheckedSilent(Installed(id));
			}
			catch
			{
			}
		}
		finally
		{
			busy = false;
		}
	}

	private void RefreshLocks()
	{
		if (rows == null)
		{
			return;
		}
		bool patched = false;
		try
		{
			patched = Program.Patch11Installed();
		}
		catch
		{
		}
		rows[0].SetInteractive(!patched);
		if (patched)
		{
			rows[0].SetCheckedSilent(true);
		}
		for (int i = 1; i < rows.Length; i++)
		{
			rows[i].SetInteractive(patched);
		}
	}
}
