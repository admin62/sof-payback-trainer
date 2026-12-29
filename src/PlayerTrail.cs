using System;

internal partial class Program
{
	// Keep the game's world-space emitter. A short first-person streak bridges
	// the part seen end-on, including when the weapon defines no TraceParticle.
	private static byte[] TracePage(bool legacy)
	{
		byte[] page = new byte[4096];
		byte[] original = BuildTraceCode();
		RequireOption(original.Length <= ShotEntry - TraceRva);
		original.CopyTo(page, 0);
		if (legacy) return page;
		GraceCode shot = new GraceCode(ShotEntry);
		EmitLocalShot(shot);
		GraceCode frame = new GraceCode(FrameEntry);
		EmitTrailFrame(frame);
		RequireOption(shot.Here <= FrameEntry && frame.Here <= TraceRva + page.Length);
		shot.Bytes.CopyTo(page, ShotEntry - TraceRva);
		frame.Bytes.CopyTo(page, FrameEntry - TraceRva);
		return page;
	}

	// .jstate +0..15 belongs to jump. +16 counts active trails. Each record
	// stores phase (0 free, 1 pending, 2 + last rendered age in ms), first
	// frame tick, projected X and Y. A reused slot always starts with zero blur.
	// No pointers into the game survive the shot.
	private const int TrailCapacity = 64;
	private const int TrailStart = 32;
	private const int TrailStride = 16;

	private static void EmitLocalShot(GraceCode c)
	{
		c.B(ShotOriginal);
		c.B(0x9C, 0x60);
		c.B(0x8B, 0x8E, 0xF0, 0, 0, 0, 0x85, 0xC9);
		int noOwner = c.Jcc(0x84);
		c.B(0x8B, 0x81, 0xE0, 0, 0, 0, 0x83, 0xE8, 3, 0x83, 0xF8, 3);
		int notLocal = c.Jcc(0x87); // Actor.IsLocalPlayer: types 3..6
		// Stock firearms: 270..900; grenades, rockets and knives: 3..45.
		c.B(0x81, 0xBE, 0xF4, 0, 0, 0); c.B(BitConverter.GetBytes(200f));
		int slow = c.Jcc(0x8C);
		c.B(0x8B, 0x89, 0x18, 1, 0, 0, 0x85, 0xC9);
		int noCamera = c.Jcc(0x84);
		LoadOptionState(c);
		c.B(0x83, 0x7F, 16, TrailCapacity);
		int full = c.Jcc(0x83); // never cancel a live trail for a new shot
		c.B(0x83, 0xEC, 80, 0x8B, 0xEC, 0x55);
		c.Fix(c.Call(), CameraViewProjection); // camera.GetViewProjMatrix(&matrix)
		// Project the actual post-spread direction (w=0), not the crosshair.
		// Like the game's HUD, divide X and Y by homogeneous W.
		var invalid = new System.Collections.Generic.List<int>();
		foreach (byte column in new byte[] { 12, 0, 4 })
		{
			for (int axis = 0; axis < 3; axis++)
			{
				c.B(0xD9, 0x46, (byte)(0x4C + axis * 4));
				c.B(0xD8, 0x4D, (byte)(column + axis * 16));
				if (axis > 0) c.B(0xDE, 0xC1);
			}
			if (column != 12) c.B(0xD8, 0x75, 76);
			c.B(0xD9, 0x5D, (byte)(64 + column));
			if (column == 12)
			{
				c.B(0x81, 0x7D, 76); c.B(BitConverter.GetBytes(0.001f));
				invalid.Add(c.Jcc(0x8C));
			}
		}
		for (int axis = 0; axis < 2; axis++)
		{
			c.B(0x8B, 0x45, (byte)(64 + 4 * axis), 0x25); c.D(0x7FFFFFFF);
			c.B(0x3D); c.B(BitConverter.GetBytes(1f));
			invalid.Add(c.Jcc(0x87));
		}
		c.B(0x8D, 0x57, TrailStart, 0xB9); c.D(TrailCapacity);
		int scan = c.Here;
		c.B(0x83, 0x3A, 0);
		int free = c.Jcc(0x84);
		c.B(0x83, 0xC2, TrailStride, 0x49);
		c.Fix(c.Jcc(0x85), scan);
		invalid.Add(c.Jmp());
		c.Fix(free, c.Here);
		c.B(0x8B, 0x45, 64, 0x89, 0x42, 8, 0x8B, 0x45, 68, 0x89, 0x42, 12);
		c.B(0xC7, 2); c.D(1);
		c.B(0xFF, 0x47, 16);
		foreach (int branch in invalid) c.Fix(branch, c.Here);
		c.B(0x83, 0xC4, 80);
		foreach (int branch in new int[] { noOwner, notLocal, slow, noCamera, full })
			c.Fix(branch, c.Here);
		c.B(0x61, 0x9D);
		c.JmpAbs(ShotSite + ShotOriginal.Length);
	}

