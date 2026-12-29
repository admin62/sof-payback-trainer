using System;
using System.IO;
using System.Text;

internal partial class Program
{
	// The HUD overwrites the XML color on the circle, four arms and dot every frame.
	// Keep its fade and friend/foe RGB; redirect just this multiply from 255 to 128.
	private const int AlphaSite = 0x1438B3;
	private static readonly byte[] AlphaOriginal = { 0xDC, 0x0D, 0xD0, 0xEE, 0x2C, 0x10 };
	private static readonly byte[] AlphaHalf = { 0xDC, 0x0D, 0x98, 0xFE, 0x2C, 0x10 };

	// wsBullet construction: for local owners (3..6), retain the scripted emitter
	// until UpdateEmitMatrix places it. Skip neither NPC randomization nor hit tests.
	private const int TraceSite = 0x19D51A;
	private const int RandomSite = 0x19D52F;
	private const int TracePlacement = 0x19F6F4;
	private const int MatrixSite = 0x19F6FC;
	private const int TraceRva = StateRva + 4096;
	private const int ShotSite = 0x19F6BB; // after spread, before checking for a particle
	private const int FrameSite = 0x1342FE; // immediately before Renderer.EndRendering's EndScene
	private const int ShotEntry = TraceRva + 0x100;
	private const int FrameEntry = TraceRva + 0x300;
	private const int CameraViewProjection = 0x155500;
	private static readonly byte[] ShotOriginal = { 0x89, 0x8E, 0x2C, 1, 0, 0 };
	private static readonly byte[] FrameDevice = { 0x8B, 0x86, 0xC4, 0x49, 3, 0 };
	private static readonly byte[] ShotBranch = JumpBranch(ShotSite, ShotEntry, 6);
	private static readonly byte[] FrameBranch = JumpBranch(FrameSite, FrameEntry, 6);
	private const float PlayerTraceSpeed = 48f;
	private const float TraceAfterHit = 3f;
	private static readonly byte[] PlacementOriginal = { 0x83, 0xF8, 6, 0x7E, 9 };
	private static readonly byte[] PlacementBranch = JumpBranch(TracePlacement, TraceRva, 5);
	private static readonly byte[] TraceOriginal = { 0x0F, 0x8E, 0x09, 0x01, 0, 0 };
	private static readonly byte[] TraceKeep = { 0x0F, 0x8E, 0x14, 0x01, 0, 0 };
	private static readonly byte[] RandomOriginal = { 0x0F, 0x85, 0xF4, 0, 0, 0 };
	private static readonly byte[] MatrixOriginal = { 0x0F, 0x85, 0xC2, 0, 0, 0 };
	private static readonly byte[] OldTrace = { 0x90, 0x90, 0x90, 0x90, 0x90, 0x90 };

	private const int JumpRva = 0x71D000;
	private const int StateRva = JumpRva + 4096;
	private const int StartSite = 0x1677CD;
	private const int PhysicsSite = 0x1604C9;
	private static readonly byte[] StartOriginal = { 0x8B, 0xCE, 0xE8, 0x2C, 0x66, 0xFF, 0xFF };
	private static readonly byte[] PhysicsOriginal = { 0x8B, 0x74, 0x24, 0x60, 0x83, 0xC4, 0x0C };
	private const int MoveLockSite = 0x1677D6; // call IsPlayingJump, gates player movement input
	private const int IsPlayingJump = 0x15DE70;
	private const int MoveLockEntry = JumpRva + 0x200;
	private static readonly byte[] MoveLockOriginal = { 0xE8, 0x95, 0x66, 0xFF, 0xFF };
	private const int OldFrame = 0x16771E;
	private const int OldStart = 0x1677C5;
	private static readonly byte[] FrameOriginal = { 0x6A, 0xFF, 0x68, 0x68, 0x94, 0x2E, 0x10, 0x8B, 0xCE, 0xE8, 0x44, 0x60, 0xFF, 0xFF };
	private static readonly byte[] LadderOriginal = { 0xE8, 0x66, 0xC8, 0xFF, 0xFF };

