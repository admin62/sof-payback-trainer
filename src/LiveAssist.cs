using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

internal static class LiveAssist
{
	private const int WorldRva = 0x6CD6C8;

	private const int InventoryVtableRva = 0x2CDC94;

	private const int PlayerOffset = 0x250;

	private const int InventoryOffset = 0x114;

	private const int PropertiesOffset = 0x100;

	private const int InvulnerableOffset = 0xFA;

	private const int ActiveWeaponOffset = 0xD0;

	private const int BulletArrayOffset = 0xAC;

	private const int BulletCountOffset = 0xB0;

	private const int WeaponTypeOffset = 0x14;

	private const int ClipCapacityOffset = 0x284;

	private const int ClipCountOffset = 0x288;

	private const int ClipCategoryOffset = 0x28C;

	private const int SlotStride = 0xDC;

	private const int ReserveCountOffset = 8;

	private const int MaxBulletsOffset = 0x2D8;

	private const int GrenadeInfoOffset = 0xA4;

	private const int GrenadeArrayOffset = 0xC0;

	private const int GrenadeCountOffset = 0xC4;

	private const int CachedMaxOffset = 0x14;

	private const int GrenadeMax = 10;

	private const int AmmoLimit = 10000;

	private const float HealthBoost = 500f;

	private const int VkF1 = 0x70;

	private const int VkF2 = 0x71;

	private const int VkF3 = 0x72;

	private const int GodAlphaRva = 0x6E2D08;

	private const int GodFlagRva = 0x6E2D0C;

	private const int VignetteFull = 160;

	private const int VignetteStep = 10;

	private static bool god;

	private static int vignette;

	private static bool f1Was;

	private static bool f2Was;

	private static bool f3Was;

	private static bool wroteFlag;

	private static int flaggedPlayer;

	[DllImport("user32.dll")]
	private static extern short GetAsyncKeyState(int vKey);

	[DllImport("user32.dll")]
	private static extern IntPtr GetForegroundWindow();

	[DllImport("user32.dll")]
	private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

	[DllImport("kernel32.dll", SetLastError = true)]
	private static extern IntPtr OpenProcess(int access, bool inherit, int processId);

	[DllImport("kernel32.dll", SetLastError = true)]
	private static extern bool ReadProcessMemory(IntPtr process, IntPtr address, byte[] buffer, int size, out int read);

	[DllImport("kernel32.dll", SetLastError = true)]
	private static extern bool WriteProcessMemory(IntPtr process, IntPtr address, byte[] buffer, int size, out int written);

	[DllImport("kernel32.dll", SetLastError = true)]
	private static extern bool CloseHandle(IntPtr handle);

	[DllImport("psapi.dll", SetLastError = true)]
	private static extern bool EnumProcessModulesEx(IntPtr process, IntPtr[] modules, int bytes, out int needed, uint filter);

	[DllImport("psapi.dll", CharSet = CharSet.Unicode)]
	private static extern uint GetModuleBaseName(IntPtr process, IntPtr module, System.Text.StringBuilder name, int size);

	public static void Tick(IntPtr trainerWindow)
	{
		bool f1 = (GetAsyncKeyState(VkF1) & 0x8000) != 0;
		bool f2 = (GetAsyncKeyState(VkF2) & 0x8000) != 0;
		bool f3 = (GetAsyncKeyState(VkF3) & 0x8000) != 0;
		Process game = FindGame();
		bool accept = game != null && KeysAccepted(trainerWindow, game.Id);
		if (accept && f1 && !f1Was)
		{
			god = !god;
			if (!god)
			{
				ClearGod(game);
			}
		}
		if (accept && f2 && !f2Was)
		{
			BoostHealth(game);
		}
		if (accept && f3 && !f3Was)
		{
			FillAmmo(game);
		}
		f1Was = f1;
		f2Was = f2;
		f3Was = f3;
		if (game == null)
		{
			wroteFlag = false;
			flaggedPlayer = 0;
			vignette = 0;
			return;
		}
		if (god)
		{
			KeepGod(game);
		}
		WriteGodFlag(game, god ? 1 : 0);
		StepVignette();
		WriteVignette(game);
	}

	public static void Stop()
	{
		god = false;
		vignette = 0;
		Process game = FindGame();
		if (game != null)
		{
			ClearGod(game);
			WriteGodFlag(game, 0);
			WriteVignette(game);
		}
		wroteFlag = false;
		flaggedPlayer = 0;
	}

