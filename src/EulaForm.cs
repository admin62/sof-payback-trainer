using System;
using System.Drawing;
using System.Windows.Forms;

internal class EulaForm : Form
{
	public EulaForm()
	{
		Text = Lang.T("eula-title");
		try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
		FormBorderStyle = FormBorderStyle.FixedDialog;
		MaximizeBox = false;
		MinimizeBox = false;
		StartPosition = FormStartPosition.CenterScreen;
		Font = new Font("Malgun Gothic", 10.5f);
		BackColor = Color.White;
		ClientSize = new Size(680, 480);
		TextBox body = new TextBox();
		body.Multiline = true;
		body.ReadOnly = true;
		body.WordWrap = true;
		body.ScrollBars = ScrollBars.Vertical;
		body.BorderStyle = BorderStyle.FixedSingle;
		body.Font = Font;
		body.BackColor = Color.White;
		body.HideSelection = true;
		body.TabStop = false;
		body.Text = Lang.T("eula-body");
		body.Left = 24;
		body.Top = 24;
		body.Width = ClientSize.Width - 48;
		body.Height = 360;
		Button accept = new Button();
		accept.Text = Lang.T("eula-accept");
		accept.DialogResult = DialogResult.OK;
		accept.Width = 150;
		accept.Height = 36;
		Button decline = new Button();
		decline.Text = Lang.T("eula-decline");
		decline.DialogResult = DialogResult.Cancel;
		decline.Width = 150;
		decline.Height = 36;
		accept.Top = ClientSize.Height - 24 - accept.Height;
		decline.Top = accept.Top;
		accept.Left = ClientSize.Width - 24 - accept.Width;
		decline.Left = accept.Left - 12 - decline.Width;
		AcceptButton = accept;
		CancelButton = decline;
		Controls.Add(body);
		Controls.Add(decline);
		Controls.Add(accept);
		Shown += delegate
		{
			body.SelectionStart = 0;
			body.SelectionLength = 0;
			accept.Focus();
		};
	}
}
