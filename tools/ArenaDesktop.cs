using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;

// A capture belongs to a private Windows desktop from process creation to exit.
// The desktop is never activated. Do not retry on the input desktop.
public static class ArenaDesktop
{
	[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
	struct Startup
	{
		public int Size;
		public string Reserved, Desktop, Title;
		public int X, Y, Width, Height, CharsX, CharsY, Fill, Flags;
		public short Show, ReservedSize;
		public IntPtr ReservedPtr, Input, Output, Error;
	}

	[StructLayout(LayoutKind.Sequential)]
	struct Child
	{
		public IntPtr Process, Thread;
		public uint Pid, Tid;
	}

	delegate bool Visit(IntPtr window, IntPtr context);

	[DllImport("user32", CharSet = CharSet.Unicode, SetLastError = true)]
	static extern IntPtr CreateDesktop(string name, IntPtr device, IntPtr devmode, uint flags, uint access, IntPtr attrs);
	[DllImport("user32", SetLastError = true)]
	static extern IntPtr OpenInputDesktop(uint flags, bool inherit, uint access);
	[DllImport("user32")]
	static extern bool CloseDesktop(IntPtr desktop);
	[DllImport("user32", CharSet = CharSet.Unicode, SetLastError = true)]
	static extern bool GetUserObjectInformation(IntPtr handle, int index, StringBuilder value, uint length, out uint needed);
	[DllImport("user32", SetLastError = true)]
	static extern IntPtr GetThreadDesktop(uint id);
	[DllImport("kernel32")]
	static extern uint GetCurrentThreadId();
	[DllImport("user32")]
	static extern bool EnumDesktopWindows(IntPtr desktop, Visit callback, IntPtr context);
	[DllImport("user32")]
	static extern uint GetWindowThreadProcessId(IntPtr window, out uint pid);
	[DllImport("user32")]
	static extern IntPtr GetForegroundWindow();
	[DllImport("kernel32", SetLastError = true, CharSet = CharSet.Unicode)]
	static extern bool CreateProcess(string app, StringBuilder args, IntPtr proc, IntPtr thread,
		bool inherit, uint flags, IntPtr env, string cwd, ref Startup info, out Child child);
	[DllImport("kernel32")]
	static extern uint WaitForSingleObject(IntPtr handle, uint ms);
	[DllImport("kernel32", SetLastError = true)]
	static extern bool GetExitCodeProcess(IntPtr process, out int exit);
	[DllImport("kernel32")]
	static extern bool CloseHandle(IntPtr handle);

	const uint Read = 1, CreateWindow = 2, NoConsole = 0x08000000;
	static string Name(IntPtr desktop)
	{
		var value = new StringBuilder(256);
		if (desktop == IntPtr.Zero || !GetUserObjectInformation(desktop, 2, value, 512, out _))
			throw new Win32Exception(Marshal.GetLastWin32Error());
		return value.ToString();
	}

	public static void Verify(string expected)
	{
		if (Name(GetThreadDesktop(GetCurrentThreadId())) != expected)
			throw new InvalidOperationException("The capture desktop is unavailable.");
		CheckInactive(expected);
	}

	static void CheckInactive(string name)
	{
		var active = OpenInputDesktop(0, false, Read);
		if (active == IntPtr.Zero) throw new Win32Exception(Marshal.GetLastWin32Error());
		try
		{
			if (Name(active) == name) throw new InvalidOperationException("The requested desktop is interactive.");
		}
		finally { CloseDesktop(active); }
	}

	// Godot and capture paths have no embedded quotes or trailing directory separators.
	static StringBuilder Command(string exe, string[] args)
	{
		var command = new StringBuilder().Append('"').Append(exe).Append('"');
		foreach (var arg in args)
		{
			if (arg.Contains("\"") || arg.EndsWith("\\") || arg.Contains("\0"))
				throw new ArgumentException("Unsupported capture argument.");
			command.Append(" \"").Append(arg).Append('"');
		}
		return command;
	}

	static void Run(IntPtr desktop, string name, string exe, string[] args, bool render)
	{
		var info = new Startup { Size = Marshal.SizeOf<Startup>(), Desktop = name, Flags = 1, Show = 0 };
		CheckInactive(name);
		if (!CreateProcess(exe, Command(exe, args), IntPtr.Zero, IntPtr.Zero, false,
				NoConsole, IntPtr.Zero, null, ref info, out var child))
			throw new Win32Exception(Marshal.GetLastWin32Error());
		try
		{
			bool seen = false;
			Visit inspect = (window, _) => {
				GetWindowThreadProcessId(window, out var owner);
				seen |= owner == child.Pid;
				return !seen;
			};
			while (true)
			{
				uint state = WaitForSingleObject(child.Process, 40);
				if (state == 0) break;
				if (state != 258) throw new InvalidOperationException("Capture wait failed.");
				if (!render) continue;
				if (!seen) EnumDesktopWindows(desktop, inspect, IntPtr.Zero);
				GetWindowThreadProcessId(GetForegroundWindow(), out var front);
				if (front == child.Pid) throw new InvalidOperationException("Capture received desktop focus.");
			}
			CheckInactive(name);
			if (!GetExitCodeProcess(child.Process, out var exit) || exit != 0)
				throw new InvalidOperationException("Capture process failed: " + exit);
			if (render && !seen) throw new InvalidOperationException("No window verified on the private desktop.");
		}
		finally { CloseHandle(child.Thread); CloseHandle(child.Process); }
	}

	public static void Capture(string pwsh, string probe, string exe, string[] args)
	{
		string name = "ArenaReview_" + Guid.NewGuid().ToString("N");
		var desktop = CreateDesktop(name, IntPtr.Zero, IntPtr.Zero, 0, Read | CreateWindow, IntPtr.Zero);
		if (desktop == IntPtr.Zero) throw new Win32Exception(Marshal.GetLastWin32Error());
		try
		{
			if (Name(desktop) != name) throw new InvalidOperationException("Desktop mismatch.");
			Run(desktop, name, pwsh, new[] { "-NoLogo", "-NoProfile", "-NonInteractive", "-File", probe, "-VerifyDesktop", name }, false);
			Console.WriteLine("Non-input desktop verified by child process.");
			if (String.IsNullOrEmpty(exe)) return;
			Run(desktop, name, exe, args, true);
			Console.WriteLine("Window verified on private desktop. No foreground activation observed.");
		}
		finally { CloseDesktop(desktop); }
	}
}