	private static void StepVignette()
	{
		int target = god ? VignetteFull : 0;
		if (vignette < target)
		{
			vignette = Math.Min(target, vignette + VignetteStep);
		}
		else if (vignette > target)
		{
			vignette = Math.Max(target, vignette - VignetteStep);
		}
	}

	private static void WriteVignette(Process game)
	{
		IntPtr handle = IntPtr.Zero;
		try
		{
			handle = OpenGame(game);
			if (handle == IntPtr.Zero)
			{
				return;
			}
			int module = ModuleBase(game);
			if (module == 0)
			{
				return;
			}
			WriteInt(handle, module + GodAlphaRva, vignette);
		}
		catch
		{
		}
		finally
		{
			if (handle != IntPtr.Zero)
			{
				CloseHandle(handle);
			}
		}
	}

	private static void WriteGodFlag(Process game, int value)
	{
		IntPtr handle = IntPtr.Zero;
		try
		{
			handle = OpenGame(game);
			if (handle == IntPtr.Zero)
			{
				return;
			}
			int module = ModuleBase(game);
			if (module == 0)
			{
				return;
			}
			WriteInt(handle, module + GodFlagRva, value);
		}
		catch
		{
		}
		finally
		{
			if (handle != IntPtr.Zero)
			{
				CloseHandle(handle);
			}
		}
	}

	private static bool KeysAccepted(IntPtr trainerWindow, int gameId)
	{
		IntPtr foreground = GetForegroundWindow();
		if (foreground == IntPtr.Zero)
		{
			return false;
		}
		if (foreground == trainerWindow)
		{
			return true;
		}
		uint processId;
		GetWindowThreadProcessId(foreground, out processId);
		return processId == (uint)gameId;
	}

	private static Process FindGame()
	{
		Process[] list = Process.GetProcessesByName("sof3");
		if (list.Length == 0)
		{
			return null;
		}
		return list[0];
	}

	private static void KeepGod(Process game)
	{
		IntPtr handle = IntPtr.Zero;
		try
		{
			handle = OpenGame(game);
			if (handle == IntPtr.Zero)
			{
				return;
			}
			int module;
			int player;
			if (!FindPlayer(handle, game, out module, out player))
			{
				return;
			}
			byte[] current = new byte[1];
			int read;
			if (ReadProcessMemory(handle, new IntPtr(player + InvulnerableOffset), current, 1, out read) && read == 1 && current[0] != 0)
			{
				byte[] clear = new byte[1];
				Write(handle, player + InvulnerableOffset, clear);
			}
			wroteFlag = false;
			flaggedPlayer = player;
			int props = ReadInt(handle, player + PropertiesOffset);
			if (!LooksPtr(props))
			{
				return;
			}
			float basis = ReadFloat(handle, props + 4);
			float health = ReadFloat(handle, props + 8);
			if (!Healthy(basis) || float.IsNaN(health) || float.IsInfinity(health))
			{
				return;
			}
			if (health < basis)
			{
				WriteFloat(handle, props + 8, basis);
			}
		}
		catch
		{
		}
		finally
		{
			if (handle != IntPtr.Zero)
			{
				CloseHandle(handle);
			}
		}
	}

	private static void ClearGod(Process game)
	{
		IntPtr handle = IntPtr.Zero;
		try
		{
			handle = OpenGame(game);
			if (handle == IntPtr.Zero)
			{
				return;
			}
			int module;
			int player;
			if (FindPlayer(handle, game, out module, out player))
			{
				byte[] current = new byte[1];
				int read;
				if (ReadProcessMemory(handle, new IntPtr(player + InvulnerableOffset), current, 1, out read) && read == 1 && current[0] != 0)
				{
					byte[] clear = new byte[1];
					Write(handle, player + InvulnerableOffset, clear);
				}
			}
		}
		catch
		{
		}
		finally
		{
			wroteFlag = false;
			flaggedPlayer = 0;
			if (handle != IntPtr.Zero)
			{
				CloseHandle(handle);
			}
		}
	}

