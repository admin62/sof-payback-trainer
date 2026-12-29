using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Windows.Forms;

internal partial class Program
{
	private class CaveAsm
	{
		public int At;

		private List<byte> raw = new List<byte>();

		private List<int> fixAt = new List<int>();

		private List<string> fixLabel = new List<string>();

		private List<bool> fixShort = new List<bool>();

		private Dictionary<string, int> labels = new Dictionary<string, int>();

		public void Mark(string name)
		{
			labels[name] = raw.Count;
		}

		public void Bytes(params byte[] b)
		{
			raw.AddRange(b);
		}

		public void CmpMenu()
		{
			Bytes(128, 61);
			raw.AddRange(BitConverter.GetBytes(272409945));
			byte[] b = new byte[1];
			Bytes(b);
		}

		public void J8(byte op, string label)
		{
			fixAt.Add(raw.Count);
			fixLabel.Add(label);
			fixShort.Add(true);
			raw.Add(op);
			raw.Add(0);
		}

		public void J(int target)
		{
			int num = At + raw.Count + 5;
			raw.Add(233);
			raw.AddRange(BitConverter.GetBytes(target - num));
		}

		public byte[] Build()
		{
			byte[] array = raw.ToArray();
			for (int i = 0; i < fixAt.Count; i++)
			{
				int num = fixAt[i];
				int num2 = labels[fixLabel[i]];
				int num3 = num2 - (num + 2);
				if (num3 < -128 || num3 > 127)
				{
					throw new InvalidDataException("짧은 점프가 너무 멉니다.");
				}
				array[num + 1] = (byte)num3;
			}
			return array;
		}
	}

	private class ReadSite
	{
		public int At;

		public int Len;

		public int Skip;

		public int Fall;

		public int CaveAt;

		public byte[] Orig;

		public byte[] Legacy;

		public byte[] Hook;

		public byte[] Cave;

		public string Kind;
	}

	private class GoreSite
	{
		public int At;

		public int Len;

		public int CaveAt;

		public byte[] Orig;

		public byte[] Hook;

		public byte[] Cave;
	}

	private sealed class GraceCode
	{
		public readonly List<byte> Bytes = new List<byte>();

		private readonly int rva;

		public int Here
		{
			get
			{
				return rva + Bytes.Count;
			}
		}

		public GraceCode(int rva)
		{
			this.rva = rva;
		}

		public void B(params byte[] add)
		{
			Bytes.AddRange(add);
		}

		public void D(uint v)
		{
			Bytes.AddRange(BitConverter.GetBytes(v));
		}

		public int Call()
		{
			Bytes.Add(232);
			int count = Bytes.Count;
			Bytes.AddRange(new byte[4]);
			return count;
		}

		public int Jmp()
		{
			Bytes.Add(233);
			int count = Bytes.Count;
			Bytes.AddRange(new byte[4]);
			return count;
		}

		public int Jcc(byte cc)
		{
			Bytes.Add(15);
			Bytes.Add(cc);
			int count = Bytes.Count;
			Bytes.AddRange(new byte[4]);
			return count;
		}

		public void Fix(int at, int target)
		{
			int value = target - (rva + at + 4);
			byte[] bytes = BitConverter.GetBytes(value);
			Bytes[at] = bytes[0];
			Bytes[at + 1] = bytes[1];
			Bytes[at + 2] = bytes[2];
			Bytes[at + 3] = bytes[3];
		}

		public void JmpAbs(int target)
		{
			Bytes.Add(233);
			int count = Bytes.Count;
			Bytes.AddRange(new byte[4]);
			Fix(count, target);
		}

		public void ClearGrace()
		{
			B(199, 5);
			D(275655936u);
			D(0u);
			B(199, 5);
			D(275655940u);
			D(0u);
		}

		public void SetState(int state, int value)
		{
			B(104);
			D((uint)value);
			// push imm8 sign-extends values such as D3DRS_LIGHTING (137).
			B(104);
			D((uint)state);
			B(83);
			B(139, 3, 255, 144, 228, 0, 0, 0);
		}

		public void SetStage(byte stage, byte state, byte value)
		{
			B(0x6A, value, 0x6A, state, 0x6A, stage, 0x53);
			B(0x8B, 3, 0xFF, 0x90, 0x0C, 1, 0, 0);
		}

		// ECX points at the inner ellipse and its offset to the screen edge.
		// ESI holds two adjacent interpolation factors and their opacity weights.
		// Emit XYZRHW + diffuse ARGB, using identical math on each shared edge.
		public void VignetteVertex(byte ring, byte vertex)
		{
			for (int axis = 0; axis < 2; axis++)
			{
				B(0xD9, 0x41, (byte)(8 + axis * 4));           // edge - inner
				B(0xD8, 0x4E, ring);                           // fraction to edge
				B(0xD8, 0x41, (byte)(axis * 4));               // inner
				B(0xD8, 0x4D, (byte)(204 - axis * 4));         // half extent
				B(0xD8, 0x45, (byte)(196 - axis * 4));         // screen center
				B(0xD9, 0x5F, (byte)(vertex + axis * 4));
			}
			B(0xC7, 0x47, (byte)(vertex + 8)); D(0);
			B(0xC7, 0x47, (byte)(vertex + 12)); D(0x3F800000);
			B(0x8B, 0x45, 0xEC, 0x0F, 0xAF, 0x46, (byte)(ring + 4));
			B(0x05); D(128);
			B(0xC1, 0xE8, 8, 0xC1, 0xE0, 24, 0x0D); D(0x00FFFFFF);
			B(0x89, 0x47, (byte)(vertex + 16));
		}
	}

	private const string Game = "C:\\Program Files (x86)\\Activision Value\\Soldier of Fortune Payback";

	private const int Cave = 1467682;

	private const int OffDiv = 1467346;

	private const int OffFloor = 1467360;

	private const float Floor = 0.05f;

	private const string Marker = "<!-- payback-trainer -->";

	private const string ResolutionMarker = "<!-- payback-resolution -->";

	private const string DgVoodooMarker = "; payback-trainer-dgvoodoo";

	private const string DgVoodooHash = "3E536F76B998388D5BDFC977B7FB7182BD8B8FA788BAF52931986E18EA8402A8";

	private const int FpsEntry = 836144;

	private const int FpsResume = 836154;

	private const int FpsCave = 2928026;

	private const int FpsVSize = 2924544;

	private const int FpsVSizeOrig = 2923930;

	private const int OldEntry = 824352;

	private const string LimbMarker = "limb hits sever on the first bullet";

	private const string WeaponOn = "\t//file = \"models\\weapons\\kel_tec_rfb\\kel_tec_rfb.def\"; // handheld M2 stalls the map load";

	private const string WeaponOff = "\tfile = \"models\\weapons\\kel_tec_rfb\\kel_tec_rfb.def\"; // browning_m2_handheld using rfb's filenames";

	private const int GateCave = 2928080;

	private const int ViolenceVa = 272409945;

	private const string GoreMarker = "payback-trainer gore";

	private const int ContentVa = 275641272;

	private const int GoreCave = 2928080;

	private const int LimbJoin = 1450483;

	private const int LimbCaveRva = 7446528;

	private const int DoorSuspend = 1434199;

	private const int GraceRva = 7450624;

	private const int ViewRva = 7454720;

	private const int ViewImage = 7458816;

	private const int GracePresentAt = 1262462;

	private const int GracePresentResume = 1262472;

	private const int GraceHurtAt = 1297344;

	private const int GraceHurtResume = 1297354;

	private const uint GraceWorld = 275568328u;

	private const uint GraceGui = 275641328u;

	private const uint GraceLastPlayer = 275655936u;

	private const uint GraceStartTick = 275655940u;

	private const uint GraceGodAlpha = 275655944u;

	private const uint GraceGodFlag = 275655948u;

	private const uint GraceTimeIat = 271365044u;

	private static readonly byte[] OrigDiv = new byte[6] { 221, 5, 208, 210, 44, 16 };

	private static readonly byte[] OrigFloor = new byte[6] { 221, 5, 120, 210, 44, 16 };

	private static readonly byte[] NewDiv = new byte[6] { 217, 5, 38, 101, 22, 16 };

	private static readonly byte[] NewFloor = new byte[6] { 217, 5, 34, 101, 22, 16 };

	private static string[] _copies;

	private static readonly byte[] FpsOrig = new byte[10] { 81, 86, 139, 241, 141, 142, 216, 0, 0, 0 };

	private static readonly byte[] OldOrig = new byte[8] { 81, 86, 139, 241, 131, 126, 20, 0 };

	private static readonly int[] GateSite = new int[4] { 1306848, 1306865, 1307787, 1308491 };

	private static readonly int[] GateEnd = new int[4] { 1307732, 1307732, 1308435, 1309204 };

	private static readonly int[] VetoSite = new int[2] { 788450, 789131 };

	private static readonly byte[] VetoOrig = new byte[4] { 116, 10, 116, 17 };

	private static readonly byte[] VetoOn = new byte[4] { 235, 6, 235, 6 };

	private static readonly byte[] LimbJoinOrig = new byte[5] { 128, 124, 36, 31, 0 };

	private static readonly byte[] SusCall = new byte[6] { 255, 21, 120, 180, 44, 16 };

	private static readonly byte[] HidCall = new byte[6] { 255, 21, 156, 181, 44, 16 };

	private static readonly byte[] FlagOff = new byte[7] { 199, 70, 116, 255, 255, 255, 255 };

	private static readonly byte[] FlagOffEbp = new byte[7] { 199, 69, 116, 255, 255, 255, 255 };

	private static readonly int[] CorpseOff = new int[12]
	{
		1441502, 1441514, 1441530, 1441782, 1441794, 1441810, 1443475, 1443487, 1443504, 1445113,
		1445125, 1445141
	};

	private static readonly byte[][] CorpseOrig = new byte[12][]
	{
		SusCall, HidCall, FlagOff, SusCall, HidCall, FlagOff, SusCall, HidCall, FlagOffEbp, SusCall,
		HidCall, FlagOff
	};

	private static readonly byte[] GracePresentOrig = new byte[10] { 80, 255, 210, 131, 134, 84, 2, 0, 0, 1 };

	private static readonly byte[] GraceHurtOrig = new byte[10] { 86, 139, 241, 128, 190, 250, 0, 0, 0, 0 };

	private static int gracePresentEntry;

	private static int graceHurtEntry;

	private static readonly string[] GorePack = new string[11]
	{
		"Propsets\\body.def", "Propsets\\Decals\\ex_blood_0.dds", "Propsets\\Decals\\ex_blood_1.dds", "Propsets\\Decals\\ex_blood_2.dds", "Propsets\\Decals\\hit_blood1.dds", "Propsets\\Particles\\blood_1.dds", "Propsets\\Particles\\body\\blood_01.ptd", "Propsets\\Particles\\body\\blood_02.ptd", "Propsets\\Particles\\body\\blood_03.ptd", "Propsets\\Particles\\body\\blood_back_01.ptd",
		"Propsets\\Particles\\body\\_EMIT_blood.ptd"
	};

	private static readonly string[] LimbPack = new string[9] { "Models\\Actors\\body_normal\\body_normal_gibs.def", "Scripts\\bullets_categories.def", "Scripts\\bullets_categories\\bc_aggressive.def", "Scripts\\bullets_categories\\bc_cahira.def", "Scripts\\bullets_categories\\bc_ethan.def", "Scripts\\bullets_categories\\bc_mace.def", "Scripts\\bullets_categories\\bc_miller.def", "Scripts\\bullets_categories\\bc_min.def", "Scripts\\bullets_categories\\bc_rpg.def" };

	private static float Divisor
	{
		get
		{
			return 6.8965516f;
		}
	}

	private static float PreviousDivisor
	{
		get
		{
			return 5.4054055f;
		}
	}

	private static string DllPath
	{
		get
		{
			return Path.Combine("C:\\Program Files (x86)\\Activision Value\\Soldier of Fortune Payback", "CloakNTEngine.dll");
		}
	}

	private static string GuiPath
	{
		get
		{
			return Path.Combine("C:\\Program Files (x86)\\Activision Value\\Soldier of Fortune Payback", "Data\\gui.fs");
		}
	}

	private static string OptionsPath
	{
		get
		{
			return Path.Combine("C:\\Program Files (x86)\\Activision Value\\Soldier of Fortune Payback", "Gui2\\options.xml");
		}
	}

	private static string GraphicsPath
	{
		get
		{
			return Path.Combine("C:\\Program Files (x86)\\Activision Value\\Soldier of Fortune Payback", "Gui2\\graphics.xml");
		}
	}

	private static string TrainerDir
	{
		get
		{
			return Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
		}
	}

	private static string WeaponsPath
	{
		get
		{
			return Path.Combine("C:\\Program Files (x86)\\Activision Value\\Soldier of Fortune Payback", "Models\\weapons\\weapons.def");
		}
	}

	[STAThread]
	private static void Main(string[] args)
	{
		Lang.Load();
		if (args.Length > 0 && args[0] == "--selftest")
		{
			try
			{
				SelfTest();
			}
			catch (Exception ex)
			{
				Console.WriteLine(ex.GetType().FullName);
				Console.WriteLine(ex.Message);
				Console.WriteLine(ex.StackTrace);
				Environment.Exit(1);
			}
			return;
		}
		if (args.Length > 0 && args[0] == "--apply-mouse")
		{
			try
			{
				PatchMouse(true);
				File.WriteAllText(Path.Combine(TrainerDir, "apply-mouse.log"), MouseInstalled() ? "ok" : "not-on");
				return;
			}
			catch (Exception ex)
			{
				File.WriteAllText(Path.Combine(TrainerDir, "apply-mouse.log"), ex.ToString());
				return;
			}
		}
		if (args.Length > 0 && args[0] == "--apply-grace")
		{
			try
			{
				PatchGrace(true);
				File.WriteAllText(Path.Combine(TrainerDir, "apply-grace.log"), GraceInstalled() ? "ok" : "not-on");
				return;
			}
			catch (Exception ex)
			{
				File.WriteAllText(Path.Combine(TrainerDir, "apply-grace.log"), ex.ToString());
				return;
			}
		}
		if (args.Length > 0 && args[0] == "--fix-hit")
		{
			try
			{
				RestoreHitEntries();
				File.WriteAllText(Path.Combine(TrainerDir, "fix-hit.log"), "ok");
				return;
			}
			catch (Exception ex)
			{
				File.WriteAllText(Path.Combine(TrainerDir, "fix-hit.log"), ex.ToString());
				return;
			}
		}
		if (args.Length > 0 && args[0] == "--apply-violence")
		{
			try
			{
				PatchViolence(true);
				File.WriteAllText(Path.Combine(TrainerDir, "apply-violence.log"), ViolenceInstalled() ? "ok" : "not-on");
				return;
			}
			catch (Exception ex)
			{
				File.WriteAllText(Path.Combine(TrainerDir, "apply-violence.log"), ex.ToString());
				return;
			}
		}
		if (args.Length > 0 && args[0] == "--apply-violence")
		{
			try
			{
				PatchViolence(true);
				File.WriteAllText(Path.Combine(TrainerDir, "apply-violence.log"), ViolenceInstalled() ? "ok" : "not-on");
				return;
			}
			catch (Exception ex)
			{
				File.WriteAllText(Path.Combine(TrainerDir, "apply-violence.log"), ex.ToString());
				return;
			}
		}
		if (args.Length > 0 && args[0] == "--apply-limb")
		{
			try
			{
				PatchLimb(true);
				File.WriteAllText(Path.Combine(TrainerDir, "apply-limb.log"), LimbInstalled() ? "ok" : "not-on");
				return;
			}
			catch (Exception ex)
			{
				File.WriteAllText(Path.Combine(TrainerDir, "apply-limb.log"), ex.ToString());
				return;
			}
		}
		if (!IsAdmin())
		{
			try
			{
				ProcessStartInfo processStartInfo = new ProcessStartInfo(Application.ExecutablePath);
				processStartInfo.Verb = "runas";
				processStartInfo.UseShellExecute = true;
				processStartInfo.Arguments = string.Join(" ", args);
				Process.Start(processStartInfo);
				return;
			}
			catch (Exception ex)
			{
				MessageBox.Show(Lang.Translate(ex.Message));
				return;
			}
		}
		if (args.Length > 0 && args[0] == "--apply-fps")
		{
			try
			{
				PatchFps(true);
				MessageBox.Show(Lang.T("fps-done"));
				return;
			}
			catch (Exception ex)
			{
				MessageBox.Show(Lang.Translate(ex.Message));
				return;
			}
		}
		Application.EnableVisualStyles();
		Application.SetCompatibleTextRenderingDefault(false);
		using (EulaForm eula = new EulaForm())
		{
			if (eula.ShowDialog() != DialogResult.OK) return;
		}
		Application.Run(new TrainerForm());
	}

	private static bool IsAdmin()
	{
		WindowsPrincipal windowsPrincipal = new WindowsPrincipal(WindowsIdentity.GetCurrent());
		return windowsPrincipal.IsInRole(WindowsBuiltInRole.Administrator);
	}

	private static bool Same(byte[] file, int offset, byte[] expect)
	{
		for (int i = 0; i < expect.Length; i++)
		{
			if (file[offset + i] != expect[i])
			{
				return false;
			}
		}
		return true;
	}

	public static bool MouseInstalled()
	{
		byte[] file = File.ReadAllBytes(DllPath);
		return Same(file, 1467346, NewDiv) && Same(file, 1467360, NewFloor);
	}