	private const int TrailMilliseconds = 112;
	private const int TrailRows = 10;
	private const int TrailVertices = 2 * TrailRows;
	private const int TrailFrameBytes = 128 + TrailVertices * 20;

	private static void EmitTrailFrame(GraceCode c)
	{
		c.B(FrameDevice);
		c.B(0x9C, 0x60, 0x8B, 0xD8, 0x8B, 0xEC); // EBX = device, EBP = saved ESP
		LoadOptionState(c);
		c.B(0x83, 0x7F, 16, 0);
		int idle = c.Jcc(0x84);
		c.B(0x81, 0xEC); c.D(TrailFrameBytes);
		// Share the time sample, viewport and saved device state across shots.
		c.B(0x89, 0x7D, 0xFC);
		c.B(0xFF, 0x97); c.D(unchecked(GraceTimeIat - 0x10000000u - StateRva));
		c.B(0x89, 0x45, 0xF8);
		c.B(0x8D, 0x45, 0xD0, 0x50, 0x53, 0x8B, 3, 0xFF, 0x90); c.D(0xC0);
		c.B(0x85, 0xC0);
		int noViewport = c.Jcc(0x88);
		c.B(0x8D, 0x45, 0xF0, 0x50, 0x6A, 1, 0x53, 0x8B, 3, 0xFF, 0x90); c.D(0xEC);
		c.B(0x85, 0xC0);
		int noState = c.Jcc(0x88);
		c.B(0x83, 0x7D, 0xF0, 0);
		int nullState = c.Jcc(0x84);
		EmitOverlayStates(c);
		c.B(0x83, 0xC7, TrailStart, 0xC7, 0x45, 0xEC); c.D(TrailCapacity);
		int record = c.Here;
		c.B(0x83, 0x3F, 0);
		int empty = c.Jcc(0x84);
		c.B(0x8B, 0x45, 0xF8, 0x83, 0x3F, 1);
		int ongoing = c.Jcc(0x85);
		c.B(0x89, 0x47, 4, 0xC7, 7); c.D(2);
		c.Fix(ongoing, c.Here);
		c.B(0x2B, 0x47, 4, 0x83, 0xF8, TrailMilliseconds);
		int active = c.Jcc(0x82); // unsigned elapsed time tolerates tick rollover
		c.B(0xC7, 7); c.D(0);
		c.B(0x8B, 0x45, 0xFC, 0xFF, 0x48, 16);
		int expired = c.Jmp();
		c.Fix(active, c.Here);
		// The projected path is linear, so two ages reconstruct the previous
		// and current positions exactly. EBP-96 = elapsed ms since this shot's
		// previous draw; EBP-76 = remaining ms. Never sample another shot.
		c.B(0x8D, 0x50, 2, 0x8B, 0xCA, 0x2B, 0x0F, 0x89, 0x17, 0x89, 0x4D, 0xA0);
		c.B(0x89, 0x7D, 0xF4, 0x89, 0x45, 0xB8, 0xB9); c.D(TrailMilliseconds);
		c.B(0x2B, 0xC8, 0x89, 0x4D, 0xB4);
		EmitTrailVertices(c);
		c.B(0x8B, 0x7D, 0xF4);
		c.Fix(empty, c.Here);
		c.Fix(expired, c.Here);
		c.B(0x83, 0xC7, TrailStride, 0xFF, 0x4D, 0xEC);
		c.Fix(c.Jcc(0x85), record);
		EmitRestoreOverlay(c);
		foreach (int branch in new int[] { idle, noViewport, noState, nullState })
			c.Fix(branch, c.Here);
		c.B(0x8B, 0xE5, 0x61, 0x9D);
		c.JmpAbs(FrameSite + FrameDevice.Length);
	}