	private static void RequireOption(bool valid)
	{
		if (!valid) throw new InvalidDataException("게임 버전이나 기존 패치가 맞지 않아 변경을 중단했습니다.");
	}

	private static bool Matches(byte[] file, int at, byte[] bytes)
	{
		return at >= 0 && at <= file.Length - bytes.Length && Same(file, at, bytes);
	}

	private static void CheckAlpha(byte[] file)
	{
		RequireOption((Matches(file, AlphaSite, AlphaOriginal) || Matches(file, AlphaSite, AlphaHalf))
			&& Matches(file, 0x2CEED0, BitConverter.GetBytes(255.0))
			&& Matches(file, 0x2CFE98, BitConverter.GetBytes(128.0)));
	}

	private static void CheckTrace(byte[] file)
	{
		RequireOption((Matches(file, TraceSite, TraceOriginal) || Matches(file, TraceSite, TraceKeep) || Matches(file, TraceSite, OldTrace))
			&& (Matches(file, RandomSite, RandomOriginal) || Matches(file, RandomSite, OldTrace))
			&& (Matches(file, MatrixSite, MatrixOriginal) || Matches(file, MatrixSite, OldTrace))
			&& ((Matches(file, ShotSite, ShotOriginal) && Matches(file, FrameSite, FrameDevice)
				&& (Matches(file, TracePlacement, PlacementOriginal) || HasTracePlacement(file, true)))
				|| HasVisibleTrace(file, true))
			&& Matches(file, ShotSite + 6, new byte[] { 0x8B, 0x8E, 0x98, 1, 0, 0, 0x85, 0xC9 })
			&& Matches(file, FrameSite + 6, new byte[] { 0x8B, 8, 0x8B, 0x91, 0xA8, 0, 0, 0, 0x50, 0xFF, 0xD2 })
			&& Matches(file, CameraViewProjection, new byte[] { 0x81, 0xEC, 0x80, 0, 0, 0, 0x56, 0x8D, 0x44, 0x24, 0x44 })
			&& Matches(file, TracePlacement - 5, new byte[] { 0x83, 0xF8, 3, 0x7C, 5 })
			&& Matches(file, 0x19F702, SetEmitterMatrix)
			&& Matches(file, 0x19F92A, new byte[] { 0x8B, 0x8E, 0x98, 1, 0, 0, 0x85, 0xC9 })
			&& Matches(file, 0x19EB83, new byte[] { 0xD9, 0x86, 0x9C, 1, 0, 0 })
			&& Matches(file, 0x19F9FB, new byte[] { 0xD8, 0x96, 0x18, 1, 0, 0 })
			&& Matches(file, 0x19D634, new byte[] { 0xC6, 0x85, 0x09, 1, 0, 0, 1 }));
	}