	private static void BoostHealth(Process game)
	{
		IntPtr handle = IntPtr.Zero;
		try
		{
			handle = OpenGame(game);
			if (handle == IntPtr.Zero)
			{
				return;
			}
			int module;
			int player;
			if (!FindPlayer(handle, game, out module, out player))
			{
				return;
			}
			int props = ReadInt(handle, player + PropertiesOffset);
			if (!LooksPtr(props))
			{
				return;
			}
			float basis = ReadFloat(handle, props + 4);
			float health = ReadFloat(handle, props + 8);
			if (!Healthy(basis) || float.IsNaN(health) || float.IsInfinity(health) || health <= 0f)
			{
				return;
			}
			WriteFloat(handle, props + 8, HealthBoost);
		}
		catch
		{
		}
		finally
		{
			if (handle != IntPtr.Zero)
			{
				CloseHandle(handle);
			}
		}
	}

	private static void FillAmmo(Process game)
	{
		IntPtr handle = IntPtr.Zero;
		try
		{
			handle = OpenGame(game);
			if (handle == IntPtr.Zero)
			{
				return;
			}
			int module;
			int player;
			if (!FindPlayer(handle, game, out module, out player))
			{
				return;
			}
			int inventory = ReadInt(handle, player + InventoryOffset);
			if (!LooksPtr(inventory))
			{
				return;
			}
			int vtable = ReadInt(handle, inventory);
			if (vtable != module + InventoryVtableRva)
			{
				return;
			}
			int weapon = ReadInt(handle, inventory + ActiveWeaponOffset);
			if (LooksPtr(weapon) && ReadInt(handle, weapon + WeaponTypeOffset) == 0x31)
			{
				FillSlot(handle, inventory, weapon, 0);
				FillSlot(handle, inventory, weapon, 1);
			}
			FillGrenades(handle, inventory);
		}
		catch
		{
		}
		finally
		{
			if (handle != IntPtr.Zero)
			{
				CloseHandle(handle);
			}
		}
	}

	private static void FillSlot(IntPtr handle, int inventory, int weapon, int slot)
	{
		int basis = weapon + slot * SlotStride;
		int category = ReadInt(handle, basis + ClipCategoryOffset);
		int capacity = ReadInt(handle, basis + ClipCapacityOffset);
		int max = ReadInt(handle, basis + MaxBulletsOffset);
		if (max <= 0 && capacity > 0)
		{
			max = capacity * 10;
		}
		if (LooksPtr(category) && capacity > 0 && capacity <= 1000 && max >= capacity && max <= AmmoLimit)
		{
			if (ReadInt(handle, basis + ClipCountOffset) < capacity)
			{
				WriteInt(handle, basis + ClipCountOffset, capacity);
			}
			int info = FindReserve(handle, inventory, category);
			if (info != 0 && ReadInt(handle, info + ReserveCountOffset) < max)
			{
				WriteInt(handle, info + ReserveCountOffset, max);
			}
		}
	}

	private static void FillGrenades(IntPtr handle, int inventory)
	{
		int count = ReadInt(handle, inventory + GrenadeCountOffset);
		int array = ReadInt(handle, inventory + GrenadeArrayOffset);
		if (count > 0 && count <= 16 && LooksPtr(array))
		{
			for (int i = 0; i < count; i++)
			{
				FillGrenade(handle, ReadInt(handle, array + i * 4));
			}
		}
		FillGrenade(handle, ReadInt(handle, inventory + GrenadeInfoOffset));
	}

	private static void FillGrenade(IntPtr handle, int info)
	{
		if (!LooksPtr(info))
		{
			return;
		}
		int max = ReadInt(handle, info + CachedMaxOffset);
		if (max <= 0)
		{
			max = GrenadeMax;
		}
		if (max > AmmoLimit)
		{
			return;
		}
		if (ReadInt(handle, info + ReserveCountOffset) < max)
		{
			WriteInt(handle, info + ReserveCountOffset, max);
		}
	}

	private static int FindReserve(IntPtr handle, int inventory, int category)
	{
		string want = NormalizeBullet(ReadAscii(handle, category, 64));
		if (want.Length == 0)
		{
			return 0;
		}
		int count = ReadInt(handle, inventory + BulletCountOffset);
		int array = ReadInt(handle, inventory + BulletArrayOffset);
		if (count <= 0 || count > 64 || !LooksPtr(array))
		{
			return 0;
		}
		for (int i = 0; i < count; i++)
		{
			int info = ReadInt(handle, array + i * 4);
			if (!LooksPtr(info))
			{
				continue;
			}
			int name = ReadInt(handle, info);
			if (!LooksPtr(name))
			{
				continue;
			}
			if (NormalizeBullet(ReadAscii(handle, name, 64)) == want)
			{
				return info;
			}
		}
		return 0;
	}