	public static void PatchMouse(bool enable)
	{
		string dllPath = DllPath;
		if (!File.Exists(dllPath))
		{
			throw new IOException("엔진 DLL이 없습니다.");
		}
		BackupDll();
		using (FileStream fileStream = new FileStream(dllPath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
		{
			byte[] array = new byte[6];
			byte[] array2 = new byte[6];
			fileStream.Position = 1467346L;
			fileStream.Read(array, 0, 6);
			fileStream.Position = 1467360L;
			fileStream.Read(array2, 0, 6);
			bool flag = Same(array, 0, OrigDiv) || Same(array, 0, NewDiv);
			bool flag2 = Same(array2, 0, OrigFloor) || Same(array2, 0, NewFloor);
			if (!flag || !flag2)
			{
				throw new InvalidDataException("마우스 코드가 예상과 다릅니다. 패치를 중단했습니다.");
			}
			if (enable)
			{
				fileStream.Position = 1467682L;
				byte[] array3 = new byte[8];
				fileStream.Read(array3, 0, 8);
				byte[] array4 = new byte[8];
				Buffer.BlockCopy(BitConverter.GetBytes(0.05f), 0, array4, 0, 4);
				Buffer.BlockCopy(BitConverter.GetBytes(Divisor), 0, array4, 4, 4);
				bool flag3 = true;
				bool flag4 = true;
				for (int i = 0; i < 8; i++)
				{
					if (array3[i] != 204)
					{
						flag3 = false;
					}
					if (array3[i] != array4[i])
					{
						flag4 = false;
					}
				}
				bool flag5 = Math.Abs(BitConverter.ToSingle(array3, 0) - 0.05f) < 0.0001f && Math.Abs(BitConverter.ToSingle(array3, 4) - PreviousDivisor) < 0.0001f;
				if (!flag3 && !flag4 && !flag5)
				{
					throw new InvalidDataException("빈 코드 공간이 아닙니다.");
				}
				fileStream.Position = 1467682L;
				fileStream.Write(array4, 0, 8);
				fileStream.Position = 1467346L;
				fileStream.Write(NewDiv, 0, 6);
				fileStream.Position = 1467360L;
				fileStream.Write(NewFloor, 0, 6);
			}
			else
			{
				fileStream.Position = 1467346L;
				fileStream.Write(OrigDiv, 0, 6);
				fileStream.Position = 1467360L;
				fileStream.Write(OrigFloor, 0, 6);
				fileStream.Position = 1467682L;
				fileStream.Write(new byte[8] { 204, 204, 204, 204, 204, 204, 204, 204 }, 0, 8);
			}
		}
	}

	private static string BuildOptions()
	{
		byte[] bytes = DecompressOptions(File.ReadAllBytes(GuiPath));
		string @string = Encoding.ASCII.GetString(bytes);
		if (@string.Contains("<!-- payback-trainer -->"))
		{
			return @string;
		}
		int num = @string.IndexOf("<button name=\"reset_defaults\"");
		if (num < 0 || !@string.Contains("violence_changed"))
		{
			throw new InvalidDataException("옵션 화면 형식이 예상과 다릅니다.");
		}
		int num2 = @string.LastIndexOf('\n', num) + 1;
		string text = @string.Substring(num2, num - num2);
		string text2 = "<!-- payback-trainer -->\r\n" + text + "<choice name=\"violence\"\r\n" + text + "\ttext=\"VIOLENCE\"\r\n" + text + "\tstyle=\"button_choice_longer\"\r\n" + text + "\tposition=\"0,224\"\r\n" + text + "\tposition_h=\"0,224\"\r\n" + text + "\tsplit=\"0.5\"\r\n" + text + "\ton_change=\"violence_changed\">\r\n" + text + "\t<item text_id=\"26\" data=\"0\"/>\r\n" + text + "\t<item text_id=\"25\" data=\"1\"/>\r\n" + text + "</choice>\r\n\r\n";
		return @string.Substring(0, num2) + text2 + @string.Substring(num2);
	}

	private static string[] Copies()
	{
		if (_copies != null)
		{
			return _copies;
		}
		string text = ArchiveGui("options.xml");
		int num = text.IndexOf("<event name=\"event_apply\">");
		int num2 = ((num < 0) ? (-1) : text.IndexOf("$gui.back=\"1\";", num));
		if (num2 < 0)
		{
			throw new InvalidDataException("옵션 적용 항목을 찾지 못했습니다.");
		}
		List<string> list = new List<string>();
		string[] array = text.Substring(num, num2 - num).Split('\n');
		foreach (string text2 in array)
		{
			string text3 = text2.TrimEnd('\r');
			string text4 = text3.Trim();
			if (text4.StartsWith("$OPTIONS.") && (text4.Contains("resolution") || text4.Contains("antialias_quality") || text4.Contains("anisotropy_quality") || text4.Contains("texture_quality") || text4.Contains("shadow_quality")))
			{
				list.Add(text3);
			}
		}
		if (list.Count != 5 || list[0].IndexOf("resolution") < 0)
		{
			throw new InvalidDataException("옵션 적용 항목을 찾지 못했습니다.");
		}
		_copies = list.ToArray();
		return _copies;
	}

	private static string StripGraphics(string xml)
	{
		string[] array = Copies();
		foreach (string text in array)
		{
			xml = xml.Replace(text + "\r\n", "");
			xml = xml.Replace(text + "\n", "");
		}
		return xml;
	}

	private static string RestoreGraphics(string xml)
	{
		string[] array = Copies();
		if (xml.Contains(array[0].Trim()))
		{
			return xml;
		}
		int num = xml.IndexOf("<event name=\"event_apply\">");
		if (num < 0)
		{
			throw new InvalidDataException("옵션 적용 항목을 찾지 못했습니다.");
		}
		int num2 = xml.IndexOf('\n', num);
		if (num2 < 0)
		{
			throw new InvalidDataException("옵션 적용 항목을 찾지 못했습니다.");
		}
		string value = (xml.Contains("\r\n") ? "\r\n" : "\n");
		StringBuilder stringBuilder = new StringBuilder();
		string[] array2 = array;
		foreach (string value2 in array2)
		{
			stringBuilder.Append(value2).Append(value);
		}
		return xml.Insert(num2 + 1, stringBuilder.ToString());
	}

	private static string BuildGraphicsPage()
	{
		string text = ArchiveGui("graphics.xml");
		int num = text.IndexOf("<event name=\"event_back\">");
		if (num < 0)
		{
			throw new InvalidDataException("그래픽 화면 형식이 예상과 다릅니다.");
		}
		int num2 = text.IndexOf("$gui.back=\"1\";", num);
		if (num2 < 0)
		{
			throw new InvalidDataException("그래픽 화면 형식이 예상과 다릅니다.");
		}
		int num3 = num2;
		while (num3 > 0 && (text[num3 - 1] == ' ' || text[num3 - 1] == '\t'))
		{
			num3--;
		}
		string value = text.Substring(num3, num2 - num3);
		string text2 = (text.Contains("\r\n") ? "\r\n" : "\n");
		StringBuilder stringBuilder = new StringBuilder();
		string[] array = Copies();
		foreach (string text3 in array)
		{
			stringBuilder.Append(value).Append(text3.Trim().Replace("graphics::", "")).Append(text2);
		}
		text = text.Insert(num3, stringBuilder.ToString());
		return text.Insert(num, "<!-- payback-resolution -->" + text2 + "\t");
	}

	private static string WithResolutionMarker(string xml)
	{
		if (xml.Contains("<!-- payback-resolution -->"))
		{
			return xml;
		}
		return xml.Replace("<event name=\"event_apply\">", "<!-- payback-resolution -->\r\n\t<event name=\"event_apply\">");
	}

	private static string ArchiveGui(string fileName)
	{
		return Encoding.ASCII.GetString(DecompressGui(File.ReadAllBytes(GuiPath), fileName));
	}

	public static bool ResolutionInstalled()
	{
		if (!File.Exists(OptionsPath) || !File.Exists(GraphicsPath))
		{
			return false;
		}
		string text = File.ReadAllText(OptionsPath);
		string text2 = File.ReadAllText(GraphicsPath);
		return !text.Contains(Copies()[0].Trim()) && text2.Contains("$OPTIONS.resolution=resolution.data;");
	}

	public static void PatchResolution(bool enable)
	{
		if (enable)
		{
			string text;
			if (File.Exists(OptionsPath))
			{
				text = File.ReadAllText(OptionsPath);
				if (!text.Contains("<!-- payback-trainer -->") && !text.Contains("<!-- payback-resolution -->") && text.Contains(Copies()[0].Trim()))
				{
					throw new IOException("Gui2\\options.xml 이 이미 있어서 덮어쓰지 않았습니다.");
				}
			}
			else
			{
				text = ArchiveGui("options.xml");
			}
			Directory.CreateDirectory(Path.GetDirectoryName(OptionsPath));
			File.WriteAllText(OptionsPath, WithResolutionMarker(StripGraphics(text)), Encoding.ASCII);
			File.WriteAllText(GraphicsPath, BuildGraphicsPage(), Encoding.ASCII);
			return;
		}
		if (File.Exists(GraphicsPath))
		{
			string text2 = File.ReadAllText(GraphicsPath);
			if (!text2.Contains("$OPTIONS.resolution=resolution.data;"))
			{
				throw new IOException("이 프로그램이 만든 그래픽 화면이 아니라서 지우지 않았습니다.");
			}
			File.Delete(GraphicsPath);
		}
		if (!File.Exists(OptionsPath))
		{
			return;
		}
		string text3 = File.ReadAllText(OptionsPath);
		if (text3.Contains("<!-- payback-trainer -->"))
		{
			text3 = RestoreGraphics(text3).Replace("<!-- payback-resolution -->\r\n", "").Replace("<!-- payback-resolution -->\n", "");
			File.WriteAllText(OptionsPath, text3, Encoding.ASCII);
			return;
		}
		if (!text3.Contains("<!-- payback-resolution -->") && text3.Contains(Copies()[0].Trim()))
		{
			throw new IOException("이 프로그램이 만든 옵션 화면이 아니라서 지우지 않았습니다.");
		}
		File.Delete(OptionsPath);
	}

	public static bool ViolenceInstalled()
	{
		string optionsPath = OptionsPath;
		if (!File.Exists(optionsPath) || !File.ReadAllText(optionsPath).Contains("<!-- payback-trainer -->"))
		{
			return false;
		}
		return GoreInstalled();
	}

	public static void PatchViolence(bool enable)
	{
		bool flag = ResolutionInstalled();
		PatchLimb(false);
		PatchGore(enable);
		string optionsPath = OptionsPath;
		if (enable)
		{
			if (File.Exists(optionsPath))
			{
				string text = File.ReadAllText(optionsPath);
				if (!text.Contains("<!-- payback-trainer -->") && !text.Contains("<!-- payback-resolution -->"))
				{
					throw new IOException("Gui2\\options.xml 이 이미 있어서 덮어쓰지 않았습니다.");
				}
			}
			Directory.CreateDirectory(Path.GetDirectoryName(optionsPath));
			string text2 = BuildOptions();
			if (flag)
			{
				text2 = WithResolutionMarker(StripGraphics(text2));
			}
			File.WriteAllText(optionsPath, text2, Encoding.ASCII);
		}
		else if (File.Exists(optionsPath))
		{
			if (!File.ReadAllText(optionsPath).Contains("<!-- payback-trainer -->"))
			{
				throw new IOException("이 프로그램이 만든 파일이 아니라서 지우지 않았습니다.");
			}
			if (flag)
			{
				File.WriteAllText(optionsPath, WithResolutionMarker(StripGraphics(ArchiveGui("options.xml"))), Encoding.ASCII);
			}
			else
			{
				File.Delete(optionsPath);
			}
		}
	}

	private static byte[] DecompressOptions(byte[] b)
	{
		return DecompressGui(b, "options.xml");
	}

	private static byte[] DecompressGui(byte[] b, string fileName)
	{
		return DecompressGuiEntry(b, "Gui2", fileName);
	}

	private static byte[] DecompressGuiEntry(byte[] b, string folder, string fileName)
	{
		int num = BitConverter.ToInt32(b, b.Length - 4);
		int num2 = BitConverter.ToInt32(b, num + 8);
		int num3 = BitConverter.ToInt32(b, num + 16);
		int num4 = BitConverter.ToInt32(b, num + 20);
		int num5 = num + 24;
		string[] array = Split(b, num5, num2);
		string[] array2 = Split(b, num5 + num2, num3);
		int num6 = num5 + num2 + num3;
		for (int i = 0; i < num4; i++)
		{
			int num7 = num6 + i * 16;
			if (string.Equals(array2[i], fileName, StringComparison.OrdinalIgnoreCase) && string.Equals(array[BitConverter.ToUInt16(b, num7 + 12)], folder, StringComparison.OrdinalIgnoreCase))
			{
				if (BitConverter.ToUInt16(b, num7 + 14) != 2)
				{
					throw new InvalidDataException("압축 방식이 다릅니다.");
				}
				int num8 = BitConverter.ToInt32(b, num7);
				int outsz = BitConverter.ToInt32(b, num7 + 8);
				int tableSize = BitConverter.ToInt32(b, num8);
				int chunks = tableSize / 8;
				if (chunks <= 0 || tableSize % 8 != 0)
				{
					throw new InvalidDataException("압축 헤더가 예상과 다릅니다.");
				}
				byte[] output = new byte[outsz];
				int pos = 0;
				for (int c = 0; c < chunks; c++)
				{
					int coff = BitConverter.ToInt32(b, num8 + c * 8);
					int clen = BitConverter.ToUInt16(b, num8 + c * 8 + 6);
					int want = Math.Min(16384, outsz - pos);
					if (want <= 0)
					{
						break;
					}
					if (clen == 0xFFFF)
					{
						Buffer.BlockCopy(b, num8 + coff, output, pos, want);
					}
					else
					{
						byte[] part = Unlzss(b, num8 + coff, clen, want);
						Buffer.BlockCopy(part, 0, output, pos, part.Length);
					}
					pos += want;
				}
				if (pos != outsz)
				{
					throw new InvalidDataException("옵션 해제 실패 " + pos);
				}
				return output;
			}
		}
		throw new FileNotFoundException("Gui2\\" + fileName);
	}

	private static string[] Split(byte[] b, int start, int len)
	{
		List<string> list = new List<string>();
		StringBuilder stringBuilder = new StringBuilder();
		for (int i = start; i < start + len; i++)
		{
			if (b[i] == 0)
			{
				list.Add(stringBuilder.ToString());
				stringBuilder.Length = 0;
			}
			else
			{
				stringBuilder.Append((char)b[i]);
			}
		}
		return list.ToArray();
	}

	private static byte[] Unlzss(byte[] src, int ip0, int len, int outsz)
	{
		byte[] array = new byte[4096];
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = 32;
		}
		int num = 4078;
		int num2 = ip0;
		int num3 = ip0 + len;
		int num4 = 0;
		int num5 = 0;
		byte[] array2 = new byte[outsz];
		while (num4 < outsz && num2 < num3)
		{
			num5 >>= 1;
			if ((num5 & 0x100) == 0)
			{
				num5 = src[num2++] | 0xFF00;
			}
			if (((uint)num5 & (true ? 1u : 0u)) != 0)
			{
				byte b = src[num2++];
				array2[num4++] = b;
				array[num] = b;
				num = (num + 1) & 0xFFF;
				continue;
			}
			int num6 = src[num2++] | ((src[num2++] & 0xF0) << 4);
			int num7 = (src[num2 - 1] & 0xF) + 2;
			for (int i = 0; i <= num7; i++)
			{
				if (num4 >= outsz)
				{
					break;
				}
				byte b = array[(num6 + i) & 0xFFF];
				array2[num4++] = b;
				array[num] = b;
				num = (num + 1) & 0xFFF;
			}
		}
		if (num4 != outsz)
		{
			throw new InvalidDataException("옵션 해제 실패 " + num4);
		}
		return array2;
	}

	private static void BackupDll()
	{
		string dllPath = DllPath;
		string text = dllPath + ".bak";
		if (!File.Exists(text))
		{
			File.Copy(dllPath, text);
		}
	}

	private static int TextVSizeOffset(byte[] b)
	{
		int num = BitConverter.ToInt32(b, 60);
		int num2 = BitConverter.ToUInt16(b, num + 20);
		int num3 = num + 24 + num2;
		return num3 + 8;
	}

	private static byte[] FpsCaveBytes()
	{
		byte[] array = new byte[56];
		byte[] array2 = new byte[52]
		{
			81, 255, 21, 180, 179, 44, 16, 137, 194, 43,
			5, 0, 0, 0, 0, 131, 248, 16, 115, 10,
			106, 1, 255, 21, 44, 177, 44, 16, 235, 227,
			137, 21, 0, 0, 0, 0, 89, 81, 86, 139,
			241, 141, 142, 216, 0, 0, 0, 233, 0, 0,
			0, 0
		};
		Buffer.BlockCopy(array2, 0, array, 0, array2.Length);
		int value = 275655888;
		Buffer.BlockCopy(BitConverter.GetBytes(value), 0, array, 11, 4);
		Buffer.BlockCopy(BitConverter.GetBytes(value), 0, array, 32, 4);
		int value2 = -2091924;
		Buffer.BlockCopy(BitConverter.GetBytes(value2), 0, array, 48, 4);
		return array;
	}

	private static byte[] FpsHookBytes()
	{
		byte[] array = new byte[FpsOrig.Length];
		array[0] = 233;
		Buffer.BlockCopy(BitConverter.GetBytes(2091877), 0, array, 1, 4);
		for (int i = 5; i < array.Length; i++)
		{
			array[i] = 144;
		}
		return array;
	}

	private static byte[] OldHookBytes()
	{
		byte[] array = new byte[8] { 233, 0, 0, 0, 0, 0, 0, 0 };
		Buffer.BlockCopy(BitConverter.GetBytes(2103669), 0, array, 1, 4);
		byte b;
		array[7] = (b = 144);
		array[5] = (array[6] = b);
		return array;
	}

	public static bool FpsInstalled()
	{
		return Same(File.ReadAllBytes(DllPath), 836144, FpsHookBytes());
	}

	public static void PatchFps(bool enable)
	{
		string dllPath = DllPath;
		if (!File.Exists(dllPath))
		{
			throw new IOException("엔진 DLL이 없습니다.");
		}
		BackupDll();
		byte[] array = FpsHookBytes();
		byte[] array2 = FpsCaveBytes();
		using (FileStream fileStream = new FileStream(dllPath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
		{
			byte[] array3 = new byte[FpsOrig.Length];
			fileStream.Position = 836144L;
			fileStream.Read(array3, 0, array3.Length);
			bool flag = Same(array3, 0, FpsOrig);
			bool flag2 = Same(array3, 0, array);
			if (!flag && !flag2)
			{
				throw new InvalidDataException("프레임 시계 코드가 예상과 다릅니다. 패치를 중단했습니다.");
			}
			byte[] array4 = new byte[8];
			fileStream.Position = 824352L;
			fileStream.Read(array4, 0, 8);
			bool flag3 = Same(array4, 0, OldOrig);
			bool flag4 = Same(array4, 0, OldHookBytes());
			if (!flag3 && !flag4)
			{
				throw new InvalidDataException("이전 프레임 패치가 예상과 다릅니다. 패치를 중단했습니다.");
			}
			int num = TextVSizeOffset(ReadHeader(fileStream));
			fileStream.Position = num;
			int num2 = ReadInt(fileStream);
			if (num2 != 2923930 && num2 != 2924544)
			{
				throw new InvalidDataException("코드 섹션 크기가 예상과 다릅니다.");
			}
			if (enable)
			{
				if (flag4)
				{
					fileStream.Position = 824352L;
					fileStream.Write(OldOrig, 0, OldOrig.Length);
				}
				if (num2 != 2924544)
				{
					WriteInt(fileStream, num, 2924544);
				}
				fileStream.Position = 2928026L;
				fileStream.Write(array2, 0, array2.Length);
				fileStream.Position = 836144L;
				fileStream.Write(array, 0, array.Length);
				return;
			}
			if (flag2)
			{
				fileStream.Position = 836144L;
				fileStream.Write(FpsOrig, 0, FpsOrig.Length);
			}
			if (flag4)
			{
				fileStream.Position = 824352L;
				fileStream.Write(OldOrig, 0, OldOrig.Length);
			}
			fileStream.Position = 1306854L;
			bool flag5 = fileStream.ReadByte() == 233;
			if (num2 == 2924544 && !flag5)
			{
				WriteInt(fileStream, num, 2923930);
			}
		}
	}

	private static byte[] ReadHeader(FileStream fs)
	{
		long position = fs.Position;
		byte[] array = new byte[1024];
		fs.Position = 0L;
		fs.Read(array, 0, array.Length);
		fs.Position = position;
		return array;
	}

	private static int ReadInt(FileStream fs)
	{
		byte[] array = new byte[4];
		fs.Read(array, 0, 4);
		return BitConverter.ToInt32(array, 0);
	}

	private static void WriteInt(FileStream fs, int offset, int value)
	{
		fs.Position = offset;
		fs.Write(BitConverter.GetBytes(value), 0, 4);
	}

	private static void SelfTest()
	{
		string text = BuildOptions();
		if (!text.Contains("name=\"violence\"") || !text.Contains("<!-- payback-trainer -->"))
		{
			throw new Exception("widget");
		}
		string[] array = Copies();
		if (!text.Contains(array[0].Trim()))
		{
			throw new Exception("graphics copy");
		}
		string text2 = WithResolutionMarker(StripGraphics(text));
		if (text2.Contains(array[0].Trim()) || !text2.Contains("<!-- payback-resolution -->") || !text2.Contains("<!-- payback-trainer -->"))
		{
			throw new Exception("strip");
		}
		string text3 = RestoreGraphics(text2);
		if (!text3.Contains(array[0].Trim()))
		{
			throw new Exception("restore");
		}
		string text4 = BuildGraphicsPage();
		int num = text4.IndexOf("<event name=\"event_back\">");
		int num2 = text4.IndexOf("$OPTIONS.resolution=resolution.data;");
		if (num < 0 || num2 < num || !text4.Contains("<!-- payback-resolution -->"))
		{
			throw new Exception("graphics page");
		}
		if (text4.IndexOf("$gui.back=\"1\";", num) < num2)
		{
			throw new Exception("graphics order");
		}
		string text5 = Path.Combine(Path.GetTempPath(), "payback-dll-test.dll");
		File.Copy(DllPath, text5, true);
		byte[] array2 = File.ReadAllBytes(text5);
		bool flag = Same(array2, 1467346, OrigDiv) && Same(array2, 1467360, OrigFloor);
		bool flag2 = Same(array2, 1467346, NewDiv) && Same(array2, 1467360, NewFloor);
		if (!flag && !flag2)
		{
			throw new Exception("mouse bytes");
		}
		if (array2[1467679] != 194 || array2[1467680] != 4 || array2[1467681] != 0)
		{
			throw new Exception("ret broken");
		}
		float divisor = Divisor;
		double num3 = 1.2 * (0.05000000074505806 + 10.0 / (double)divisor);
		double num4 = 1.7999999999999998;
		if (Math.Abs(num3 - num4) > 0.001)
		{
			throw new Exception("curve " + num3 + " vs " + num4);
		}
		int startIndex = TextVSizeOffset(array2);
		int num5 = BitConverter.ToInt32(array2, startIndex);
		if (num5 != 2923930 && num5 != 2924544)
		{
			throw new Exception("vsize " + startIndex.ToString("X"));
		}
		bool flag3 = Same(array2, 836144, FpsOrig);
		bool flag4 = Same(array2, 836144, FpsHookBytes());
		if (!flag3 && !flag4)
		{
			throw new Exception("fps entry");
		}
		byte[] array3 = FpsCaveBytes();
		if (array3[18] != 115 || array3[28] != 235 || array3[47] != 233)
		{
			throw new Exception("fps cave");
		}
		if (BitConverter.ToInt32(array3, 11) != 275655888 || BitConverter.ToInt32(array3, 32) != 275655888)
		{
			throw new Exception("fps stamp");
		}
		if (30 + (sbyte)array3[29] != 1)
		{
			throw new Exception("fps loop");
		}
		if (20 + array3[19] != 30)
		{
			throw new Exception("fps jae");
		}
		int num6 = BitConverter.ToInt32(array3, 48);
		if (2928078 + num6 != 836154)
		{
			throw new Exception("fps return");
		}
		int num7 = BitConverter.ToInt32(FpsHookBytes(), 1);
		if (836149 + num7 != 2928026)
		{
			throw new Exception("fps hook");
		}
		if (!Same(array2, 1434199, SusCall))
		{
			throw new Exception("door suspend");
		}
		bool flag5 = true;
		bool flag6 = true;
		for (int i = 0; i < CorpseOff.Length; i++)
		{
			if (!AllNop(array2, CorpseOff[i], CorpseOrig[i].Length))
			{
				flag5 = false;
			}
			if (!Same(array2, CorpseOff[i], CorpseOrig[i]))
			{
				flag6 = false;
			}
		}
		if (!flag5 && !flag6)
		{
			throw new Exception("corpse bytes");
		}
		string text6 = ReadPackText("gore", "Propsets\\body.def");
		if (!text6.Contains("HitDecal = Propsets\\Decals\\hit_blood1.mtl") || !text6.Contains("payback-trainer gore"))
		{
			throw new Exception("gore data");
		}
		CheckPack("gore", GorePack, 11);
		CheckPack("limb", LimbPack, 9);
		if (!ReadPackText("limb", "Scripts\\bullets_categories.def").Contains("limb hits sever on the first bullet"))
		{
			throw new Exception("limb data");
		}
		GoreSite[] array4 = BuildGore();
		foreach (GoreSite goreSite in array4)
		{
			bool flag7 = Same(array2, goreSite.At, goreSite.Orig);
			bool flag8 = Same(array2, goreSite.At, goreSite.Hook);
			bool flag9 = OldHooked(array2, goreSite.At);
			if (!flag7 && !flag8 && !flag9 && !Type2Damaged(array2, goreSite) && !GoreJump(array2, goreSite))
			{
				throw new Exception("gore site " + goreSite.At.ToString("X"));
			}
			if (goreSite.At + 5 + BitConverter.ToInt32(goreSite.Hook, 1) != goreSite.CaveAt)
			{
				throw new Exception("gore hook " + goreSite.At.ToString("X"));
			}
			if (Array.IndexOf(goreSite.Cave, (byte)61) < 0)
			{
				throw new Exception("gore menu " + goreSite.At.ToString("X"));
			}
		}
		if (!Same(array2, 1450483, LimbJoinOrig) && !LimbHookInstalled(array2))
		{
			throw new Exception("limb join");
		}
		if (!Same(array2, 1262462, GracePresentOrig) && !GraceHooked(array2, 1262462))
		{
			throw new Exception("grace present");
		}
		if (!Same(array2, 1297344, GraceHurtOrig) && !GraceHooked(array2, 1297344))
		{
			throw new Exception("grace hurt");
		}
		CheckViewSites(array2);
		byte[] viewCave = BuildViewCave();
		if (viewCave.Length < 16 || viewCave.Length > 4096 || BitConverter.ToSingle(viewCave, 0) != 30f)
		{
			throw new Exception("view cave");
		}
		for (int vi = 0; vi < ViewSite.Length; vi++)
		{
			byte[] hook = ViewHook(ViewSite[vi], ViewEntry[vi], ViewOrig[vi].Length);
			if (ViewSite[vi] + 5 + BitConverter.ToInt32(hook, 1) != ViewEntry[vi])
			{
				throw new Exception("view hook " + ViewSite[vi].ToString("X"));
			}
		}
		byte[] graceCave = BuildGraceCave();
		bool graceHas5 = false;
		for (int gi = 0; gi <= graceCave.Length - 4; gi++)
		{
			if (graceCave[gi] == 0x88 && graceCave[gi + 1] == 0x13 && graceCave[gi + 2] == 0 && graceCave[gi + 3] == 0)
			{
				graceHas5 = true;
			}
			if (graceCave[gi] == 0x30 && graceCave[gi + 1] == 0x75 && graceCave[gi + 2] == 0 && graceCave[gi + 3] == 0)
			{
				throw new Exception("grace 30s");
			}
		}
		if (!graceHas5)
		{
			throw new Exception("grace 5s");
		}
		bool graceLoadName = false;
		bool graceLoad2Name = false;
		bool graceOldHash = false;
		for (int gi = 0; gi <= graceCave.Length - 4; gi++)
		{
			if (graceCave[gi] == 0x6C && graceCave[gi + 1] == 0x6F && graceCave[gi + 2] == 0x61 && graceCave[gi + 3] == 0x64)
			{
				graceLoadName = true;
			}
			if (graceCave[gi] == 0x69 && graceCave[gi + 1] == 0x6E && graceCave[gi + 2] == 0x67 && graceCave[gi + 3] == 0x32)
			{
				graceLoad2Name = true;
			}
			if (graceCave[gi] == 0xDE && graceCave[gi + 1] == 0xB2 && graceCave[gi + 2] == 0x3C && graceCave[gi + 3] == 0xC5)
			{
				graceOldHash = true;
			}
		}
		if (!graceLoadName || !graceLoad2Name || graceOldHash)
		{
			throw new Exception("grace loading name");
		}
		bool graceAlpha = false;
		for (int gi = 0; gi <= graceCave.Length - 5; gi++)
		{
			if (graceCave[gi] == 0xB8 && graceCave[gi + 1] == 0xA0 && graceCave[gi + 2] == 0 && graceCave[gi + 3] == 0 && graceCave[gi + 4] == 0)
			{
				graceAlpha = true;
			}
			if (graceCave[gi] == 0xB8 && graceCave[gi + 1] == 0x3C && graceCave[gi + 2] == 0 && graceCave[gi + 3] == 0 && graceCave[gi + 4] == 0)
			{
				throw new Exception("grace alpha");
			}
		}
		if (!graceAlpha)
		{
			throw new Exception("grace alpha");
		}
		if (LimbHookInstalled(array2) && BitConverter.ToInt32(array2, 1450484) != 5996040)
		{
			throw new Exception("limb hook");
		}
		ReadSite[] array5 = BuildReads();
		foreach (ReadSite readSite in array5)
		{
			bool flag7 = Same(array2, readSite.At, readSite.Orig);
			bool flag10 = readSite.Legacy != null && Same(array2, readSite.At, readSite.Legacy);
			bool flag8 = Same(array2, readSite.At, readSite.Hook);
			if (!flag7 && !flag10 && !flag8)
			{
				throw new Exception("read site " + readSite.At.ToString("X"));
			}
		}
		bool flag11 = array2[VetoSite[0]] == VetoOrig[0] && array2[VetoSite[1]] == VetoOrig[2];
		bool flag12 = array2[VetoSite[0]] == VetoOn[0] && array2[VetoSite[1]] == VetoOn[2];
		if (!flag11 && !flag12)
		{
			throw new Exception("veto");
		}
		if (!GateOriginal(array2))
		{
			throw new Exception("violence gate");
		}
		byte[] dgDll = ReadPackBytes("dgvoodoo", "d3d9.dll");
		if (dgDll.Length != 485888 || HashOf(dgDll) != DgVoodooHash)
		{
			throw new Exception("dgvoodoo dll");
		}
		string dgConf = DgVoodooConf();
		if (!dgConf.StartsWith(DgVoodooMarker) || !dgConf.Contains("VideoCard = geforce_9800_gt") || !dgConf.Contains("Antialiasing = appdriven") || !dgConf.Contains("Filtering = appdriven") || !dgConf.Contains("dgVoodooWatermark = false"))
		{
			throw new Exception("dgvoodoo conf");
		}
		if (!Same(array2, 769464, FnContext) || (array2[769473] != 5 && array2[769473] != 6) || array2[769543] != 106 || array2[769544] != 5)
		{
			throw new Exception("keyboard capture");
		}
		byte[] patch11 = ReadPackBytes("patch11", "patch01_01.fs");
		if (patch11.Length != 125287 || HashOf(patch11) != Patch11Hash)
		{
			throw new Exception("patch11");
		}
		if (!Patch11Installed())
		{
			throw new Exception("patch11 detect");
		}
		CheckGameOptions(array2);
		Console.WriteLine("ok div=" + divisor.ToString("R") + " top=" + num3.ToString("R") + " fpsback=" + num6.ToString("X"));
	}

	private static string DgDllPath
	{
		get
		{
			return Path.Combine(Game, "d3d9.dll");
		}
	}

	private static string DgConfPath
	{
		get
		{
			return Path.Combine(Game, "dgVoodoo.conf");
		}
	}

	private static string DgVoodooConf()
	{
		return DgVoodooMarker + "\r\n" +
			"Version = 0x287\r\n" +
			"\r\n" +
			"[General]\r\n" +
			"OutputAPI = d3d11_fl11_0\r\n" +
			"\r\n" +
			"[DirectX]\r\n" +
			"VideoCard = geforce_9800_gt\r\n" +
			"VRAM = 1024\r\n" +
			"Filtering = appdriven\r\n" +
			"Antialiasing = appdriven\r\n" +
			"Resolution = unforced\r\n" +
			"dgVoodooWatermark = false\r\n";
	}

	private static string HashOf(byte[] data)
	{
		using (SHA256 sha = SHA256.Create())
		{
			byte[] hash = sha.ComputeHash(data);
			StringBuilder text = new StringBuilder(hash.Length * 2);
			for (int i = 0; i < hash.Length; i++)
			{
				text.Append(hash[i].ToString("X2"));
			}
			return text.ToString();
		}
	}

	private static bool OursDgDll()
	{
		if (!File.Exists(DgDllPath))
		{
			return false;
		}
		byte[] data = File.ReadAllBytes(DgDllPath);
		return data.Length == 485888 && HashOf(data) == DgVoodooHash;
	}

	private static bool OursDgConf()
	{
		if (!File.Exists(DgConfPath))
		{
			return false;
		}
		return File.ReadAllText(DgConfPath).StartsWith(DgVoodooMarker);
	}

	public static void NormalizeDgVoodoo()
	{
		if (OursDgDll() && OursDgConf())
		{
			File.WriteAllText(DgConfPath, DgVoodooConf(), Encoding.ASCII);
		}
	}

	public static bool DgVoodooInstalled()
	{
		return OursDgDll() && OursDgConf();
	}

	public static void PatchDgVoodoo(bool enable)
	{
		if (enable)
		{
			if (File.Exists(DgDllPath) && !OursDgDll())
			{
				throw new IOException("d3d9.dll 이 이미 있어서 덮어쓰지 않았습니다.");
			}
			if (File.Exists(DgConfPath) && !OursDgConf())
			{
				throw new IOException("dgVoodoo.conf 가 이미 있어서 덮어쓰지 않았습니다.");
			}
			File.WriteAllBytes(DgDllPath, ReadPackBytes("dgvoodoo", "d3d9.dll"));
			File.WriteAllText(DgConfPath, DgVoodooConf(), Encoding.ASCII);
			return;
		}
		if (File.Exists(DgDllPath))
		{
			if (!OursDgDll())
			{
				throw new IOException("d3d9.dll 이 이 프로그램 것이 아니라서 지우지 않았습니다.");
			}
			File.Delete(DgDllPath);
		}
		if (File.Exists(DgConfPath))
		{
			if (!OursDgConf())
			{
				throw new IOException("dgVoodoo.conf 가 이 프로그램 것이 아니라서 지우지 않았습니다.");
			}
			File.Delete(DgConfPath);
		}
	}

	private const string Patch11Hash = "F5D3C3F2D5353673D13125DA2019D300A97D151ABBAB4C441597CFD0E051A6E7";

	private const string Au11EngineHash = "533AF6C8FAD06C5F5E69EE5F1F8DAA804E6046F840BBB575A6B5B7376BD18480";

	private const string Au11Sof3Hash = "B60B31A227F107DDD846B5D0F65AC68005DBB3867DA46438ACF9CF82091F3BED";

	private const string Patch11EngineHash = "A96ACF833870B9620052A5F43AEAF967A289EBB5EA02D55F7BCD3E8A0C3F8944";

	private const string Patch11Sof3Hash = "8E60078CB2C42365F52550101CB967F39DE5B423082425A940B815675F592B14";

	private const string WeaponMarker = "// payback-trainer-weapons";

	private const string WeaponMarkerBroken = "# payback-trainer-weapons";

	private static string Patch11Path
	{
		get
		{
			return Path.Combine("C:\\Program Files (x86)\\Activision Value\\Soldier of Fortune Payback", "Data\\patch01_01.fs");
		}
	}

	private static bool HashFileIs(string path, string hash)
	{
		return File.Exists(path) && HashOf(File.ReadAllBytes(path)) == hash;
	}

	private static bool Known11Engine(string path)
	{
		return HashFileIs(path, Au11EngineHash) || HashFileIs(path, Patch11EngineHash);
	}

	public static bool Patch11Installed()
	{
		if (HashFileIs(Patch11Path, Patch11Hash))
		{
			return true;
		}
		string game = Path.GetDirectoryName(DllPath);
		string sof3 = Path.Combine(game, "sof3.exe");
		if (HashFileIs(sof3, Au11Sof3Hash) || HashFileIs(sof3, Patch11Sof3Hash))
		{
			return true;
		}
		return Known11Engine(DllPath + ".bak") || Known11Engine(DllPath);
	}

	public static void Patch11(bool enable)
	{
		if (!enable)
		{
			throw new InvalidOperationException("1.1 패치는 되돌릴 수 없습니다.");
		}
		byte[] data = ReadPackBytes("patch11", "patch01_01.fs");
		if (HashOf(data) != Patch11Hash)
		{
			throw new InvalidDataException("트레이너 안의 1.1 패치 파일이 예상과 다릅니다.");
		}
		if (Patch11Installed())
		{
			return;
		}
		if (File.Exists(Patch11Path))
		{
			if (HashOf(File.ReadAllBytes(Patch11Path)) == Patch11Hash)
			{
				return;
			}
			throw new IOException("Data\\patch01_01.fs 가 이미 있어서 덮어쓰지 않았습니다.");
		}
		Directory.CreateDirectory(Path.GetDirectoryName(Patch11Path));
		File.WriteAllBytes(Patch11Path, data);
	}

	public static void RepairWeaponKeys()
	{
		if (!File.Exists(KeysPath) && !File.Exists(KeysVirtualPath))
		{
			return;
		}
		string text = ReadKeysFile();
		if (text.Contains(WeaponMarkerBroken))
		{
			PatchWeaponKeys(true);
		}
	}

	private static readonly byte[] FnContext = new byte[9] { 139, 81, 52, 85, 139, 108, 36, 20, 106 };

	private static string KeysPath
	{
		get
		{
			return Path.Combine("C:\\Program Files (x86)\\Activision Value\\Soldier of Fortune Payback", "Config\\key_binding.txt");
		}
	}

	private static string KeysVirtualPath
	{
		get
		{
			return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "VirtualStore\\Program Files (x86)\\Activision Value\\Soldier of Fortune Payback\\Config\\key_binding.txt");
		}
	}

	public static bool FnKeysInstalled()
	{
		byte[] file = File.ReadAllBytes(DllPath);
		return Same(file, 769464, FnContext) && file[769473] == 6 && file[769543] == 106 && file[769544] == 5;
	}

	public static void PatchFnKeys(bool enable)
	{
		string dllPath = DllPath;
		if (!File.Exists(dllPath))
		{
			throw new IOException("엔진 DLL이 없습니다.");
		}
		BackupDll();
		using (FileStream fileStream = new FileStream(dllPath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
		{
			byte[] file = new byte[fileStream.Length];
			fileStream.Read(file, 0, file.Length);
			if (!Same(file, 769464, FnContext) || (file[769473] != 5 && file[769473] != 6) || file[769543] != 106 || file[769544] != 5)
			{
				throw new InvalidDataException("키보드 입력 코드가 예상과 다릅니다. 패치를 중단했습니다.");
			}
			fileStream.Position = 769473L;
			fileStream.WriteByte(enable ? (byte)6 : (byte)5);
		}
	}

	private static string ReadKeysFile()
	{
		if (File.Exists(KeysVirtualPath))
		{
			return File.ReadAllText(KeysVirtualPath);
		}
		if (!File.Exists(KeysPath))
		{
			throw new FileNotFoundException("Config\\key_binding.txt");
		}
		return File.ReadAllText(KeysPath);
	}

	private static void WriteKeysFile(string text)
	{
		WriteOneKeysFile(KeysPath, text);
		if (File.Exists(KeysVirtualPath))
		{
			WriteOneKeysFile(KeysVirtualPath, text);
		}
	}

	private static void WriteOneKeysFile(string path, string text)
	{
		FileAttributes attributes = File.GetAttributes(path);
		bool readOnly = (attributes & FileAttributes.ReadOnly) != 0;
		if (readOnly)
		{
			File.SetAttributes(path, attributes & ~FileAttributes.ReadOnly);
		}
		try
		{
			File.WriteAllText(path, text, Encoding.ASCII);
		}
		finally
		{
			if (readOnly && File.Exists(path))
			{
				File.SetAttributes(path, File.GetAttributes(path) | FileAttributes.ReadOnly);
			}
		}
	}

	private static bool HasBind(string text, string action, string key)
	{
		string[] lines = text.Replace("\r\n", "\n").Split('\n');
		for (int i = 0; i < lines.Length; i++)
		{
			string line = lines[i].Trim();
			if (line.StartsWith("\"" + action + "\"") && line.Contains("\"" + key + "\""))
			{
				return true;
			}
		}
		return false;
	}

	private static string RemoveBind(string text, string action)
	{
		string[] lines = text.Replace("\r\n", "\n").Split('\n');
		List<string> kept = new List<string>();
		for (int i = 0; i < lines.Length; i++)
		{
			string trim = lines[i].Trim();
			if (trim.StartsWith("\"" + action + "\"") || trim == WeaponMarker || trim == WeaponMarkerBroken)
			{
				continue;
			}
			kept.Add(lines[i]);
		}
		return string.Join("\r\n", kept.ToArray());
	}

	public static bool WeaponKeysInstalled()
	{
		if (!File.Exists(KeysPath) && !File.Exists(KeysVirtualPath)) return false;
		string text = ReadKeysFile();
		return HasBind(text, "PrimaryWeapon", "1") && HasBind(text, "SecondaryWeapon", "2") && HasBind(text, "TertiaryWeapon", "3");
	}

	public static void PatchWeaponKeys(bool enable)
	{
		string text = ReadKeysFile();
		text = RemoveBind(text, "PrimaryWeapon");
		text = RemoveBind(text, "SecondaryWeapon");
		text = RemoveBind(text, "TertiaryWeapon");
		if (enable)
		{
			string insert = "  \"PrimaryWeapon\"   \"1\"              \"KeyButton\"\r\n  \"SecondaryWeapon\" \"2\"              \"KeyButton\"\r\n  \"TertiaryWeapon\"  \"3\"              \"KeyButton\"\r\n";
			int at = text.IndexOf("\"ChangeNext\"");
			if (at < 0)
			{
				throw new InvalidDataException("키 설정에서 무기 전환 항목을 찾지 못했습니다.");
			}
			int line = text.LastIndexOf('\n', at);
			if (line < 0)
			{
				line = 0;
			}
			else
			{
				line++;
			}
			text = text.Substring(0, line) + "  " + WeaponMarker + "\r\n" + insert + text.Substring(line);
		}
		WriteKeysFile(text);
	}

	private static int CaveAt(int i)
	{
		return 2928080 + i * 19;
	}

	private static byte[] GateHook(int i)
	{
		int value = CaveAt(i) - (GateSite[i] + 5);
		byte[] array = new byte[6] { 233, 0, 0, 0, 0, 0 };
		Array.Copy(BitConverter.GetBytes(value), 0, array, 1, 4);
		array[5] = 144;
		return array;
	}

	private static byte[] GateCaveBytes(int i)
	{
		byte[] array = new byte[19]
		{
			128, 61, 0, 0, 0, 0, 0, 0, 0, 0,
			0, 0, 0, 0, 0, 0, 0, 0, 0
		};
		Array.Copy(BitConverter.GetBytes(272409945), 0, array, 2, 4);
		array[6] = 0;
		array[7] = 116;
		array[8] = 5;
		array[9] = 233;
		int value = GateSite[i] + 6 - (CaveAt(i) + 14);
		Array.Copy(BitConverter.GetBytes(value), 0, array, 10, 4);
		array[14] = 233;
		int value2 = GateEnd[i] - (CaveAt(i) + 19);
		Array.Copy(BitConverter.GetBytes(value2), 0, array, 15, 4);
		return array;
	}

	private static bool GateOriginal(byte[] file)
	{
		for (int i = 0; i < GateSite.Length; i++)
		{
			if (i != 1 || file[1306854] != 233 || file[GateSite[i]] != 144)
			{
				if (file[GateSite[i]] != 15 || file[GateSite[i] + 1] != 132)
				{
					return false;
				}
				int num = BitConverter.ToInt32(file, GateSite[i] + 2);
				if (GateSite[i] + 6 + num != GateEnd[i])
				{
					return false;
				}
			}
		}
		return true;
	}

	private static bool GateInstalled(byte[] file)
	{
		for (int i = 0; i < GateSite.Length; i++)
		{
			if (!Same(file, GateSite[i], GateHook(i)))
			{
				return false;
			}
			if (!Same(file, CaveAt(i), GateCaveBytes(i)))
			{
				return false;
			}
		}
		return true;
	}

	private static ReadSite[] BuildReads()
	{
		ReadSite[] array = new ReadSite[12]
		{
			new ReadSite
			{
				Kind = "mid",
				At = 1307365,
				Len = 6,
				Skip = 1307596,
				Fall = 1307371,
				Orig = new byte[6] { 15, 132, 225, 0, 0, 0 }
			},
			new ReadSite
			{
				Kind = "mid",
				At = 1308802,
				Len = 6,
				Skip = 1308992,
				Fall = 1308808,
				Orig = new byte[6] { 15, 132, 184, 0, 0, 0 }
			},
			new ReadSite
			{
				Kind = "cut",
				At = 1307611,
				Len = 9,
				Skip = 1307672,
				Fall = 1307620,
				Orig = new byte[9] { 128, 190, 176, 1, 0, 0, 0, 116, 52 },
				Legacy = new byte[9] { 128, 190, 176, 1, 0, 0, 0, 144, 144 }
			},
			new ReadSite
			{
				Kind = "e0",
				At = 1308184,
				Len = 9,
				Skip = 1308241,
				Fall = 1308193,
				Orig = new byte[9] { 131, 248, 2, 116, 4, 133, 192, 117, 48 },
				Legacy = new byte[9] { 131, 248, 2, 116, 4, 133, 192, 144, 144 }
			},
			new ReadSite
			{
				Kind = "inner",
				At = 1333811,
				Len = 9,
				Skip = 1333820,
				Fall = 1333826,
				Orig = new byte[9] { 128, 190, 0, 1, 0, 0, 0, 117, 6 },
				Legacy = new byte[9] { 128, 190, 0, 1, 0, 0, 0, 235, 6 }
			},
			new ReadSite
			{
				Kind = "cool",
				At = 1333844,
				Len = 5,
				Skip = 1333820,
				Fall = 1333849,
				Orig = new byte[5] { 246, 196, 5, 123, 227 },
				Legacy = new byte[5] { 246, 196, 5, 144, 144 }
			},
			new ReadSite
			{
				Kind = "vis",
				At = 1307651,
				Len = 10,
				Skip = 1307672,
				Fall = 1307661,
				Orig = new byte[10] { 132, 192, 117, 17, 139, 142, 220, 0, 0, 0 },
				Legacy = new byte[10] { 132, 192, 144, 144, 139, 142, 220, 0, 0, 0 }
			},
			new ReadSite
			{
				Kind = "vis",
				At = 1308220,
				Len = 10,
				Skip = 1308241,
				Fall = 1308230,
				Orig = new byte[10] { 132, 192, 117, 17, 139, 142, 220, 0, 0, 0 },
				Legacy = new byte[10] { 132, 192, 144, 144, 139, 142, 220, 0, 0, 0 }
			},
			new ReadSite
			{
				Kind = "block",
				At = 1963515,
				Len = 9,
				Skip = 1963524,
				Fall = 1963537,
				Orig = new byte[9] { 128, 190, 176, 1, 0, 0, 0, 117, 13 }
			},
			new ReadSite
			{
				Kind = "ctor",
				At = 1292806,
				Len = 6,
				Skip = 1292812,
				Fall = 1292812,
				Orig = new byte[6] { 136, 134, 176, 1, 0, 0 }
			},
			new ReadSite
			{
				Kind = "setne",
				At = 1540917,
				Len = 6,
				Skip = 1540923,
				Fall = 1540923,
				Orig = new byte[6] { 136, 129, 176, 1, 0, 0 }
			},
			new ReadSite
			{
				Kind = "set",
				At = 5504,
				Len = 13,
				Skip = 0,
				Fall = 0,
				Orig = new byte[13]
				{
					138, 68, 36, 4, 136, 129, 176, 1, 0, 0,
					194, 4, 0
				}
			}
		};
		int num = 2928080;
		ReadSite[] array2 = array;
		foreach (ReadSite readSite in array2)
		{
			readSite.CaveAt = num;
			readSite.Cave = BuildCave(readSite);
			num += readSite.Cave.Length;
			readSite.Hook = new byte[readSite.Len];
			readSite.Hook[0] = 233;
			Array.Copy(BitConverter.GetBytes(readSite.CaveAt - (readSite.At + 5)), 0, readSite.Hook, 1, 4);
			for (int j = 5; j < readSite.Len; j++)
			{
				readSite.Hook[j] = 144;
			}
		}
		if (num >= 2928640)
		{
			throw new InvalidDataException("코드 동굴이 섹션을 넘습니다.");
		}
		return array;
	}

	private static CaveAsm NewCave(ReadSite h)
	{
		CaveAsm caveAsm = new CaveAsm();
		caveAsm.At = h.CaveAt;
		return caveAsm;
	}

	private static byte[] BuildCave(ReadSite h)
	{
		CaveAsm caveAsm = NewCave(h);
		if (h.Kind == "mid")
		{
			caveAsm.J8(117, "go");
			caveAsm.CmpMenu();
			caveAsm.J8(117, "go");
			caveAsm.J(h.Skip);
			caveAsm.Mark("go");
			caveAsm.J(h.Fall);
		}
		else if (h.Kind == "cut" || h.Kind == "block")
		{
			caveAsm.Bytes(128, 190, 176, 1, 0, 0, 0);
			caveAsm.J8(117, "go");
			caveAsm.CmpMenu();
			caveAsm.J8(117, "go");
			caveAsm.J(h.Skip);
			caveAsm.Mark("go");
			caveAsm.J(h.Fall);
		}
		else if (h.Kind == "e0")
		{
			caveAsm.Bytes(131, 248, 2);
			caveAsm.J8(116, "go");
			caveAsm.Bytes(133, 192);
			caveAsm.J8(116, "go");
			caveAsm.CmpMenu();
			caveAsm.J8(117, "go");
			caveAsm.J(h.Skip);
			caveAsm.Mark("go");
			caveAsm.J(h.Fall);
		}
		else if (h.Kind == "inner")
		{
			caveAsm.CmpMenu();
			caveAsm.J8(117, "go");
			caveAsm.Bytes(128, 190, 0, 1, 0, 0, 0);
			caveAsm.J8(117, "go");
			caveAsm.J(h.Skip);
			caveAsm.Mark("go");
			caveAsm.J(h.Fall);
		}
		else if (h.Kind == "cool")
		{
			caveAsm.Bytes(246, 196, 5);
			caveAsm.J8(123, "maybe");
			caveAsm.J(h.Fall);
			caveAsm.Mark("maybe");
			caveAsm.CmpMenu();
			caveAsm.J8(116, "fail");
			caveAsm.J(h.Fall);
			caveAsm.Mark("fail");
			caveAsm.J(h.Skip);
		}
		else if (h.Kind == "vis")
		{
			caveAsm.Bytes(132, 192);
			caveAsm.J8(116, "do");
			caveAsm.CmpMenu();
			caveAsm.J8(116, "skip");
			caveAsm.Mark("do");
			caveAsm.Bytes(139, 142, 220, 0, 0, 0, 133, 201);
			caveAsm.J8(116, "skip");
			caveAsm.J(h.Fall);
			caveAsm.Mark("skip");
			caveAsm.J(h.Skip);
		}
		else if (h.Kind == "ctor")
		{
			caveAsm.CmpMenu();
			caveAsm.J8(116, "keep");
			caveAsm.Bytes(198, 134, 176, 1, 0, 0, 1);
			caveAsm.J(h.Fall);
			caveAsm.Mark("keep");
			caveAsm.Bytes(136, 134, 176, 1, 0, 0);
			caveAsm.J(h.Fall);
		}
		else if (h.Kind == "setne")
		{
			caveAsm.CmpMenu();
			caveAsm.J8(116, "keep");
			caveAsm.Bytes(176, 1);
			caveAsm.Mark("keep");
			caveAsm.Bytes(136, 129, 176, 1, 0, 0);
			caveAsm.J(h.Fall);
		}
		else
		{
			if (!(h.Kind == "set"))
			{
				throw new InvalidDataException(h.Kind);
			}
			caveAsm.Bytes(138, 68, 36, 4);
			caveAsm.CmpMenu();
			caveAsm.J8(116, "keep");
			caveAsm.Bytes(176, 1);
			caveAsm.Mark("keep");
			caveAsm.Bytes(136, 129, 176, 1, 0, 0, 194, 4, 0);
		}
		return caveAsm.Build();
	}

	private static bool CaveGoes(ReadSite h, int target)
	{
		if (target == 0)
		{
			return true;
		}
		for (int i = 0; i + 5 <= h.Cave.Length; i++)
		{
			if (h.Cave[i] == 233 && h.CaveAt + i + 5 + BitConverter.ToInt32(h.Cave, i + 1) == target)
			{
				return true;
			}
		}
		return false;
	}

	private static bool LimbCodeInstalled()
	{
		byte[] array = File.ReadAllBytes(DllPath);
		ReadSite[] array2 = BuildReads();
		foreach (ReadSite readSite in array2)
		{
			if (!Same(array, readSite.At, readSite.Hook) || !Same(array, readSite.CaveAt, readSite.Cave))
			{
				return false;
			}
		}
		return array[VetoSite[0]] == VetoOn[0] && array[VetoSite[1]] == VetoOn[2];
	}

	private static void PatchLimbCode(bool enable)
	{
		string dllPath = DllPath;
		if (!File.Exists(dllPath))
		{
			throw new IOException("엔진 DLL이 없습니다.");
		}
		BackupDll();
		byte[] array = File.ReadAllBytes(dllPath);
		ReadSite[] array2 = BuildReads();
		ReadSite[] array3 = array2;
		foreach (ReadSite readSite in array3)
		{
			bool flag = Same(array, readSite.At, readSite.Orig);
			bool flag2 = readSite.Legacy != null && Same(array, readSite.At, readSite.Legacy);
			bool flag3 = Same(array, readSite.At, readSite.Hook);
			if (!flag && !flag2 && !flag3)
			{
				throw new InvalidDataException("혈흔 판정 코드가 예상과 다릅니다. 패치를 중단했습니다.");
			}
		}
		if (!GateInstalled(array) && !GateOriginal(array))
		{
			throw new InvalidDataException("피격 판정 코드가 예상과 다릅니다. 패치를 중단했습니다.");
		}
		bool flag4 = Same(array, 836144, FpsHookBytes());
		using (FileStream fileStream = new FileStream(dllPath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
		{
			int num = TextVSizeOffset(ReadHeader(fileStream));
			fileStream.Position = num;
			int num2 = ReadInt(fileStream);
			if (num2 != 2923930 && num2 != 2924544)
			{
				throw new InvalidDataException("코드 섹션 크기가 예상과 다릅니다.");
			}
			for (int j = 0; j < GateSite.Length; j++)
			{
				if (j != 1 || array[1306854] != 233)
				{
					byte[] array4 = OriginalGate(array, j);
					fileStream.Position = GateSite[j];
					fileStream.Write(array4, 0, array4.Length);
				}
			}
			if (enable)
			{
				if (num2 != 2924544)
				{
					WriteInt(fileStream, num, 2924544);
				}
				array3 = array2;
				foreach (ReadSite readSite in array3)
				{
					fileStream.Position = readSite.CaveAt;
					fileStream.Write(readSite.Cave, 0, readSite.Cave.Length);
					fileStream.Position = readSite.At;
					fileStream.Write(readSite.Hook, 0, readSite.Hook.Length);
				}
				for (int j = 0; j < VetoSite.Length; j++)
				{
					fileStream.Position = VetoSite[j];
					fileStream.WriteByte(VetoOn[j * 2]);
					fileStream.WriteByte(VetoOn[j * 2 + 1]);
				}
			}
			else
			{
				array3 = array2;
				foreach (ReadSite readSite in array3)
				{
					fileStream.Position = readSite.At;
					fileStream.Write(readSite.Orig, 0, readSite.Orig.Length);
				}
				for (int j = 0; j < VetoSite.Length; j++)
				{
					fileStream.Position = VetoSite[j];
					fileStream.WriteByte(VetoOrig[j * 2]);
					fileStream.WriteByte(VetoOrig[j * 2 + 1]);
				}
				if (!flag4 && num2 == 2924544)
				{
					WriteInt(fileStream, num, 2923930);
				}
			}
		}
	}

	public static void RestoreHitEntries()
	{
		string dllPath = DllPath;
		BackupDll();
		byte[] file = File.ReadAllBytes(dllPath);
		if (!GateInstalled(file) && !GateOriginal(file))
		{
			throw new InvalidDataException("피격 판정 코드가 예상과 다릅니다.");
		}
		using (FileStream fileStream = new FileStream(dllPath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
		{
			for (int i = 0; i < GateSite.Length; i++)
			{
				byte[] array = OriginalGate(file, i);
				fileStream.Position = GateSite[i];
				fileStream.Write(array, 0, array.Length);
			}
		}
	}

	private static byte[] OriginalGate(byte[] file, int i)
	{
		if (file[GateSite[i]] == 15)
		{
			byte[] array = new byte[6];
			Array.Copy(file, GateSite[i], array, 0, 6);
			return array;
		}
		int value = GateEnd[i] - (GateSite[i] + 6);
		byte[] array2 = new byte[6] { 15, 132, 0, 0, 0, 0 };
		Array.Copy(BitConverter.GetBytes(value), 0, array2, 2, 4);
		return array2;
	}

	public static bool LimbInstalled()
	{
		string path = Path.Combine("C:\\Program Files (x86)\\Activision Value\\Soldier of Fortune Payback", "Scripts\\bullets_categories.def");
		if (!File.Exists(path) || !File.ReadAllText(path).Contains("limb hits sever on the first bullet"))
		{
			return false;
		}
		return LimbCodeInstalled();
	}

	public static void PatchLimb(bool enable)
	{
		PatchLimbCode(enable);
		if (enable)
		{
			WritePack("limb", LimbPack);
			return;
		}
		string[] limbPack = LimbPack;
		foreach (string text in limbPack)
		{
			string path = Path.Combine("C:\\Program Files (x86)\\Activision Value\\Soldier of Fortune Payback", text);
			if (File.Exists(path))
			{
				if (text.EndsWith("bullets_categories.def") && !File.ReadAllText(path).Contains("limb hits sever on the first bullet"))
				{
					throw new IOException(text + " 이 이 프로그램 것이 아니라서 지우지 않았습니다.");
				}
				File.Delete(path);
			}
		}
	}

	public static bool WeaponListInstalled()
	{
		string text = File.ReadAllText(WeaponsPath);
		if (text.Contains("\t//file = \"models\\weapons\\kel_tec_rfb\\kel_tec_rfb.def\"; // handheld M2 stalls the map load"))
		{
			return true;
		}
		if (text.Contains("\tfile = \"models\\weapons\\kel_tec_rfb\\kel_tec_rfb.def\"; // browning_m2_handheld using rfb's filenames"))
		{
			return false;
		}
		throw new InvalidDataException("무기 목록에서 M2 줄을 찾지 못했습니다.");
	}

	public static void PatchWeaponList(bool enable)
	{
		string weaponsPath = WeaponsPath;
		string text = File.ReadAllText(weaponsPath);
		string text2 = (enable ? "\tfile = \"models\\weapons\\kel_tec_rfb\\kel_tec_rfb.def\"; // browning_m2_handheld using rfb's filenames" : "\t//file = \"models\\weapons\\kel_tec_rfb\\kel_tec_rfb.def\"; // handheld M2 stalls the map load");
		string text3 = (enable ? "\t//file = \"models\\weapons\\kel_tec_rfb\\kel_tec_rfb.def\"; // handheld M2 stalls the map load" : "\tfile = \"models\\weapons\\kel_tec_rfb\\kel_tec_rfb.def\"; // browning_m2_handheld using rfb's filenames");
		if (!text.Contains(text3))
		{
			if (!text.Contains(text2))
			{
				throw new InvalidDataException("무기 목록에서 M2 줄을 찾지 못했습니다.");
			}
			File.WriteAllText(weaponsPath, text.Replace(text2, text3), Encoding.ASCII);
		}
	}

	private static bool OldHooked(byte[] file, int at)
	{
		return false;
	}

	private static bool GoreJump(byte[] file, GoreSite h)
	{
		if (h.At < 0 || h.At + h.Len > file.Length || file[h.At] != 233)
		{
			return false;
		}
		for (int i = 5; i < h.Len; i++)
		{
			if (file[h.At + i] != 144)
			{
				return false;
			}
		}
		return true;
	}

	private static void Add(List<byte> b, params byte[] add)
	{
		b.AddRange(add);
	}

	private static void Jmp(List<byte> b, int cave, int target)
	{
		b.Add(233);
		b.AddRange(BitConverter.GetBytes(target - (cave + b.Count + 4)));
	}

	private static void Call(List<byte> b, int cave, int target)
	{
		b.Add(232);
		b.AddRange(BitConverter.GetBytes(target - (cave + b.Count + 4)));
	}

	private static void CmpViolence(List<byte> b)
	{
		Add(b, 128, 61);
		b.AddRange(BitConverter.GetBytes(272409945));
		b.Add(0);
	}

	private static byte[] Finish(List<byte> b)
	{
		return b.ToArray();
	}

	private static byte[] CaveType2(int cave, int resume, int leave, bool loadEdi)
	{
		List<byte> list = new List<byte>();
		CmpViolence(list);
		if (loadEdi)
		{
			Add(list, 139, 125, 8);
		}
		else
		{
			Add(list, 87, 139, 124, 36, 32);
		}
		list.Add(117);
		int count = list.Count;
		list.Add(0);
		Add(list, 131, 127, 4, 2);
		list.Add(15);
		list.Add(132);
		int count2 = list.Count;
		list.AddRange(new byte[4]);
		int count3 = list.Count;
		list[count] = (byte)(count3 - (count + 1));
		Jmp(list, cave, resume);
		int count4 = list.Count;
		int num = cave + count2 + 4;
		byte[] bytes = BitConverter.GetBytes(cave + count4 - num);
		list[count2] = bytes[0];
		list[count2 + 1] = bytes[1];
		list[count2 + 2] = bytes[2];
		list[count2 + 3] = bytes[3];
		Jmp(list, cave, leave);
		return Finish(list);
	}

	private static byte[] CaveDeath(int cave)
	{
		List<byte> list = new List<byte>();
		CmpViolence(list);
		list.Add(15);
		list.Add(132);
		int count = list.Count;
		list.AddRange(new byte[4]);
		Add(list, 139, 68, 36, 12);
		Add(list, 139, 72, 112);
		Add(list, 193, 233, 13);
		Add(list, 246, 193, 1);
		list.Add(15);
		list.Add(132);
		int count2 = list.Count;
		list.AddRange(new byte[4]);
		Add(list, 139, 78, 32);
		Call(list, cave, 1296224);
		Add(list, 132, 192);
		list.Add(15);
		list.Add(133);
		int count3 = list.Count;
		list.AddRange(new byte[4]);
		Add(list, 139, 70, 32);
		Add(list, 139, 136, 0, 1, 0, 0);
		Add(list, 128, 185, 1, 1, 0, 0, 0);
		list.Add(15);
		list.Add(132);
		int count4 = list.Count;
		list.AddRange(new byte[4]);
		Add(list, 139, 128, 224, 0, 0, 0);
		Add(list, 131, 248, 3);
		list.Add(124);
		int count5 = list.Count;
		list.Add(0);
		Add(list, 131, 248, 6);
		list.Add(15);
		list.Add(142);
		int count6 = list.Count;
		list.AddRange(new byte[4]);
		int count7 = list.Count;
		list[count5] = (byte)(count7 - (count5 + 1));
		Add(list, 131, 248, 1);
		list.Add(15);
		list.Add(132);
		int count8 = list.Count;
		list.AddRange(new byte[4]);
		Add(list, 255, 116, 36, 12);
		Add(list, 139, 206);
		Call(list, cave, 1441568);
		Add(list, 95, 94, 194, 4, 0);
		for (int i = 0; i + 3 < list.Count; i++)
		{
			if (list[i] == 131 && list[i + 1] == 196 && list[i + 2] == 4)
			{
				throw new InvalidDataException("사망 고어 호출 뒤 스택 정리가 남아 있습니다.");
			}
		}
		int count9 = list.Count;
		Fix(list, cave, count, count9);
		Fix(list, cave, count2, count9);
		Fix(list, cave, count3, count9);
		Fix(list, cave, count4, count9);
		Fix(list, cave, count6, count9);
		Fix(list, cave, count8, count9);
		Add(list, 139, 68, 36, 12);
		Add(list, 139, 72, 112);
		Add(list, 193, 233, 13);
		Add(list, 246, 193, 1);
		list.Add(116);
		int count10 = list.Count;
		list.Add(0);
		Add(list, 139, 78, 32);
		Call(list, cave, 1296224);
		int count11 = list.Count;
		list[count10] = (byte)(count11 - (count10 + 1));
		Jmp(list, cave, 1445103);
		return Finish(list);
	}

	private static void Fix(List<byte> b, int cave, int at, int target)
	{
		byte[] bytes = BitConverter.GetBytes(cave + target - (cave + at + 4));
		b[at] = bytes[0];
		b[at + 1] = bytes[1];
		b[at + 2] = bytes[2];
		b[at + 3] = bytes[3];
	}

	private static byte[] CaveClearBl(int cave)
	{
		List<byte> list = new List<byte>();
		Add(list, 138, 134, 216, 0, 0, 0);
		Add(list, 132, 192);
		list.Add(116);
		int count = list.Count;
		list.Add(0);
		Add(list, 131, 126, 20, 7);
		list.Add(117);
		int count2 = list.Count;
		list.Add(0);
		CmpViolence(list);
		list.Add(116);
		int count3 = list.Count;
		list.Add(0);
		Add(list, 139, 13);
		list.AddRange(BitConverter.GetBytes(275641272));
		Add(list, 139, 73, 4);
		Add(list, 133, 201);
		list.Add(116);
		int count4 = list.Count;
		list.Add(0);
		Add(list, 59, 203);
		list.Add(117);
		int count5 = list.Count;
		list.Add(0);
		int count6 = list.Count;
		list[count3] = (byte)(count6 - (count3 + 1));
		list[count4] = (byte)(count6 - (count4 + 1));
		Add(list, 50, 219);
		int count7 = list.Count;
		list[count] = (byte)(count7 - (count + 1));
		list[count2] = (byte)(count7 - (count2 + 1));
		list[count5] = (byte)(count7 - (count5 + 1));
		Jmp(list, cave, 1492081);
		return Finish(list);
	}

	private static byte[] CaveBloodFlags(int cave)
	{
		List<byte> list = new List<byte>();
		Add(list, 138, 133, 216, 0, 0, 0);
		Add(list, 132, 192);
		Add(list, 83, 179, 1);
		Add(list, 190, 7, 0, 0, 0);
		list.Add(116);
		int count = list.Count;
		list.Add(0);
		Add(list, 57, 117, 20);
		list.Add(117);
		int count2 = list.Count;
		list.Add(0);
		CmpViolence(list);
		list.Add(116);
		int count3 = list.Count;
		list.Add(0);
		Add(list, 139, 13);
		list.AddRange(BitConverter.GetBytes(275641272));
		Add(list, 139, 73, 4);
		Add(list, 133, 201);
		list.Add(116);
		int count4 = list.Count;
		list.Add(0);
		Add(list, 59, 203);
		list.Add(117);
		int count5 = list.Count;
		list.Add(0);
		int count6 = list.Count;
		list[count3] = (byte)(count6 - (count3 + 1));
		list[count4] = (byte)(count6 - (count4 + 1));
		Add(list, 50, 219);
		int count7 = list.Count;
		list[count] = (byte)(count7 - (count + 1));
		list[count2] = (byte)(count7 - (count2 + 1));
		list[count5] = (byte)(count7 - (count5 + 1));
		Add(list, 132, 192);
		Add(list, 198, 68, 36, 18, 1);
		Add(list, 198, 68, 36, 19, 1);
		list.Add(116);
		int count8 = list.Count;
		list.Add(0);
		Add(list, 57, 117, 20);
		list.Add(117);
		int count9 = list.Count;
		list.Add(0);
		CmpViolence(list);
		list.Add(116);
		int count10 = list.Count;
		list.Add(0);
		Add(list, 139, 13);
		list.AddRange(BitConverter.GetBytes(275641272));
		Add(list, 139, 73, 4);
		Add(list, 133, 201);
		list.Add(116);
		int count11 = list.Count;
		list.Add(0);
		Add(list, 59, 203);
		list.Add(117);
		int count12 = list.Count;
		list.Add(0);
		int count13 = list.Count;
		list[count10] = (byte)(count13 - (count10 + 1));
		list[count11] = (byte)(count13 - (count11 + 1));
		Add(list, 198, 68, 36, 18, 0);
		int count14 = list.Count;
		list[count8] = (byte)(count14 - (count8 + 1));
		list[count9] = (byte)(count14 - (count9 + 1));
		list[count12] = (byte)(count14 - (count12 + 1));
		CmpViolence(list);
		list.Add(117);
		int count15 = list.Count;
		list.Add(0);
		Add(list, 57, 117, 20);
		list.Add(117);
		int count16 = list.Count;
		list.Add(0);
		Add(list, 198, 68, 36, 19, 0);
		int count17 = list.Count;
		list[count15] = (byte)(count17 - (count15 + 1));
		list[count16] = (byte)(count17 - (count16 + 1));
		Jmp(list, cave, 1495224);
		return Finish(list);
	}

	private static byte[] CaveSlotCall(int cave)
	{
		List<byte> list = new List<byte>();
		CmpViolence(list);
		list.Add(117);
		int count = list.Count;
		list.Add(0);
		Add(list, 128, 190, 216, 0, 0, 0, 0);
		list.Add(116);
		int count2 = list.Count;
		list.Add(0);
		Add(list, 131, 126, 20, 7);
		list.Add(116);
		int count3 = list.Count;
		list.Add(0);
		int count4 = list.Count;
		list[count] = (byte)(count4 - (count + 1));
		list[count2] = (byte)(count4 - (count2 + 1));
		Add(list, 87, 139, 206);
		Call(list, cave, 1493168);
		int count5 = list.Count;
		list[count3] = (byte)(count5 - (count3 + 1));
		Jmp(list, cave, 1496000);
		return Finish(list);
	}

	private static GoreSite[] BuildGore()
	{
		GoreSite[] array = new GoreSite[6]
		{
			new GoreSite
			{
				At = 1306854,
				Len = 17,
				Orig = new byte[17]
				{
					139, 125, 8, 184, 2, 0, 0, 0, 57, 71,
					4, 15, 132, 93, 3, 0, 0
				}
			},
			new GoreSite
			{
				At = 1494983,
				Len = 19,
				Orig = new byte[19]
				{
					87, 139, 124, 36, 32, 186, 2, 0, 0, 0,
					57, 87, 4, 15, 132, 192, 2, 0, 0
				}
			},
			new GoreSite
			{
				At = 1445080,
				Len = 23,
				Orig = new byte[23]
				{
					139, 68, 36, 12, 139, 72, 112, 193, 233, 13,
					246, 193, 1, 116, 8, 139, 78, 32, 232, 113,
					186, 253, 255
				}
			},
			new GoreSite
			{
				At = 1492063,
				Len = 18,
				Orig = new byte[18]
				{
					138, 134, 216, 0, 0, 0, 132, 192, 116, 8,
					131, 126, 20, 7, 117, 2, 50, 219
				}
			},
			new GoreSite
			{
				At = 1495165,
				Len = 59,
				Orig = new byte[59]
				{
					138, 133, 216, 0, 0, 0, 132, 192, 83, 179,
					1, 190, 7, 0, 0, 0, 116, 7, 57, 117,
					20, 117, 2, 50, 219, 132, 192, 198, 68, 36,
					18, 1, 198, 68, 36, 19, 1, 116, 10, 57,
					117, 20, 117, 15, 198, 68, 36, 18, 0, 57,
					117, 20, 117, 5, 198, 68, 36, 19, 0
				}
			},
			new GoreSite
			{
				At = 1495977,
				Len = 23,
				Orig = new byte[23]
				{
					128, 190, 216, 0, 0, 0, 0, 116, 6, 131,
					126, 20, 7, 116, 8, 87, 139, 206, 232, 240,
					244, 255, 255
				}
			}
		};
		int num = 2928080;
		for (int i = 0; i < array.Length; i++)
		{
			array[i].CaveAt = num;
			switch (i)
			{
			case 0:
				array[i].Cave = CaveType2(num, 1306871, 1307732, true);
				break;
			case 1:
				array[i].Cave = CaveType2(num, 1495002, 1495706, false);
				break;
			case 2:
				array[i].Cave = CaveDeath(num);
				break;
			case 3:
				array[i].Cave = CaveClearBl(num);
				break;
			case 4:
				array[i].Cave = CaveBloodFlags(num);
				break;
			default:
				array[i].Cave = CaveSlotCall(num);
				break;
			}
			num += array[i].Cave.Length;
			array[i].Hook = new byte[array[i].Len];
			array[i].Hook[0] = 233;
			Array.Copy(BitConverter.GetBytes(array[i].CaveAt - (array[i].At + 5)), 0, array[i].Hook, 1, 4);
			for (int j = 5; j < array[i].Len; j++)
			{
				array[i].Hook[j] = 144;
			}
		}
		if (num >= 2928640)
		{
			throw new InvalidDataException("고어 코드 공간이 부족합니다.");
		}
		return array;
	}

	private static bool GoreCodeInstalled()
	{
		byte[] array = File.ReadAllBytes(DllPath);
		GoreSite[] array2 = BuildGore();
		foreach (GoreSite goreSite in array2)
		{
			if (!Same(array, goreSite.At, goreSite.Hook) || !Same(array, goreSite.CaveAt, goreSite.Cave))
			{
				return false;
			}
		}
		return array[VetoSite[0]] == VetoOn[0] && array[VetoSite[1]] == VetoOn[2] && LimbHookInstalled(array);
	}

	private static bool GoreFilesInstalled()
	{
		string path = Path.Combine("C:\\Program Files (x86)\\Activision Value\\Soldier of Fortune Payback", "Propsets\\body.def");
		return File.Exists(path) && File.ReadAllText(path).Contains("payback-trainer gore");
	}

	private static bool GoreInstalled()
	{
		return GoreCodeInstalled() && GoreFilesInstalled();
	}

	private static void RestoreOldReads(byte[] file, FileStream fs)
	{
		ReadSite[] array = BuildReads();
		foreach (ReadSite readSite in array)
		{
			if (Same(file, readSite.At, readSite.Hook) || (readSite.Legacy != null && Same(file, readSite.At, readSite.Legacy)))
			{
				fs.Position = readSite.At;
				fs.Write(readSite.Orig, 0, readSite.Orig.Length);
			}
		}
	}

	private static bool Type2Damaged(byte[] file, GoreSite h)
	{
		if (h.At != 1306854 || h.Hook == null)
		{
			return false;
		}
		for (int i = 0; i < 11; i++)
		{
			if (file[h.At + i] != h.Hook[i])
			{
				return false;
			}
		}
		return Same(file, 1306865, new byte[6] { 15, 132, 93, 3, 0, 0 });
	}

	private static bool LimbHookInstalled(byte[] file)
	{
		return file[1450483] == 233 && BitConverter.ToInt32(file, 1450484) == 5996040;
	}

	private static int LimbRawOffset(byte[] file)
	{
		int num = BitConverter.ToInt32(file, 60);
		int num2 = BitConverter.ToUInt16(file, num + 6);
		int num3 = BitConverter.ToUInt16(file, num + 20);
		int num4 = num + 24 + num3;
		for (int i = 0; i < num2; i++)
		{
			int num5 = num4 + i * 40;
			if (file[num5] == 46 && file[num5 + 1] == 108 && file[num5 + 2] == 105)
			{
				return BitConverter.ToInt32(file, num5 + 20);
			}
		}
		throw new InvalidDataException("절단 코드 구역이 없습니다.");
	}

	private static void EnsureLimbSection()
	{
		byte[] array = File.ReadAllBytes(DllPath);
		int num = BitConverter.ToInt32(array, 60);
		int num2 = BitConverter.ToUInt16(array, num + 6);
		int num3 = BitConverter.ToUInt16(array, num + 20);
		int num4 = num + 24 + num3;
		for (int i = 0; i < num2; i++)
		{
			int num5 = num4 + i * 40;
			if (array[num5] == 46 && array[num5 + 1] == 108 && array[num5 + 2] == 105)
			{
				return;
			}
		}
		int num6 = BitConverter.ToInt32(array, num + 24 + 56);
		if (num6 != 7446528)
		{
			throw new InvalidDataException("엔진 구역 구성이 예상과 다릅니다.");
		}
		int num7 = (array.Length + 4095) & -4096;
		byte[] array2 = new byte[num7 + 4096];
		Array.Copy(array, array2, array.Length);
		int num8 = num4 + num2 * 40;
		if (num8 + 40 > 4096)
		{
			throw new InvalidDataException("엔진 헤더에 절단 구역을 넣을 자리가 없습니다.");
		}
		array2[num8] = 46;
		array2[num8 + 1] = 108;
		array2[num8 + 2] = 105;
		array2[num8 + 3] = 109;
		array2[num8 + 4] = 98;
		Array.Copy(BitConverter.GetBytes(4096), 0, array2, num8 + 8, 4);
		Array.Copy(BitConverter.GetBytes(7446528), 0, array2, num8 + 12, 4);
		Array.Copy(BitConverter.GetBytes(4096), 0, array2, num8 + 16, 4);
		Array.Copy(BitConverter.GetBytes(num7), 0, array2, num8 + 20, 4);
		Array.Copy(BitConverter.GetBytes(1610612768), 0, array2, num8 + 36, 4);
		Array.Copy(BitConverter.GetBytes((short)(num2 + 1)), 0, array2, num + 6, 2);
		Array.Copy(BitConverter.GetBytes(7450624), 0, array2, num + 24 + 56, 4);
		File.WriteAllBytes(DllPath, array2);
	}

	private static void Emit(List<byte> b, params byte[] add)
	{
		b.AddRange(add);
	}

	private static void EmitCall(List<byte> b, int targetRva)
	{
		b.Add(232);
		b.AddRange(BitConverter.GetBytes(targetRva - (7446528 + b.Count + 4)));
	}

	private static void EmitJmp(List<byte> b, int targetRva)
	{
		b.Add(233);
		b.AddRange(BitConverter.GetBytes(targetRva - (7446528 + b.Count + 4)));
	}

	private static int EmitJcc(List<byte> b, byte cc)
	{
		b.Add(15);
		b.Add(cc);
		int count = b.Count;
		b.AddRange(new byte[4]);
		return count;
	}

	private static void EmitFix(List<byte> b, int at, int target)
	{
		byte[] bytes = BitConverter.GetBytes(target - (at + 4));
		b[at] = bytes[0];
		b[at + 1] = bytes[1];
		b[at + 2] = bytes[2];
		b[at + 3] = bytes[3];
	}

	private static byte[] BuildLimbCave()
	{
		List<byte> list = new List<byte>();
		Emit(list, 83, 86, 87, 85, 139, 236, 129, 236, 144, 0, 0, 0);
		Emit(list, 198, 69, 244, 0);
		Emit(list, 199, 69, 248, 0, 0, 0, 0);
		Emit(list, 128, 61, 89, 165, 60, 16, 0);
		int at = EmitJcc(list, 132);
		Emit(list, 128, 125, 32, 0);
		int at2 = EmitJcc(list, 132);
		Emit(list, 139, 69, 48, 139, 72, 32, 255, 181, 228, 0, 0, 0);
		EmitCall(list, 1283408);
		Emit(list, 132, 192);
		int at3 = EmitJcc(list, 132);
		Emit(list, 139, 69, 56, 137, 69, 192, 199, 69, 240, 1, 0, 0, 0);
		Emit(list, 139, 189, 228, 0, 0, 0, 139, 71, 112, 139, 200, 193, 233, 20, 246, 193, 1);
		int at4 = EmitJcc(list, 132);
		Emit(list, 193, 232, 15, 168, 1);
		int at5 = EmitJcc(list, 132);
		int[] array = new int[18]
		{
			275625276, 275625300, 275625284, 275625296, 275625280, 275625292, 275625272, 275625268, 275625288, 275625284,
			275625276, 275625300, 275625296, 275625280, 275625272, 275625268, 275625292, 275625288
		};
		for (int i = 0; i < array.Length; i++)
		{
			Emit(list, 161);
			list.AddRange(BitConverter.GetBytes(array[i]));
			Emit(list, 137, 133);
			list.AddRange(BitConverter.GetBytes(-144 + i * 4));
		}
		Emit(list, 217, 71, 96, 217, 93, 232, 217, 71, 92, 217, 93, 228);
		Emit(list, 217, 69, 232, 217, 69, 228);
		int count = list.Count;
		Emit(list, 221, 5, 0, 0, 0, 0);
		Emit(list, 216, 201, 216, 218, 223, 224, 246, 196, 65);
		int at6 = EmitJcc(list, 133);
		int count2 = list.Count;
		Emit(list, 220, 13, 0, 0, 0, 0);
		Emit(list, 222, 217, 223, 224, 246, 196, 65, 184, 6, 0, 0, 0);
		int at7 = EmitJcc(list, 132);
		Emit(list, 184, 4, 0, 0, 0);
		int count3 = list.Count;
		EmitFix(list, at7, count3);
		Emit(list, 80, 106, 3, 185, 240, 223, 62, 16);
		EmitCall(list, 7824);
		Emit(list, 137, 69, 240, 106, 17, 106, 0, 185, 240, 223, 62, 16);
		EmitCall(list, 7824);
		Emit(list, 137, 69, 236, 51, 246);
		int count4 = list.Count;
		Emit(list, 59, 117, 240);
		int at8 = EmitJcc(list, 141);
		Emit(list, 139, 77, 236, 139, 140, 141, 112, 255, 255, 255, 81);
		Emit(list, 139, 69, 48, 139, 72, 32, 139, 145, 236, 1, 0, 0, 139, 74, 8);
		EmitCall(list, 448560);
		Emit(list, 137, 68, 181, 192, 255, 69, 236, 131, 125, 236, 17, 126, 7, 199, 69, 236, 0, 0, 0, 0);
		Emit(list, 70);
		int count5 = list.Count;
		list.Add(233);
		list.AddRange(BitConverter.GetBytes(count4 - (count5 + 5)));
		int count6 = list.Count;
		EmitFix(list, at8, count6);
		Emit(list, 131, 125, 240, 0);
		int at9 = EmitJcc(list, 133);
		Emit(list, 199, 69, 240, 1, 0, 0, 0);
		int count7 = list.Count;
		list.Add(233);
		int count8 = list.Count;
		list.AddRange(new byte[4]);
		int count9 = list.Count;
		EmitFix(list, at6, count9);
		Emit(list, 221, 217, 221, 216);
		int count10 = list.Count;
		EmitFix(list, at4, count10);
		EmitFix(list, at5, count10);
		EmitFix(list, at9, count10);
		EmitFix(list, count8, count10);
		Emit(list, 199, 69, 248, 0, 0, 0, 0);
		int count11 = list.Count;
		Emit(list, 139, 117, 248, 59, 117, 240);
		int at10 = EmitJcc(list, 141);
		Emit(list, 139, 84, 181, 192, 131, 250, 255);
		int at11 = EmitJcc(list, 132);
		Emit(list, 82, 139, 141, 228, 0, 0, 0);
		EmitCall(list, 1490928);
		Emit(list, 139, 69, 48, 139, 72, 32, 255, 181, 228, 0, 0, 0);
		EmitCall(list, 1283472);
		Emit(list, 132, 192);
		int at12 = EmitJcc(list, 132);
		Emit(list, 198, 69, 244, 1);
		Emit(list, 139, 117, 8);
		int[] array2 = new int[4] { 271485592, 271485580, 271485568, 271485556 };
		int[] array3 = new int[4] { 9, 10, 10, 11 };
		int[] array4 = new int[4];
		for (int j = 0; j < 4; j++)
		{
			Emit(list, 191);
			list.AddRange(BitConverter.GetBytes(array2[j]));
			Emit(list, 139, 117, 8, 185);
			list.AddRange(BitConverter.GetBytes(array3[j]));
			Emit(list, 51, 192, 243, 166);
			array4[j] = EmitJcc(list, 132);
		}
		int count12 = list.Count;
		list.Add(233);
		int count13 = list.Count;
		list.AddRange(new byte[4]);
		int count14 = list.Count;
		for (int j = 0; j < 4; j++)
		{
			EmitFix(list, array4[j], count14);
		}
		Emit(list, 199, 69, 72, 2, 0, 0, 0);
		int count15 = list.Count;
		EmitFix(list, count13, count15);
		int count16 = list.Count;
		EmitFix(list, at12, count16);
		EmitFix(list, at11, count16);
		Emit(list, 255, 69, 248);
		int count17 = list.Count;
		list.Add(233);
		list.AddRange(BitConverter.GetBytes(count11 - (count17 + 5)));
		int count18 = list.Count;
		EmitFix(list, at10, count18);
		Emit(list, 128, 125, 244, 0);
		int at13 = EmitJcc(list, 132);
		Emit(list, 139, 189, 228, 0, 0, 0, 217, 71, 28, 220, 192, 131, 236, 4, 217, 28, 36, 139, 207);
		EmitCall(list, 1490960);
		int count19 = list.Count;
		EmitFix(list, at, count19);
		EmitFix(list, at2, count19);
		EmitFix(list, at3, count19);
		EmitFix(list, at13, count19);
		Emit(list, 139, 229, 93, 95, 94, 91);
		Emit(list, 128, 124, 36, 31, 0);
		int at14 = EmitJcc(list, 132);
		EmitJmp(list, 1450490);
		int count20 = list.Count;
		EmitFix(list, at14, count20);
		EmitJmp(list, 1450533);
		int count21 = list.Count;
		byte[] bytes = BitConverter.GetBytes(0.6);
		byte[] bytes2 = BitConverter.GetBytes(0.4);
		list.AddRange(bytes);
		list.AddRange(bytes2);
		byte[] bytes3 = BitConverter.GetBytes(275881984 + count21);
		byte[] bytes4 = BitConverter.GetBytes(275881984 + count21 + 8);
		list[count + 2] = bytes3[0];
		list[count + 3] = bytes3[1];
		list[count + 4] = bytes3[2];
		list[count + 5] = bytes3[3];
		list[count2 + 2] = bytes4[0];
		list[count2 + 3] = bytes4[1];
		list[count2 + 4] = bytes4[2];
		list[count2 + 5] = bytes4[3];
		if (list.Count > 4096)
		{
			throw new InvalidDataException("절단 코드가 구역을 넘습니다.");
		}
		return list.ToArray();
	}

	private static void PatchGoreCode(bool enable)
	{
		BackupDll();
		byte[] file = File.ReadAllBytes(DllPath);
		GoreSite[] array = BuildGore();
		GoreSite[] array2 = array;
		foreach (GoreSite goreSite in array2)
		{
			if (!Same(file, goreSite.At, goreSite.Orig) && !Same(file, goreSite.At, goreSite.Hook) && !Type2Damaged(file, goreSite) && !GoreJump(file, goreSite))
			{
				throw new InvalidDataException("고어 판정 코드가 예상과 다릅니다. 패치를 중단했습니다.");
			}
		}
		if (!GateOriginal(file))
		{
			throw new InvalidDataException("피격 판정 코드가 예상과 다릅니다. 패치를 중단했습니다.");
		}
		if (!Same(file, 1450483, LimbJoinOrig) && !LimbHookInstalled(file))
		{
			throw new InvalidDataException("절단 판정 코드가 예상과 다릅니다. 패치를 중단했습니다.");
		}
		if (enable)
		{
			EnsureLimbSection();
		}
		file = File.ReadAllBytes(DllPath);
		bool flag = Same(file, 836144, FpsHookBytes());
		using (FileStream fileStream = new FileStream(DllPath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
		{
			RestoreOldReads(file, fileStream);
			int num = TextVSizeOffset(ReadHeader(fileStream));
			fileStream.Position = num;
			int num2 = ReadInt(fileStream);
			if (num2 != 2923930 && num2 != 2924544)
			{
				throw new InvalidDataException("코드 섹션 크기가 예상과 다릅니다.");
			}
			if (enable)
			{
				if (num2 != 2924544)
				{
					WriteInt(fileStream, num, 2924544);
				}
				array2 = array;
				foreach (GoreSite goreSite in array2)
				{
					fileStream.Position = goreSite.CaveAt;
					fileStream.Write(goreSite.Cave, 0, goreSite.Cave.Length);
					fileStream.Position = goreSite.At;
					fileStream.Write(goreSite.Hook, 0, goreSite.Hook.Length);
				}
				for (int j = 0; j < VetoSite.Length; j++)
				{
					fileStream.Position = VetoSite[j];
					fileStream.WriteByte(VetoOn[j * 2]);
					fileStream.WriteByte(VetoOn[j * 2 + 1]);
				}
				byte[] array3 = BuildLimbCave();
				int num3 = LimbRawOffset(file);
				fileStream.Position = num3;
				fileStream.Write(array3, 0, array3.Length);
				fileStream.Position = 1450483L;
				fileStream.WriteByte(233);
				fileStream.Write(BitConverter.GetBytes(5996040), 0, 4);
			}
			else
			{
				array2 = array;
				foreach (GoreSite goreSite in array2)
				{
					fileStream.Position = goreSite.At;
					fileStream.Write(goreSite.Orig, 0, goreSite.Orig.Length);
				}
				fileStream.Position = 1450483L;
				fileStream.Write(LimbJoinOrig, 0, LimbJoinOrig.Length);
				for (int j = 0; j < VetoSite.Length; j++)
				{
					fileStream.Position = VetoSite[j];
					fileStream.WriteByte(VetoOrig[j * 2]);
					fileStream.WriteByte(VetoOrig[j * 2 + 1]);
				}
				if (!flag && num2 == 2924544)
				{
					WriteInt(fileStream, num, 2923930);
				}
			}
		}
	}

	private static void PatchGoreFiles(bool enable)
	{
		if (enable)
		{
			WritePack("gore", GorePack);
		}
		else
		{
			if (!GoreFilesInstalled())
			{
				return;
			}
			string[] gorePack = GorePack;
			foreach (string path in gorePack)
			{
				string path2 = Path.Combine("C:\\Program Files (x86)\\Activision Value\\Soldier of Fortune Payback", path);
				if (File.Exists(path2))
				{
					File.Delete(path2);
				}
			}
		}
	}

	public static void PatchGore(bool enable)
	{
		PatchGoreCode(enable);
		PatchGoreFiles(enable);
	}

	private static bool AllNop(byte[] file, int offset, int length)
	{
		for (int i = 0; i < length; i++)
		{
			if (file[offset + i] != 144)
			{
				return false;
			}
		}
		return true;
	}

	public static bool CorpseInstalled()
	{
		byte[] file = File.ReadAllBytes(DllPath);
		for (int i = 0; i < CorpseOff.Length; i++)
		{
			if (!AllNop(file, CorpseOff[i], CorpseOrig[i].Length))
			{
				return false;
			}
		}
		return true;
	}

	public static void PatchCorpse(bool enable)
	{
		string dllPath = DllPath;
		if (!File.Exists(dllPath))
		{
			throw new IOException("엔진 DLL이 없습니다.");
		}
		BackupDll();
		byte[] file = File.ReadAllBytes(dllPath);
		if (!Same(file, 1434199, SusCall))
		{
			throw new InvalidDataException("문 충돌 코드가 예상과 다릅니다. 패치를 중단했습니다.");
		}
		for (int i = 0; i < CorpseOff.Length; i++)
		{
			byte[] array = CorpseOrig[i];
			if (!Same(file, CorpseOff[i], array) && !AllNop(file, CorpseOff[i], array.Length))
			{
				throw new InvalidDataException("시체 판정 코드가 예상과 다릅니다. 패치를 중단했습니다.");
			}
		}
		using (FileStream fileStream = new FileStream(dllPath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
		{
			for (int i = 0; i < CorpseOff.Length; i++)
			{
				byte[] array = CorpseOrig[i];
				byte[] array2 = (enable ? Nops(array.Length) : array);
				fileStream.Position = CorpseOff[i];
				fileStream.Write(array2, 0, array2.Length);
			}
		}
	}

	private static byte[] Nops(int length)
	{
		byte[] array = new byte[length];
		for (int i = 0; i < length; i++)
		{
			array[i] = 144;
		}
		return array;
	}

	private static int GracePresentEntry()
	{
		BuildGraceCave();
		return gracePresentEntry;
	}

	private static int GraceHurtEntry()
	{
		BuildGraceCave();
		return graceHurtEntry;
	}

	public static bool GraceInstalled()
	{
		byte[] file = File.ReadAllBytes(DllPath);
		return GraceHooked(file, 1262462) && GraceHooked(file, 1297344);
	}

	public static void RefreshGrace()
	{
		if (!File.Exists(DllPath) || !GraceInstalled())
		{
			return;
		}
		byte[] file = File.ReadAllBytes(DllPath);
		byte[] cave = BuildGraceCave();
		int at = GraceRawOffset(file);
		if (at >= 0 && at + cave.Length <= file.Length && Same(file, at, cave))
		{
			return;
		}
		PatchGrace(true);
	}

	public static void PatchGrace(bool enable)
	{
		if (!File.Exists(DllPath))
		{
			throw new IOException("엔진 DLL이 없습니다.");
		}
		BackupDll();
		byte[] file = File.ReadAllBytes(DllPath);
		byte[] array = BuildGraceCave();
		byte[] array2 = GraceHook(1262462, gracePresentEntry);
		byte[] array3 = GraceHook(1297344, graceHurtEntry);
		bool flag = Same(file, 1262462, GracePresentOrig);
		bool flag2 = GraceHooked(file, 1262462);
		bool flag3 = Same(file, 1297344, GraceHurtOrig);
		bool flag4 = GraceHooked(file, 1297344);
		if ((!flag && !flag2) || (!flag3 && !flag4))
		{
			throw new InvalidDataException("로딩 보호 코드가 예상과 다릅니다. 패치를 중단했습니다.");
		}
		if (enable)
		{
			EnsureGraceSection();
		}
		file = File.ReadAllBytes(DllPath);
		int num = GraceRawOffset(file);
		using (FileStream fileStream = new FileStream(DllPath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
		{
			if (enable)
			{
				fileStream.Position = num;
				fileStream.Write(array, 0, array.Length);
				fileStream.Position = 1262462L;
				fileStream.Write(array2, 0, array2.Length);
				fileStream.Position = 1297344L;
				fileStream.Write(array3, 0, array3.Length);
				return;
			}
			if (flag2)
			{
				fileStream.Position = 1262462L;
				fileStream.Write(GracePresentOrig, 0, GracePresentOrig.Length);
			}
			if (flag4)
			{
				fileStream.Position = 1297344L;
				fileStream.Write(GraceHurtOrig, 0, GraceHurtOrig.Length);
			}
		}
	}

	private static bool GraceHooked(byte[] file, int site)
	{
		if (site < 0 || site + 10 > file.Length || file[site] != 233)
		{
			return false;
		}
		for (int i = 5; i < 10; i++)
		{
			if (file[site + i] != 144)
			{
				return false;
			}
		}
		int target = site + 5 + BitConverter.ToInt32(file, site + 1);
		return target >= GraceRva && target < GraceRva + 4096;
	}

	private static byte[] GraceHook(int site, int target)
	{
		byte[] array = new byte[10] { 233, 0, 0, 0, 0, 0, 0, 0, 0, 0 };
		Buffer.BlockCopy(BitConverter.GetBytes(target - (site + 5)), 0, array, 1, 4);
		for (int i = 5; i < array.Length; i++)
		{
			array[i] = 144;
		}
		return array;
	}

	private static int GraceRawOffset(byte[] file)
	{
		int num = BitConverter.ToInt32(file, 60);
		int num2 = BitConverter.ToUInt16(file, num + 6);
		int num3 = BitConverter.ToUInt16(file, num + 20);
		int num4 = num + 24 + num3;
		for (int i = 0; i < num2; i++)
		{
			int num5 = num4 + i * 40;
			if (file[num5] == 46 && file[num5 + 1] == 103 && file[num5 + 2] == 114)
			{
				return BitConverter.ToInt32(file, num5 + 20);
			}
		}
		throw new InvalidDataException("로딩 보호 구역이 없습니다.");
	}

	private static void EnsureGraceSection()
	{
		byte[] array = File.ReadAllBytes(DllPath);
		int num = BitConverter.ToInt32(array, 60);
		int num2 = BitConverter.ToUInt16(array, num + 6);
		int num3 = BitConverter.ToUInt16(array, num + 20);
		int num4 = num + 24 + num3;
		for (int i = 0; i < num2; i++)
		{
			int num5 = num4 + i * 40;
			if (array[num5] == 46 && array[num5 + 1] == 103 && array[num5 + 2] == 114)
			{
				return;
			}
		}
		int num6 = BitConverter.ToInt32(array, num + 24 + 56);
		if (num6 != 7450624)
		{
			throw new InvalidDataException("엔진 이미지 크기가 예상과 다릅니다.");
		}
		int num7 = (array.Length + 4095) & -4096;
		byte[] array2 = new byte[num7 + 4096];
		Array.Copy(array, array2, array.Length);
		int num8 = num4 + num2 * 40;
		if (num8 + 40 > 4096)
		{
			throw new InvalidDataException("엔진 헤더에 로딩 보호 구역을 넣을 자리가 없습니다.");
		}
		array2[num8] = 46;
		array2[num8 + 1] = 103;
		array2[num8 + 2] = 114;
		array2[num8 + 3] = 97;
		array2[num8 + 4] = 99;
		array2[num8 + 5] = 101;
		Array.Copy(BitConverter.GetBytes(4096), 0, array2, num8 + 8, 4);
		Array.Copy(BitConverter.GetBytes(7450624), 0, array2, num8 + 12, 4);
		Array.Copy(BitConverter.GetBytes(4096), 0, array2, num8 + 16, 4);
		Array.Copy(BitConverter.GetBytes(num7), 0, array2, num8 + 20, 4);
		Array.Copy(BitConverter.GetBytes(1610612768), 0, array2, num8 + 36, 4);
		Array.Copy(BitConverter.GetBytes((short)(num2 + 1)), 0, array2, num + 6, 2);
		Array.Copy(BitConverter.GetBytes(7454720), 0, array2, num + 24 + 56, 4);
		File.WriteAllBytes(DllPath, array2);
	}

	private static readonly int[] ViewSite = new int[9] { 639628, 639851, 1108700, 1664909, 1667539, 1667609, 1669928, 844682, 1657774 };

	private static readonly byte[][] ViewOrig = new byte[9][]
	{
		new byte[11] { 15, 191, 134, 244, 0, 0, 0, 137, 68, 36, 16 },
		new byte[11] { 15, 191, 134, 244, 0, 0, 0, 137, 68, 36, 24 },
		new byte[10] { 217, 128, 200, 0, 0, 0, 87, 217, 93, 24 },
		new byte[6] { 217, 135, 152, 0, 0, 0 },
		new byte[6] { 217, 134, 152, 0, 0, 0 },
		new byte[6] { 217, 133, 152, 0, 0, 0 },
		new byte[6] { 217, 133, 152, 0, 0, 0 },
		new byte[6] { 217, 129, 152, 0, 0, 0 },
		new byte[6] { 217, 129, 152, 0, 0, 0 }
	};

	private static readonly int[] ViewReturn = new int[9] { 639639, 639862, 1108710, 1664915, 1667545, 1667615, 1669934, 844688, 1657780 };

	private static int[] ViewEntry = new int[9];

	private static byte[] BuildViewCave()
	{
		GraceCode code = new GraceCode(ViewRva);
		code.B(BitConverter.GetBytes(30f));
		uint thirty = (uint)(0x10000000 + ViewRva);
		for (int i = 0; i < 2; i++)
		{
			ViewEntry[i] = code.Here;
			code.B(15, 191, 134, 244, 0, 0, 0);
			code.B(131, 248, 1);
			int skip = code.Jcc(140);
			code.B(131, 192, 30);
			code.Fix(skip, code.Here);
			code.B(137, 68, 36, (byte)(i == 0 ? 16 : 24));
			code.JmpAbs(ViewReturn[i]);
		}
		ViewEntry[2] = code.Here;
		code.B(217, 128, 200, 0, 0, 0);
		AddThirtyIfPositive(code, thirty);
		code.B(87, 217, 93, 24);
		code.JmpAbs(ViewReturn[2]);
		byte[] fogMod = new byte[6] { 135, 134, 133, 133, 129, 129 };
		for (int j = 0; j < 6; j++)
		{
			ViewEntry[3 + j] = code.Here;
			code.B(217, fogMod[j], 152, 0, 0, 0);
			AddThirtyIfPositive(code, thirty);
			code.JmpAbs(ViewReturn[3 + j]);
		}
		return code.Bytes.ToArray();
	}

	private static void AddThirtyIfPositive(GraceCode code, uint thirty)
	{
		code.B(217, 238);
		code.B(223, 241);
		int skip = code.Jcc(131);
		code.B(216, 5);
		code.D(thirty);
		code.Fix(skip, code.Here);
	}

	private static byte[] ViewHook(int site, int target, int length)
	{
		byte[] array = new byte[length];
		array[0] = 233;
		Buffer.BlockCopy(BitConverter.GetBytes(target - (site + 5)), 0, array, 1, 4);
		for (int i = 5; i < length; i++)
		{
			array[i] = 144;
		}
		return array;
	}

	private static bool ViewHooked(byte[] file, int site, int length)
	{
		if (site < 0 || site + length > file.Length || file[site] != 233)
		{
			return false;
		}
		for (int i = 5; i < length; i++)
		{
			if (file[site + i] != 144)
			{
				return false;
			}
		}
		int target = site + 5 + BitConverter.ToInt32(file, site + 1);
		return target >= ViewRva && target < ViewRva + 4096;
	}

	private static void CheckViewSites(byte[] file)
	{
		for (int i = 0; i < ViewSite.Length; i++)
		{
			if (!Same(file, ViewSite[i], ViewOrig[i]) && !ViewHooked(file, ViewSite[i], ViewOrig[i].Length))
			{
				throw new InvalidDataException("가시거리 코드가 예상과 다릅니다. 패치를 중단했습니다.");
			}
		}
	}

	public static bool ViewInstalled()
	{
		byte[] file = File.ReadAllBytes(DllPath);
		for (int i = 0; i < ViewSite.Length; i++)
		{
			if (!ViewHooked(file, ViewSite[i], ViewOrig[i].Length))
			{
				return false;
			}
		}
		return true;
	}

	public static void RefreshView()
	{
		if (!File.Exists(DllPath) || !ViewInstalled())
		{
			return;
		}
		byte[] file = File.ReadAllBytes(DllPath);
		byte[] cave = BuildViewCave();
		int at = ViewRawOffset(file);
		if (at >= 0 && at + cave.Length <= file.Length && Same(file, at, cave))
		{
			return;
		}
		PatchView(true);
	}

	public static void PatchView(bool enable)
	{
		if (!File.Exists(DllPath))
		{
			throw new IOException("엔진 DLL이 없습니다.");
		}
		BackupDll();
		byte[] file = File.ReadAllBytes(DllPath);
		CheckViewSites(file);
		byte[] cave = BuildViewCave();
		if (enable)
		{
			EnsureLimbSection();
			EnsureGraceSection();
			EnsureViewSection();
		}
		file = File.ReadAllBytes(DllPath);
		using (FileStream fileStream = new FileStream(DllPath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
		{
			if (enable)
			{
				int raw = ViewRawOffset(file);
				if (cave.Length > 4096)
				{
					throw new InvalidDataException("가시거리 코드가 구역을 넘습니다.");
				}
				fileStream.Position = raw;
				fileStream.Write(cave, 0, cave.Length);
				for (int i = 0; i < ViewSite.Length; i++)
				{
					byte[] hook = ViewHook(ViewSite[i], ViewEntry[i], ViewOrig[i].Length);
					fileStream.Position = ViewSite[i];
					fileStream.Write(hook, 0, hook.Length);
				}
				return;
			}
			for (int j = 0; j < ViewSite.Length; j++)
			{
				if (ViewHooked(file, ViewSite[j], ViewOrig[j].Length))
				{
					fileStream.Position = ViewSite[j];
					fileStream.Write(ViewOrig[j], 0, ViewOrig[j].Length);
				}
			}
		}
	}

	private static int ViewRawOffset(byte[] file)
	{
		int num = BitConverter.ToInt32(file, 60);
		int num2 = BitConverter.ToUInt16(file, num + 6);
		int num3 = BitConverter.ToUInt16(file, num + 20);
		int num4 = num + 24 + num3;
		for (int i = 0; i < num2; i++)
		{
			int num5 = num4 + i * 40;
			if (file[num5] == 46 && file[num5 + 1] == 118 && file[num5 + 2] == 105)
			{
				return BitConverter.ToInt32(file, num5 + 20);
			}
		}
		throw new InvalidDataException("가시거리 구역이 없습니다.");
	}

	private static void EnsureViewSection()
	{
		byte[] array = File.ReadAllBytes(DllPath);
		int num = BitConverter.ToInt32(array, 60);
		int num2 = BitConverter.ToUInt16(array, num + 6);
		int num3 = BitConverter.ToUInt16(array, num + 20);
		int num4 = num + 24 + num3;
		for (int i = 0; i < num2; i++)
		{
			int num5 = num4 + i * 40;
			if (array[num5] == 46 && array[num5 + 1] == 118 && array[num5 + 2] == 105)
			{
				return;
			}
		}
		int num6 = BitConverter.ToInt32(array, num + 24 + 56);
		if (num6 != 7454720)
		{
			throw new InvalidDataException("엔진 이미지 크기가 예상과 다릅니다.");
		}
		int num7 = (array.Length + 4095) & -4096;
		byte[] array2 = new byte[num7 + 4096];
		Array.Copy(array, array2, array.Length);
		int num8 = num4 + num2 * 40;
		if (num8 + 40 > 4096)
		{
			throw new InvalidDataException("엔진 헤더에 가시거리 구역을 넣을 자리가 없습니다.");
		}
		array2[num8] = 46;
		array2[num8 + 1] = 118;
		array2[num8 + 2] = 105;
		array2[num8 + 3] = 101;
		array2[num8 + 4] = 119;
		Array.Copy(BitConverter.GetBytes(4096), 0, array2, num8 + 8, 4);
		Array.Copy(BitConverter.GetBytes(ViewRva), 0, array2, num8 + 12, 4);
		Array.Copy(BitConverter.GetBytes(4096), 0, array2, num8 + 16, 4);
		Array.Copy(BitConverter.GetBytes(num7), 0, array2, num8 + 20, 4);
		Array.Copy(BitConverter.GetBytes(1610612768), 0, array2, num8 + 36, 4);
		Array.Copy(BitConverter.GetBytes((short)(num2 + 1)), 0, array2, num + 6, 2);
		Array.Copy(BitConverter.GetBytes(ViewImage), 0, array2, num + 24 + 56, 4);
		File.WriteAllBytes(DllPath, array2);
	}

	private static byte[] BuildGraceCave()
	{
		GraceCode graceCode = new GraceCode(7450624);
		gracePresentEntry = graceCode.Here;
		graceCode.B(96, 156);
		int at = graceCode.Call();
		graceCode.B(132, 192);
		int at2 = graceCode.Jcc(133);
		graceCode.B(131, 61);
		graceCode.D(GraceGodAlpha);
		graceCode.B(0);
		int atSkip = graceCode.Jcc(132);
		graceCode.Fix(at2, graceCode.Here);
		graceCode.B(139, 68, 36, 32, 80);
		int at3 = graceCode.Call();
		graceCode.Fix(atSkip, graceCode.Here);
		graceCode.B(157, 97, 80, 255, 210);
		graceCode.B(131, 134, 84, 2, 0, 0, 1);
		graceCode.JmpAbs(1262472);
		graceHurtEntry = graceCode.Here;
		graceCode.B(86, 139, 241);
		int at4 = graceCode.Call();
		graceCode.B(132, 192);
		int at5 = graceCode.Jcc(132);
		graceCode.B(94, 194, 4, 0);
		graceCode.Fix(at5, graceCode.Here);
		graceCode.B(128, 190, 250, 0, 0, 0, 0);
		graceCode.JmpAbs(1297354);
		int here = graceCode.Here;
		graceCode.B(161);
		graceCode.D(275568328u);
		graceCode.B(133, 192);
		int at6 = graceCode.Jcc(132);
		graceCode.B(59, 176, 80, 2, 0, 0);
		int at7 = graceCode.Jcc(133);
		graceCode.B(131, 61);
		graceCode.D(GraceGodFlag);
		graceCode.B(0);
		int godOn = graceCode.Jcc(133);
		int at8 = graceCode.Call();
		graceCode.B(195);
		int godYes = graceCode.Here;
		graceCode.Fix(godOn, godYes);
		graceCode.B(176, 1, 195);
		int here2 = graceCode.Here;
		graceCode.Fix(at6, here2);
		graceCode.Fix(at7, here2);
		graceCode.B(50, 192, 195);
		int here3 = graceCode.Here;
		int at9 = graceCode.Call();
		graceCode.B(161);
		graceCode.D(275655940u);
		graceCode.B(133, 192);
		int at10 = graceCode.Jcc(132);
		graceCode.B(80);
		graceCode.B(255, 21);
		graceCode.D(271365044u);
		graceCode.B(89, 43, 193, 61);
		graceCode.D(5000u);
		int at11 = graceCode.Jcc(131);
		graceCode.B(176, 1, 195);
		int here4 = graceCode.Here;
		graceCode.Fix(at10, here4);
		graceCode.Fix(at11, here4);
		graceCode.B(50, 192, 195);
		int here5 = graceCode.Here;
		graceCode.B(83, 86);
		graceCode.B(139, 13);
		graceCode.D(275641328u);
		graceCode.B(133, 201);
		int at12 = graceCode.Jcc(132);
		graceCode.B(139, 65, 116, 133, 192);
		int at13 = graceCode.Jcc(132);
		graceCode.B(139, 64, 4, 133, 192);
		int atName = graceCode.Jcc(132);
		graceCode.B(129, 56);
		graceCode.D(0x64616F6Cu);
		int atLoad = graceCode.Jcc(133);
		graceCode.B(129, 120, 4);
		graceCode.D(0x00676E69u);
		int atLoading = graceCode.Jcc(132);
		graceCode.B(129, 120, 4);
		graceCode.D(0x32676E69u);
		int atLoad2 = graceCode.Jcc(133);
		graceCode.B(128, 120, 8, 0);
		int atLoad2End = graceCode.Jcc(133);
		graceCode.Fix(atLoading, graceCode.Here);
		graceCode.ClearGrace();
		int at15 = graceCode.Jmp();
		int here6 = graceCode.Here;
		graceCode.Fix(at12, here6);
		graceCode.Fix(at13, here6);
		graceCode.Fix(atName, here6);
		graceCode.Fix(atLoad, here6);
		graceCode.Fix(atLoad2, here6);
		graceCode.Fix(atLoad2End, here6);
		graceCode.B(161);
		graceCode.D(275568328u);
		graceCode.B(133, 192);
		int at16 = graceCode.Jcc(132);
		graceCode.B(139, 176, 80, 2, 0, 0, 133, 246);
		int at17 = graceCode.Jcc(132);
		graceCode.B(59, 53);
		graceCode.D(275655936u);
		int at18 = graceCode.Jcc(132);
		graceCode.B(137, 53);
		graceCode.D(275655936u);
		graceCode.B(255, 21);
		graceCode.D(271365044u);
		graceCode.B(163);
		graceCode.D(275655940u);
		int at19 = graceCode.Jmp();
		graceCode.Fix(at18, graceCode.Here);
		graceCode.B(131, 61);
		graceCode.D(275655940u);
		byte[] add = new byte[1];
		graceCode.B(add);
		int at20 = graceCode.Jcc(133);
		graceCode.B(255, 21);
		graceCode.D(271365044u);
		graceCode.B(163);
		graceCode.D(275655940u);
		graceCode.Fix(at20, graceCode.Here);
		int at21 = graceCode.Jmp();
		int here7 = graceCode.Here;
		graceCode.Fix(at16, here7);
		graceCode.Fix(at17, here7);
		graceCode.ClearGrace();
		int here8 = graceCode.Here;
		graceCode.Fix(at15, here8);
		graceCode.Fix(at19, here8);
		graceCode.Fix(at21, here8);
		graceCode.B(94, 91, 195);
		int here9 = graceCode.Here;
		EmitGraceDraw(graceCode, here3);
		graceCode.Fix(at, here3);
		graceCode.Fix(at3, here9);
		graceCode.Fix(at4, here);
		graceCode.Fix(at8, here3);
		graceCode.Fix(at9, here5);
		if (graceCode.Bytes.Count > 4096)
		{
			throw new InvalidDataException("로딩 보호 코드가 구역을 넘습니다.");
		}
		return graceCode.Bytes.ToArray();
	}

	private const int VignetteSegments = 96;
	private const int VignetteBands = 8;
	private const int VignetteMaxAlpha = 24;
	private const double VignetteCoverage = 0.40;
	// The inner polygon occupies N * sin(2π/N) * r² / 8 of any viewport.
	private static readonly double VignetteClearRadius = Math.Sqrt(
		8 * (1 - VignetteCoverage) / (VignetteSegments * Math.Sin(2 * Math.PI / VignetteSegments)));
	private const int VignetteBuffer = 2 * (VignetteSegments + 1) * 20;
	private const int VignetteFrame = VignetteBuffer + 80;

	private static void EmitVignetteMesh(GraceCode c)
	{
		// Viewport at EBP-48. Pixel centers in D3D9 are at integer coordinates.
		c.B(0xC7, 0x45, 0xBC); c.D(0x3F000000);
		for (int axis = 0; axis < 2; axis++)
		{
			c.B(0xDB, 0x45, (byte)(216 + 4 * axis)); // width / height
			c.B(0xD8, 0x4D, 0xBC);
			c.B(0xD9, 0x55, (byte)(204 - 4 * axis)); // half extent
			c.B(0xDA, 0x45, (byte)(208 + 4 * axis)); // add viewport origin
			c.B(0xD8, 0x65, 0xBC);
			c.B(0xD9, 0x5D, (byte)(196 - 4 * axis));
		}

		// Compute the profile and angular samples once at patch time. Call over
		// the table so the return address gives its position without relocation.
		int skipTable = c.Call();
		int bands = VignetteBands;
		for (int i = 0; i <= bands; i++)
		{
			double t = (double)i / bands;
			c.B(BitConverter.GetBytes((float)t));
			c.D((uint)Math.Round(VignetteMaxAlpha * t * 256.0 / 160));
		}
		for (int i = 0; i <= VignetteSegments; i++)
		{
			double angle = 2 * Math.PI * (i % VignetteSegments) / VignetteSegments;
			double x = Math.Cos(angle), y = Math.Sin(angle);
			// End each ray exactly on the viewport, including all four corners.
			// No flat outer band: every ray fades across its full available width.
			double span = 1.0 / Math.Max(Math.Abs(x), Math.Abs(y)) - VignetteClearRadius;
			c.B(BitConverter.GetBytes((float)(x * VignetteClearRadius)));
			c.B(BitConverter.GetBytes((float)(y * VignetteClearRadius)));
			c.B(BitConverter.GetBytes((float)(x * span)));
			c.B(BitConverter.GetBytes((float)(y * span)));
		}
		c.Fix(skipTable, c.Here);
		c.B(0x5E, 0x8D, 0x86); c.D((uint)((bands + 1) * 8));
		c.B(0x89, 0x45, 0xB8);
		c.B(0xC7, 0x45, 0xB4); c.D((uint)bands);
		int band = c.Here;
		c.B(0x8B, 0x4D, 0xB8, 0x8B, 0xFC); // ECX = angles, EDI = vertex buffer at ESP
		c.B(0xBA); c.D(VignetteSegments + 1);
		int sample = c.Here;
		c.VignetteVertex(0, 0);
		c.VignetteVertex(8, 20);
		c.B(0x83, 0xC1, 16, 0x83, 0xC7, 40, 0x4A);
		c.Fix(c.Jcc(0x85), sample);

		// One closed triangle strip per band, no overlapping screen rectangles.
		c.B(0x8B, 0xC4, 0x6A, 20, 0x50, 0x68); c.D(VignetteSegments * 2);
		c.B(0x6A, 5, 0x53, 0x8B, 3, 0xFF, 0x90); c.D(0x14C);
		c.B(0x83, 0xC6, 8, 0xFF, 0x4D, 0xB4);
		c.Fix(c.Jcc(0x85), band);
	}

	private static void EmitGraceDraw(GraceCode c, int graceActive)
	{
		c.B(85, 139, 236, 83, 86, 87);
		c.B(129, 236); c.D(VignetteFrame);
		c.B(139, 93, 8, 133, 219);
		int at = c.Jcc(132);
		int callActive = c.Call();
		c.Fix(callActive, graceActive);
		c.B(132, 192);
		int toFull = c.Jcc(133);
		c.B(161);
		c.D(GraceGodAlpha);
		c.B(61, 160, 0, 0, 0);
		int clamped = c.Jcc(134);
		c.B(184, 160, 0, 0, 0);
		c.Fix(clamped, c.Here);
		int toStore = c.Jmp();
		c.Fix(toFull, c.Here);
		c.B(184, 160, 0, 0, 0);
		c.Fix(toStore, c.Here);
		c.B(0x89, 0x45, 0xEC); // fade, EBP-20
		c.B(0x8D, 0x45, 0xD0, 80, 83);
		c.B(139, 3, 255, 144, 192, 0, 0, 0);
		c.B(133, 192);
		int at2 = c.Jcc(136);
		// The game has already called EndScene before its Present call.
		c.B(0x53, 0x8B, 3, 0xFF, 0x90); c.D(0xA4); // BeginScene
		c.B(0x85, 0xC0);
		int noScene = c.Jcc(0x88);
		// CreateStateBlock(D3DSBT_ALL) captures shaders, texture stages, streams
		// and render states. If capture fails, leave the game's state untouched.
		c.B(0x8D, 0x45, 0xF0, 0x50, 0x6A, 1, 0x53, 0x8B, 3, 0xFF, 0x90); c.D(0xEC);
		c.B(0x85, 0xC0);
		int noState = c.Jcc(0x88);
		c.B(0x83, 0x7D, 0xF0, 0);
		int nullState = c.Jcc(0x84);
		EmitOverlayStates(c);
		EmitVignetteMesh(c);
		EmitRestoreOverlay(c);
		c.Fix(noState, c.Here);
		c.Fix(nullState, c.Here);
		c.B(0x53, 0x8B, 3, 0xFF, 0x90); c.D(0xA8); // EndScene
		int here = c.Here;
		c.Fix(at, here);
		c.Fix(at2, here);
		c.Fix(noScene, here);
		c.B(129, 196); c.D(VignetteFrame);
		c.B(95, 94, 91, 93, 194, 4, 0);
	}

	private static void EmitOverlayStates(GraceCode c)
	{
		c.B(0x6A, 0, 0x53, 0x8B, 3, 0xFF, 0x90); c.D(0x170); // SetVertexShader(NULL)
		c.B(0x6A, 0, 0x53, 0x8B, 3, 0xFF, 0x90); c.D(0x1AC); // SetPixelShader(NULL)
		c.SetState(7, 0);
		c.SetState(8, 3);
		c.SetState(9, 2);
		c.SetState(14, 0);
		c.SetState(15, 0);
		c.SetState(19, 5);   // SRCALPHA
		c.SetState(20, 6);   // INVSRCALPHA
		c.SetState(22, 1);
		c.SetState(27, 1);
		c.SetState(28, 0);
		c.SetState(52, 0);
		c.SetState(137, 0);
		c.SetState(152, 0);
		c.SetState(168, 7);  // RGB only
		c.SetState(171, 1);  // ADD
		c.SetState(174, 0);
		c.SetState(206, 0);
		c.B(106, 0, 106, 0, 83);
		c.B(139, 3, 255, 144, 4, 1, 0, 0);
		c.SetStage(0, 1, 2); // select diffuse RGB directly
		c.SetStage(0, 2, 0);
		c.SetStage(0, 4, 2); // select diffuse alpha directly
		c.SetStage(0, 5, 0);
		c.SetStage(0, 28, 1); // D3DTSS_RESULTARG = CURRENT
		c.SetStage(1, 1, 1); // disable later stages
		c.B(104, 68, 0, 0, 0, 83);
		c.B(139, 3, 255, 144, 100, 1, 0, 0);
	}

	private static void EmitRestoreOverlay(GraceCode c)
	{
		c.B(0x8B, 0x45, 0xF0, 0x8B, 8, 0x50, 0xFF, 0x51, 20); // Apply
		c.B(0x8B, 0x45, 0xF0, 0x8B, 8, 0x50, 0xFF, 0x51, 8);  // Release
	}

	private static Stream OpenPack(string prefix, string rel)
	{
		string name = prefix + "/" + rel.Replace('\\', '/');
		Stream manifestResourceStream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
		if (manifestResourceStream == null)
		{
			throw new IOException("트레이너 안의 패치 파일을 찾지 못했습니다: " + rel);
		}
		return manifestResourceStream;
	}

	private static byte[] ReadPackBytes(string prefix, string rel)
	{
		using (Stream stream = OpenPack(prefix, rel))
		{
			using (MemoryStream memoryStream = new MemoryStream())
			{
				stream.CopyTo(memoryStream);
				return memoryStream.ToArray();
			}
		}
	}

	private static string ReadPackText(string prefix, string rel)
	{
		return Encoding.Default.GetString(ReadPackBytes(prefix, rel));
	}

	private static void WritePack(string prefix, string[] files)
	{
		foreach (string text in files)
		{
			string path = Path.Combine("C:\\Program Files (x86)\\Activision Value\\Soldier of Fortune Payback", text);
			Directory.CreateDirectory(Path.GetDirectoryName(path));
			File.WriteAllBytes(path, ReadPackBytes(prefix, text));
		}
	}

	private static void CheckPack(string prefix, string[] files, int expected)
	{
		if (files.Length != expected)
		{
			throw new Exception(prefix + " count");
		}
		foreach (string text in files)
		{
			byte[] array = ReadPackBytes(prefix, text);
			if (array.Length == 0)
			{
				throw new Exception(prefix + " empty " + text);
			}
		}
	}
}