	private static void SaveOption(byte[] file)
	{
		BackupDll();
		using (FileStream stream = new FileStream(DllPath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
		{
			stream.Write(file, 0, file.Length);
			stream.Flush(true);
		}
	}

	private static string LegacyHud { get { return Path.Combine(Game, @"Gui2\hud.xml"); } }

	private static bool HasLegacyHud()
	{
		if (!File.Exists(LegacyHud)) return false;
		string actual = File.ReadAllText(LegacyHud);
		const string marker = "<!-- payback-crosshair -->";
		if (!actual.Contains(marker)) return false;
		string expected = ArchiveGui("hud.xml").Replace("<!-- CROSSHAIR -->", marker + "\r\n<!-- CROSSHAIR -->");
		foreach (string part in new string[] { "circle", "left", "right", "top", "bottom", "dot" })
		{
			string tag = "<area name=\"crosshair_" + part + "\"";
			expected = expected.Replace(tag, tag + "\r\n\t\t\t\tcolor=\"80FFFFFF\"");
		}
		return actual.Replace("\r\n", "\n") == expected.Replace("\r\n", "\n");
	}

	public static bool CrosshairInstalled()
	{
		return File.Exists(DllPath) && Matches(File.ReadAllBytes(DllPath), AlphaSite, AlphaHalf);
	}

	public static void PatchCrosshair(bool enable)
	{
		byte[] file = File.ReadAllBytes(DllPath);
		CheckAlpha(file);
		(enable ? AlphaHalf : AlphaOriginal).CopyTo(file, AlphaSite);
		SaveOption(file);
		if (HasLegacyHud()) File.Delete(LegacyHud);
	}

	public static bool TraceInstalled()
	{
		if (!File.Exists(DllPath)) return false;
		byte[] file = File.ReadAllBytes(DllPath);
		return Matches(file, TraceSite, TraceKeep) && HasVisibleTrace(file);
	}

	private static bool HasVisibleTrace(byte[] file, bool allowPrevious = false)
	{
		return Matches(file, ShotSite, ShotBranch) && Matches(file, FrameSite, FrameBranch)
			&& HasTracePlacement(file, false, allowPrevious);
	}

	// Only migrate known single-shot and independent 40%/55%-fade builds.
	private static bool IsPreviousTracePage(byte[] file, int raw)
	{
		if (raw < 0 || raw > file.Length - 4096) return false;
		byte[] page = new byte[4096];
		Buffer.BlockCopy(file, raw, page, 0, page.Length);
		string hash = HashOf(page);
		return hash == "EAF7A0C3C0D7D7D7A64F3DCEDFD4B7563637F5384D7225EDBBBC4CBB845CA7A1"
			|| hash == "5AFB8B97B5DFDD66AABC9229D9A6B1176FE1725CA60DEFE1F728B480C53BC9F5"
			|| hash == "F323A0A05787B1C58089969B22A9D37B43786B2599A7C65892F982B5C61FBEC5";
	}

	private static bool HasTracePlacement(byte[] file, bool legacy, bool allowPrevious = false)
	{
		if (!Matches(file, TracePlacement, PlacementBranch)) return false;
		int pe = BitConverter.ToInt32(file, 60);
		int table = pe + 24 + BitConverter.ToUInt16(file, pe + 20);
		int count = BitConverter.ToUInt16(file, pe + 6);
		for (int i = 0; i < count; i++)
		{
			int h = table + i * 40;
			if (BitConverter.ToInt32(file, h + 12) == TraceRva)
			{
				int raw = BitConverter.ToInt32(file, h + 20);
				return Matches(file, h, Encoding.ASCII.GetBytes(".trace\0\0"))
					&& (Matches(file, raw, TracePage(legacy)) || (allowPrevious && IsPreviousTracePage(file, raw)));
			}
		}
		return false;
	}

	public static void PatchTrace(bool enable)
	{
		byte[] file = File.ReadAllBytes(DllPath);
		CheckTrace(file);
		if (enable && !HasVisibleTrace(file))
		{
			// Reserve the preceding sections without enabling their options. This
			// keeps every feature's RVA stable regardless of the installation order.
			BackupDll();
			EnsureLimbSection();
			EnsureGraceSection();
			EnsureViewSection();
			file = File.ReadAllBytes(DllPath);
			CheckTrace(file);
			OptionSection(ref file, ".jump", JumpRva, true);
			OptionSection(ref file, ".jstate", StateRva, false);
			int raw = OptionSection(ref file, ".trace", TraceRva, true);
			byte[] code = TracePage(false);
			RequireOption(Matches(file, raw, new byte[4096]) || Matches(file, raw, TracePage(true))
				|| Matches(file, raw, code) || IsPreviousTracePage(file, raw));
			code.CopyTo(file, raw);
		}
		(enable ? TraceKeep : TraceOriginal).CopyTo(file, TraceSite);
		(enable ? PlacementBranch : PlacementOriginal).CopyTo(file, TracePlacement);
		(enable ? ShotBranch : ShotOriginal).CopyTo(file, ShotSite);
		(enable ? FrameBranch : FrameDevice).CopyTo(file, FrameSite);
		RandomOriginal.CopyTo(file, RandomSite);
		MatrixOriginal.CopyTo(file, MatrixSite);
		SaveOption(file);
	}

	private static readonly byte[] SetEmitterMatrix = {
		0x8B, 0x11, 0x8B, 0x92, 0xFC, 0, 0, 0, 0x8D, 0x46, 0x2C, 0x50, 0xFF, 0xD2
	};

	private static byte[] BuildTraceCode()
	{
		GraceCode c = new GraceCode(TraceRva);
		// UpdateEmitMatrix already checked for a non-null emitter and mode >= 3.
		// Preserve its fallback for modes > 6. Mode 1 never enters this routine.
		c.B(0x83, 0xF8, 6);
		c.Fix(c.Jcc(0x8F), TracePlacement + PlacementOriginal.Length);
		// Keep the effect alive after impact, as in the NPC path. Never shorten
		// a longer script lifetime. TraceSpeed is separate from MuzzleVelocity.
		c.B(0x81, 0xBE, 0x18, 1, 0, 0);
		c.B(BitConverter.GetBytes(TraceAfterHit));
		int longer = c.Jcc(0x8D);
		c.B(0xC7, 0x86, 0x18, 1, 0, 0);
		c.B(BitConverter.GetBytes(TraceAfterHit));
		c.Fix(longer, c.Here);
		c.B(0xC7, 0x86, 0x9C, 1, 0, 0);
		c.B(BitConverter.GetBytes(PlayerTraceSpeed));
		c.B(SetEmitterMatrix);

		// Same direction as the shot, but start near the muzzle instead of
		// ten units down the sight line. Only the emitter's position changes.
		// pos = origin + forward + 0.12 * right - 0.10 * up.
		c.B(0x68);
		c.B(BitConverter.GetBytes(0.10f));
		c.B(0x68);
		c.B(BitConverter.GetBytes(0.12f));
		for (int axis = 0; axis < 12; axis += 4)
		{
			c.B(0xD9, 0x46, (byte)(0x2C + axis), 0xD8, 0x0C, 0x24);
			c.B(0xD8, 0x46, (byte)(0x4C + axis), 0xD8, 0x46, (byte)(0x5C + axis));
			c.B(0xD9, 0x46, (byte)(0x3C + axis), 0xD8, 0x4C, 0x24, 4);
			c.B(0xDE, 0xE9, 0xD9, 0x5C, 0x24, (byte)(0x10 + axis));
		}
		c.B(0x83, 0xC4, 8, 0x8B, 0x8E, 0x98, 1, 0, 0);
		c.B(0x8D, 0x44, 0x24, 8, 0x50);
		c.Fix(c.Call(), 0x197F00); // SetPosition, callee pops the vector pointer
		c.JmpAbs(0x19F92A);        // activate using the original tracer lifecycle
		return c.Bytes.ToArray();
	}

	private static byte[] JumpBranch(int site, int entry, int length = 7)
	{
		byte[] bytes = new byte[length];
		bytes[0] = 0xE9;
		for (int i = 5; i < length; i++) bytes[i] = 0x90;
		BitConverter.GetBytes(entry - site - 5).CopyTo(bytes, 1);
		return bytes;
	}

	private static readonly byte[] StartBranch = JumpBranch(StartSite, JumpRva);
	private static readonly byte[] PhysicsBranch = JumpBranch(PhysicsSite, JumpRva + 0x40);

	private static byte[] CallBranch(int site, int entry)
	{
		byte[] bytes = JumpBranch(site, entry, 5);
		bytes[0] = 0xE8;
		return bytes;
	}

	private static readonly byte[] MoveLockCall = CallBranch(MoveLockSite, MoveLockEntry);

	// Previous variable-jump build left the stock animation lock in place.
	private static bool HasLockedJump(byte[] file)
	{
		return HasJump(file) && Matches(file, MoveLockSite, MoveLockOriginal);
	}

	private static bool HasOldJump(byte[] file)
	{
		if (!Matches(file, OldFrame, JumpBranch(OldFrame, JumpRva + 0x40)) || file[OldStart] != 0xE9) return false;
		for (int i = 7; i < FrameOriginal.Length; i++)
			if (file[OldFrame + i] != 0x90) return false;
		int entry = OldStart + 5 + BitConverter.ToInt32(file, OldStart + 1);
		return entry > JumpRva + 0x40 && entry < StateRva;
	}

	private static bool HasJump(byte[] file)
	{
		return Matches(file, StartSite, StartBranch) && Matches(file, PhysicsSite, PhysicsBranch);
	}

	private static void CheckJump(byte[] file)
	{
		RequireOption((HasJump(file) || (Matches(file, StartSite, StartOriginal) && Matches(file, PhysicsSite, PhysicsOriginal)))
			&& (Matches(file, MoveLockSite, MoveLockOriginal) || (HasJump(file) && Matches(file, MoveLockSite, MoveLockCall)))
			&& Matches(file, MoveLockSite - 2, new byte[] { 0x8B, 0xCE })
			&& Matches(file, MoveLockSite + 5, new byte[] { 0x84, 0xC0, 0x74, 0x11 })
			&& Matches(file, IsPlayingJump, new byte[] { 0x8B, 0x41, 0x20, 0x8B, 0x80, 0xEC, 1, 0, 0 })
			&& (HasOldJump(file) || (Matches(file, OldFrame, FrameOriginal) && Matches(file, OldStart, LadderOriginal)))
			&& Matches(file, 0x1604C3, new byte[] { 0xFF, 0x15, 0x7C, 0xB4, 0x2C, 0x10 })
			&& Matches(file, 0x2E9468, Encoding.ASCII.GetBytes("Jump\0")));
	}

	public static bool JumpInstalled()
	{
		return File.Exists(DllPath) && HasJump(File.ReadAllBytes(DllPath));
	}

	// Keep code read/execute and the three small per-jump fields read/write.
	// The loader zero-initializes .jstate; no game save or global timer is needed.
	private static int OptionSection(ref byte[] file, string name, int rva, bool code)
	{
		int pe = BitConverter.ToInt32(file, 60);
		int count = BitConverter.ToUInt16(file, pe + 6);
		int table = pe + 24 + BitConverter.ToUInt16(file, pe + 20);
		int image = pe + 24 + 56;
		int flags = code ? 0x60000020 : unchecked((int)0xC0000080);
		for (int i = 0; i < count; i++)
		{
			int h = table + i * 40;
			if (Encoding.ASCII.GetString(file, h, 8).TrimEnd('\0') != name) continue;
			int pos = BitConverter.ToInt32(file, h + 20);
			RequireOption(BitConverter.ToInt32(file, h + 12) == rva && BitConverter.ToInt32(file, h + 8) == 4096
				&& BitConverter.ToInt32(file, h + 16) == (code ? 4096 : 0)
				&& (code ? pos >= 0x412000 && pos <= file.Length - 4096 : pos == 0));
			BitConverter.GetBytes(flags).CopyTo(file, h + 36);
			return pos;
		}
		int header = table + count * 40;
		RequireOption(BitConverter.ToInt32(file, image) == rva && header + 40 <= BitConverter.ToInt32(file, pe + 24 + 60)
			&& Matches(file, header, new byte[40]));
		int raw = code ? (file.Length + 4095) & -4096 : 0;
		if (code) Array.Resize(ref file, raw + 4096);
		Encoding.ASCII.GetBytes(name).CopyTo(file, header);
		BitConverter.GetBytes(4096).CopyTo(file, header + 8);
		BitConverter.GetBytes(rva).CopyTo(file, header + 12);
		BitConverter.GetBytes(code ? 4096 : 0).CopyTo(file, header + 16);
		BitConverter.GetBytes(raw).CopyTo(file, header + 20);
		BitConverter.GetBytes(flags).CopyTo(file, header + 36);
		BitConverter.GetBytes((short)(count + 1)).CopyTo(file, pe + 6);
		BitConverter.GetBytes(rva + 4096).CopyTo(file, image);
		return raw;
	}

	public static void PatchJump(bool enable)
	{
		byte[] file = File.ReadAllBytes(DllPath);
		CheckJump(file);
		if (enable)
		{
			BackupDll();
			EnsureLimbSection();
			EnsureGraceSection();
			EnsureViewSection();
			file = File.ReadAllBytes(DllPath);
			CheckJump(file);
			int raw = OptionSection(ref file, ".jump", JumpRva, true);
			OptionSection(ref file, ".jstate", StateRva, false);
			byte[] code = BuildJumpCode();
			RequireOption(code.Length <= 4096);
			Array.Clear(file, raw, 4096);
			code.CopyTo(file, raw);
		}
		FrameOriginal.CopyTo(file, OldFrame);
		LadderOriginal.CopyTo(file, OldStart);
		(enable ? StartBranch : StartOriginal).CopyTo(file, StartSite);
		(enable ? PhysicsBranch : PhysicsOriginal).CopyTo(file, PhysicsSite);
		(enable ? MoveLockCall : MoveLockOriginal).CopyTo(file, MoveLockSite);
		SaveOption(file);
	}

	private static void LoadOptionState(GraceCode c)
	{
		// EDI = relocated .jstate. All references in the new code are relative.
		c.B(0xE8, 0, 0, 0, 0);
		int ip = c.Here;
		c.B(0x5F, 0x81, 0xC7);
		c.D((uint)(StateRva - ip));
	}

	private static byte[] BuildJumpCode()
	{
		GraceCode c = new GraceCode(JumpRva);
		// Only accepted player jump requests arm the physics adjustment.
		c.B(0x60);
		LoadOptionState(c);
		c.B(0x89, 0x37);                         // owner = ESI
		c.B(0xC7, 0x47, 4, 0, 0, 0, 0);        // boosted = false
		c.B(0xC7, 0x47, 8, 0, 0, 0, 0);        // released = false
		c.B(0x61, 0x8B, 0xCE);
		c.Fix(c.Call(), 0x15DE00);              // original TryJump
		c.JmpAbs(StartSite + StartOriginal.Length);
		while (c.Here < JumpRva + 0x40) c.B(0x90);

		// After Character.Update: EBP = controller, ESI = new state, esp+44 = velocity.
		c.B(PhysicsOriginal);
		c.B(0x60);
		LoadOptionState(c);
		c.B(0x39, 0x2F);                         // ignore every other controller
		int other = c.Jcc(0x85);
		c.B(0x84, 0xC0);
		int failed = c.Jcc(0x84);
		c.B(0x83, 0x7F, 8, 0);
		int latched = c.Jcc(0x85);
		// Mode 0 (KeyPress) reads the held action, including remapped keys.
		// The game's default KeyButton remains unchanged for initiating a jump.
		c.B(0x6A, 0, 0x8D, 0x87);
		c.D(unchecked((uint)(0x2E9468 - StateRva)));
		c.B(0x50, 0x8B, 0xCD);
		c.Fix(c.Call(), 0x15D770);
		c.B(0x50, 0xD9, 0x1C, 0x24, 0x58, 0x85, 0xC0);
		c.B(0x0F, 0x94, 0x47, 8);               // latch the first release
		c.Fix(latched, c.Here);
		c.B(0x83, 0xFE, 1);
		int jumping = c.Jcc(0x84);
		c.B(0x83, 0xFE, 2);
		int airborne = c.Jcc(0x84);
		c.B(0x83, 0x7F, 4, 0);
		int landed = c.Jcc(0x85);
		c.B(0x83, 0x7D, 0x70, 0);              // outstanding TryJump frames
		int waiting = c.Jcc(0x8F);
		int expired = c.Jmp();
		c.Fix(jumping, c.Here);
		c.B(0x83, 0x7D, 0x74, 1);              // entry to state 1 precedes the impulse
		int entering = c.Jcc(0x85);
		c.Fix(airborne, c.Here);
		c.B(0x8B, 0x44, 0x24, 0x68);           // output.velocity.y after pushad
		c.B(0x85, 0xC0);
		int rising = c.Jcc(0x8F);
		c.B(0x83, 0xFE, 1);                    // render tick before Havok's next step
		int pending = c.Jcc(0x84);
		int falling = c.Jmp();
		c.Fix(rising, c.Here);
		c.B(0x3D, 0, 0, 0x80, 0x7F);
		int invalid = c.Jcc(0x83);
		c.B(0x83, 0x7F, 8, 0);
		int released = c.Jcc(0x85);
		c.B(0x83, 0x7F, 4, 0);
		int boosted = c.Jcc(0x85);
		c.B(0xC6, 0x47, 4, 1);
		// Height is proportional to speed squared. Scale Y once, leaving gravity,
		// collision handling and X/Z movement under Havok's control.
		c.B(0x68);
		c.B(BitConverter.GetBytes((float)Math.Sqrt(2)));
		int scale = c.Jmp();
		c.Fix(released, c.Here);
		c.B(0xC7, 0x07, 0, 0, 0, 0);
		// A tap shorter than the physics startup delay still gives a small hop.
		// Once airborne, cut remaining ascent without cancelling lateral velocity.
		c.B(0x83, 0x7F, 4, 0);
		int cut = c.Jcc(0x85);
		c.B(0x68);
		c.B(BitConverter.GetBytes(0.25f));
		c.Fix(scale, c.Here);
		c.B(0xD9, 0x44, 0x24, 0x6C, 0xD8, 0x0C, 0x24, 0x58, 0xD9, 0x5C, 0x24, 0x68);
		int apply = c.Jmp();
		c.Fix(cut, c.Here);
		c.B(0xC7, 0x44, 0x24, 0x68, 0, 0, 0, 0);
		c.Fix(apply, c.Here);
		c.B(0x8D, 0x44, 0x24, 0x64, 0x50, 0xFF, 0x75, 0x20);
		c.Fix(c.Call(), 0x164030);             // Character.SetLinearVelocity
		c.B(0x83, 0xC4, 8);
		int applied = c.Jmp();
		foreach (int branch in new int[] { failed, landed, expired, falling, invalid })
			c.Fix(branch, c.Here);
		c.B(0xC7, 0x07, 0, 0, 0, 0);
		foreach (int branch in new int[] { other, waiting, entering, pending, boosted, applied })
			c.Fix(branch, c.Here);
		c.B(0x61);
		c.JmpAbs(PhysicsSite + PhysicsOriginal.Length);

		// The fixed-length jump animation outlasts shorter hops and keeps blocking
		// movement. Once Havok reports ground (0) or climb (3), let Move/Stop run
		// and replace that animation. Airborne states keep the original check.
		while (c.Here < MoveLockEntry) c.B(0x90);
		c.B(0x8B, 0x41, 0x74);                  // eax = controller state
		c.B(0x85, 0xC0);
		int grounded = c.Jcc(0x84);
		c.B(0x83, 0xF8, 3);
		int climbing = c.Jcc(0x84);
		c.JmpAbs(IsPlayingJump);
		c.Fix(grounded, c.Here);
		c.Fix(climbing, c.Here);
		c.B(0x31, 0xC0, 0xC3);
		return c.Bytes.ToArray();
	}

	public static void RefreshGameOptions()
	{
		if (!File.Exists(DllPath)) return;
		byte[] file = File.ReadAllBytes(DllPath);
		if (HasOldJump(file) || HasLockedJump(file)) PatchJump(true);
		if (Matches(file, MatrixSite, OldTrace) || Matches(file, TraceSite, OldTrace)
			|| (Matches(file, TraceSite, TraceKeep) && !HasVisibleTrace(file)))
			PatchTrace(true);
		if (HasLegacyHud()) PatchCrosshair(true);
	}

	private static void CheckGameOptions(byte[] file)
	{
		CheckAlpha(file);
		CheckTrace(file);
		CheckJump(file);
		RequireOption(TraceSite + 6 + BitConverter.ToInt32(TraceKeep, 2) == 0x19D634);
		RequireOption(TracePlacement + 5 + BitConverter.ToInt32(PlacementBranch, 1) == TraceRva);
		byte[] code = BuildJumpCode();
		RequireOption(code.Length <= 4096 && Matches(code, 0x40, PhysicsOriginal)
			&& Matches(code, MoveLockEntry - JumpRva, new byte[] { 0x8B, 0x41, 0x74 })
			&& Matches(MoveLockOriginal, 0, CallBranch(MoveLockSite, IsPlayingJump)));
	}
}