	// Weapons keep the script spelling (bullet_RPG7_FP); the inventory stores the
	// lowercase backslash form, and the engine matches them case-insensitively.
	private static string NormalizeBullet(string name)
	{
		return name.Replace('/', '\\').ToLowerInvariant();
	}

	private static bool FindPlayer(IntPtr handle, Process game, out int module, out int player)
	{
		module = 0;
		player = 0;
		module = ModuleBase(game);
		if (module == 0)
		{
			return false;
		}
		int world = ReadInt(handle, module + WorldRva);
		if (!LooksPtr(world))
		{
			return false;
		}
		player = ReadInt(handle, world + PlayerOffset);
		return LooksPtr(player);
	}

	private static int ModuleBase(Process game)
	{
		IntPtr handle = IntPtr.Zero;
		try
		{
			handle = OpenProcess(0x0410, false, game.Id);
			if (handle == IntPtr.Zero)
			{
				return 0;
			}
			IntPtr[] modules = new IntPtr[256];
			int needed;
			if (!EnumProcessModulesEx(handle, modules, modules.Length * IntPtr.Size, out needed, 1))
			{
				return 0;
			}
			int count = needed / IntPtr.Size;
			if (count > modules.Length)
			{
				count = modules.Length;
			}
			for (int i = 0; i < count; i++)
			{
				System.Text.StringBuilder name = new System.Text.StringBuilder(260);
				if (GetModuleBaseName(handle, modules[i], name, name.Capacity) == 0)
				{
					continue;
				}
				if (!string.Equals(name.ToString(), "CloakNTEngine.dll", StringComparison.OrdinalIgnoreCase))
				{
					continue;
				}
				long address = modules[i].ToInt64();
				if (address > 0 && address < 0x80000000L)
				{
					return (int)address;
				}
			}
		}
		catch
		{
		}
		finally
		{
			if (handle != IntPtr.Zero)
			{
				CloseHandle(handle);
			}
		}
		return 0;
	}

	private static IntPtr OpenGame(Process game)
	{
		return OpenProcess(0x0438, false, game.Id);
	}

	private static bool LooksPtr(int value)
	{
		return value > 0x10000 && value < 0x7FFE0000;
	}

	private static bool Healthy(float value)
	{
		return !float.IsNaN(value) && !float.IsInfinity(value) && value >= 1f && value <= 10000f;
	}

	private static int ReadInt(IntPtr handle, int address)
	{
		byte[] buffer = new byte[4];
		int read;
		if (!ReadProcessMemory(handle, new IntPtr(address), buffer, 4, out read) || read != 4)
		{
			return 0;
		}
		return BitConverter.ToInt32(buffer, 0);
	}

	private static float ReadFloat(IntPtr handle, int address)
	{
		byte[] buffer = new byte[4];
		int read;
		if (!ReadProcessMemory(handle, new IntPtr(address), buffer, 4, out read) || read != 4)
		{
			return 0f;
		}
		return BitConverter.ToSingle(buffer, 0);
	}

	private static void WriteInt(IntPtr handle, int address, int value)
	{
		Write(handle, address, BitConverter.GetBytes(value));
	}

	private static void WriteFloat(IntPtr handle, int address, float value)
	{
		Write(handle, address, BitConverter.GetBytes(value));
	}

	private static void Write(IntPtr handle, int address, byte[] buffer)
	{
		int written;
		WriteProcessMemory(handle, new IntPtr(address), buffer, buffer.Length, out written);
	}

	private static string ReadAscii(IntPtr handle, int address, int max)
	{
		byte[] buffer = new byte[max];
		int read;
		if (!ReadProcessMemory(handle, new IntPtr(address), buffer, max, out read) || read <= 0)
		{
			return "";
		}
		int n = 0;
		while (n < read && buffer[n] != 0)
		{
			if (buffer[n] < 32 || buffer[n] > 126)
			{
				return "";
			}
			n++;
		}
		return Encoding.ASCII.GetString(buffer, 0, n);
	}
}