	private static void EmitTrailVertices(GraceCode c)
	{
		// target = viewport center + projected direction * half extent
		// Keep the full vector from target to muzzle. Each row will use a
		// different point on the sweep, not a second image of the projectile.
		c.B(0xC7, 0x45, 0xBC); c.B(BitConverter.GetBytes(0.5f));
		for (int axis = 0; axis < 2; axis++)
		{
			int offset = axis * 4;
			c.B(0xDB, 0x45, (byte)(216 + offset), 0xD8, 0x4D, 0xBC);
			c.B(0xD9, 0xC0, 0xD8, 0x4F, (byte)(8 + offset));
			if (axis == 1) c.B(0xD9, 0xE0);
			c.B(0xD9, 0x55, 0xB0, 0xDE, 0xC1, 0xDA, 0x45, (byte)(208 + offset));
			c.B(0xD8, 0x65, 0xBC, 0xD9, 0x5D, (byte)(196 - offset));
			c.B(0xC7, 0x45, 0xAC); c.B(BitConverter.GetBytes(axis == 0 ? .19f : .15f));
			c.B(0xDB, 0x45, 0xDC, 0xD8, 0x4D, 0xAC, 0xD8, 0x65, 0xB0);
			c.B(0xD9, 0x5D, (byte)(204 - offset));
		}
		// Two tapered triangle strips: amber glow and a thin ivory core.
		int table = c.Call();
		int descriptorStart = c.Here;
		// A single continuous ribbon. Row 4 reaches back to the previous
		// bright head, row 6 sits at the current one. Both ends feather to zero.
		float[] along =  { 1f,   .93f, .80f, .67f, .59f, .55f, .55f, .505f, .455f, .43f };
		float[] sweep =  { .68f, .66f, .61f, .57f, .55f, .30f, 0f,   0f,    0f,    0f };
		float[] widths = { .04f, .24f, .54f, .81f, .96f, 1f,   .97f, .77f,  .37f,  .04f };
		uint[] colors = {
			0x00FF8A21, 0x06FF901F, 0x20FF971F, 0x48FFA22B, 0x68FFAB35,
			0x7AFFB03A, 0x70FFB440, 0x3BFFB849, 0x0BFFBC52, 0x00FFBC52,
			0x00FFBD47, 0x0CFFC04F, 0x45FFCD60, 0xA0FFDA78, 0xDDFFEFA9,
			0xFFFFF5CC, 0xEBFFF6D0, 0x82FFFADF, 0x18FFFFE5, 0x00FFFFE5
		};
		for (int layer = 0; layer < 2; layer++)
			for (int row = 0; row < TrailRows; row++)
				for (int side = -1; side <= 1; side += 2)
				{
					float width = side * widths[row] * (layer == 0 ? .005f : .0019f);
					c.B(BitConverter.GetBytes(along[row] / TrailMilliseconds));
					c.B(BitConverter.GetBytes(width * .62f));
					c.B(BitConverter.GetBytes(width * -.78f));
					c.D(colors[layer * TrailRows + row]);
					c.B(BitConverter.GetBytes(sweep[row] / TrailMilliseconds));
				}
		// Sample spatial gain at the actual swept position, independently of
		// the end-of-flight fade. Preserve the transparent first 55%.
		const float tailLimit = .45f;
		const int scale = 512;
		int gainOffset = c.Here - descriptorStart;
		for (int i = 0; i <= Math.Ceiling(tailLimit * scale); i++)
		{
			double t = Math.Max(0, Math.Min(1, (tailLimit - (double)i / scale) / .23));
			c.B((byte)Math.Round(255 * t * t * (3 - 2 * t)));
		}
		int fadeOffset = c.Here - descriptorStart;
		for (int age = 0; age < TrailMilliseconds; age++)
		{
			double t = Math.Min(1, (TrailMilliseconds - age) / 20.0);
			c.B((byte)Math.Round(255 * t * t * (3 - 2 * t)));
		}
		c.Fix(table, c.Here);
		c.B(0x5E, 0x8D, 0x86); c.D((uint)gainOffset);
		c.B(0x89, 0x45, 0x94, 0xC7, 0x45, 0x9C); c.B(BitConverter.GetBytes((float)scale));
		c.B(0x8B, 0x45, 0xB8, 0x0F, 0xB6, 0x84, 0x06); c.D((uint)fadeOffset);
		c.B(0x89, 0x45, 0xB8, 0xC7, 0x45, 0xA8); c.D(2);
		int layerStart = c.Here;
		c.B(0x8B, 0xFC, 0xB9); c.D(TrailVertices);
		int vertex = c.Here;
		// q = (along * remainingMs + sweep * frameMs) / lifetimeMs.
		// Positive floats sort by unsigned bits. Clip before lookup and drawing.
		c.B(0xD9, 6, 0xDA, 0x4D, 0xB4, 0xD9, 0x46, 16, 0xDA, 0x4D, 0xA0);
		c.B(0xDE, 0xC1, 0xD9, 0x5D, 0xA4, 0xB8); c.B(BitConverter.GetBytes(tailLimit));
		c.B(0x39, 0x45, 0xA4);
		int inside = c.Jcc(0x86);
		c.B(0x89, 0x45, 0xA4);
		c.Fix(inside, c.Here);
		c.B(0xD9, 0x45, 0xA4, 0xD8, 0x4D, 0x9C, 0xDB, 0x5D, 0x98);
		for (int axis = 0; axis < 2; axis++)
		{
			int offset = axis * 4;
			c.B(0xD9, 0x45, (byte)(204 - offset), 0xD8, 0x4D, 0xA4, 0xD8, 0x45, (byte)(196 - offset));
			c.B(0xD9, 0x46, (byte)(4 + offset), 0xDA, 0x4D, 0xDC, 0xDE, 0xC1);
			c.B(0xD9, 0x5F, (byte)offset);
		}
		c.B(0xC7, 0x47, 8); c.D(0);
		c.B(0xC7, 0x47, 12); c.D(0x3F800000);
		// Blend row opacity, distance gain and lifetime fade once per vertex.
		c.B(0x8B, 0x45, 0x94, 0x8B, 0x55, 0x98, 0x0F, 0xB6, 4, 0x10);
		c.B(0x0F, 0xAF, 0x45, 0xB8);
		c.B(0x0F, 0xB6, 0x56, 15, 0x0F, 0xAF, 0xD0);
		c.B(0xC1, 0xEA, 16, 0xC1, 0xE2, 24, 0x8B, 0x46, 12, 0x25); c.D(0xFFFFFF);
		c.B(0x0B, 0xC2, 0x89, 0x47, 16, 0x83, 0xC6, 20, 0x83, 0xC7, 20, 0x49);
		c.Fix(c.Jcc(0x85), vertex);
		c.B(0x8B, 0xC4, 0x6A, 20, 0x50, 0x6A, TrailVertices - 2, 0x6A, 5, 0x53, 0x8B, 3, 0xFF, 0x90);
		c.D(0x14C);
		c.B(0xFF, 0x4D, 0xA8);
		c.Fix(c.Jcc(0x85), layerStart);
	}
}
