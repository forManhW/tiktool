// Nghe phím và chuột cho lớp phủ Phá Live, chạy nền, KHÔNG chặn hay sửa phím.
// Dùng Raw Input (RIDEV_INPUTSINK) nên vẫn nhận khi game bắn súng đang ở trên cùng và khóa con trỏ.
// Ghi ra stdout, mỗi dòng một sự kiện:
//   k <tên phím>   nhấn phím (không lặp khi giữ phím): Space, A..Z, 0..9, Enter, Backspace, Escape
//   c              click chuột trái
//   m <dx> <dy>    tổng độ di chuột tương đối, gộp mỗi 30 ms
// Tự thoát khi stdin đóng (TikTool tắt), nên không bao giờ chạy mồ côi.
// Không ghi file, không gửi mạng. Build: scripts/build-nghe-phim.ps1
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

static class NghePhim
{
    [StructLayout(LayoutKind.Sequential)]
    struct RAWINPUTDEVICE { public ushort UsagePage; public ushort Usage; public uint Flags; public IntPtr Target; }

    [StructLayout(LayoutKind.Sequential)]
    struct RAWINPUTHEADER { public uint Type; public uint Size; public IntPtr Device; public IntPtr WParam; }

    [StructLayout(LayoutKind.Explicit)]
    struct RAWMOUSE
    {
        [FieldOffset(0)] public ushort Flags;
        [FieldOffset(4)] public ushort ButtonFlags;
        [FieldOffset(6)] public ushort ButtonData;
        [FieldOffset(8)] public uint RawButtons;
        [FieldOffset(12)] public int LastX;
        [FieldOffset(16)] public int LastY;
        [FieldOffset(20)] public uint ExtraInformation;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct RAWKEYBOARD { public ushort MakeCode; public ushort Flags; public ushort Reserved; public ushort VKey; public uint Message; public uint ExtraInformation; }

    [DllImport("user32.dll", SetLastError = true)]
    static extern bool RegisterRawInputDevices(RAWINPUTDEVICE[] devices, uint count, uint size);

    [DllImport("user32.dll")]
    static extern uint GetRawInputData(IntPtr hRawInput, uint command, IntPtr data, ref uint size, uint headerSize);

    const int WM_INPUT = 0x00FF;
    const uint RID_INPUT = 0x10000003;
    const uint RIDEV_INPUTSINK = 0x00000100;
    const uint RIM_TYPEMOUSE = 0, RIM_TYPEKEYBOARD = 1;
    const ushort MOUSE_MOVE_ABSOLUTE = 0x01;
    const ushort RI_MOUSE_LEFT_BUTTON_DOWN = 0x0001;
    const ushort RI_KEY_BREAK = 0x01;

    static readonly object khoa = new object();
    static int tongX, tongY;
    static readonly HashSet<ushort> dangGiu = new HashSet<ushort>();

    static void Ghi(string dong) { lock (khoa) { Console.Out.WriteLine(dong); } }

    static string TenPhim(ushort vk)
    {
        if (vk == 0x20) return "Space";
        if (vk == 0x0D) return "Enter";
        if (vk == 0x08) return "Backspace";
        if (vk == 0x1B) return "Escape";
        if (vk >= 0x30 && vk <= 0x39) return ((char)vk).ToString();
        if (vk >= 0x41 && vk <= 0x5A) return ((char)vk).ToString();
        if (vk >= 0x60 && vk <= 0x69) return ((char)('0' + vk - 0x60)).ToString(); // phím số bên phải
        return null; // phím khác không cần cho hiệu ứng nào, bỏ qua
    }

    class CuaSoAn : NativeWindow
    {
        public CuaSoAn()
        {
            var cp = new CreateParams { Parent = new IntPtr(-3) }; // HWND_MESSAGE: cửa sổ ẩn chỉ nhận message
            CreateHandle(cp);
            var ds = new[]
            {
                new RAWINPUTDEVICE { UsagePage = 0x01, Usage = 0x02, Flags = RIDEV_INPUTSINK, Target = Handle }, // chuột
                new RAWINPUTDEVICE { UsagePage = 0x01, Usage = 0x06, Flags = RIDEV_INPUTSINK, Target = Handle }  // bàn phím
            };
            if (!RegisterRawInputDevices(ds, (uint)ds.Length, (uint)Marshal.SizeOf(typeof(RAWINPUTDEVICE))))
                Ghi("loi dang-ky " + Marshal.GetLastWin32Error());
            else
                Ghi("san-sang");
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_INPUT) DocInput(m.LParam);
            base.WndProc(ref m);
        }
    }

    static void DocInput(IntPtr hRaw)
    {
        uint headerSize = (uint)Marshal.SizeOf(typeof(RAWINPUTHEADER)), size = 0;
        GetRawInputData(hRaw, RID_INPUT, IntPtr.Zero, ref size, headerSize);
        if (size == 0) return;
        IntPtr buf = Marshal.AllocHGlobal((int)size);
        try
        {
            if (GetRawInputData(hRaw, RID_INPUT, buf, ref size, headerSize) != size) return;
            var header = (RAWINPUTHEADER)Marshal.PtrToStructure(buf, typeof(RAWINPUTHEADER));
            IntPtr than = new IntPtr(buf.ToInt64() + headerSize);
            if (header.Type == RIM_TYPEMOUSE)
            {
                var ms = (RAWMOUSE)Marshal.PtrToStructure(than, typeof(RAWMOUSE));
                if ((ms.Flags & MOUSE_MOVE_ABSOLUTE) == 0 && (ms.LastX != 0 || ms.LastY != 0))
                    lock (khoa) { tongX += ms.LastX; tongY += ms.LastY; }
                if ((ms.ButtonFlags & RI_MOUSE_LEFT_BUTTON_DOWN) != 0) Ghi("c");
            }
            else if (header.Type == RIM_TYPEKEYBOARD)
            {
                var kb = (RAWKEYBOARD)Marshal.PtrToStructure(than, typeof(RAWKEYBOARD));
                bool nha = (kb.Flags & RI_KEY_BREAK) != 0;
                if (nha) { dangGiu.Remove(kb.VKey); return; }
                if (!dangGiu.Add(kb.VKey)) return; // đang giữ phím: Windows lặp lại, chỉ tính lần đầu
                string ten = TenPhim(kb.VKey);
                if (ten != null) Ghi("k " + ten);
            }
        }
        finally { Marshal.FreeHGlobal(buf); }
    }

    [STAThread]
    static void Main()
    {
        Console.Out.Flush();
        var outw = new System.IO.StreamWriter(Console.OpenStandardOutput()) { AutoFlush = true };
        Console.SetOut(outw);

        // TikTool đóng stdin (hoặc bị tắt) thì thoát theo
        var canh = new Thread(() => { try { while (Console.In.Read() >= 0) { } } catch { } Environment.Exit(0); }) { IsBackground = true };
        canh.Start();

        var cuaSo = new CuaSoAn();
        var nhip = new System.Windows.Forms.Timer { Interval = 30 };
        nhip.Tick += (s, e) =>
        {
            int x, y;
            lock (khoa) { x = tongX; y = tongY; tongX = 0; tongY = 0; }
            if (x != 0 || y != 0) Ghi("m " + x + " " + y);
        };
        nhip.Start();
        Application.Run();
        GC.KeepAlive(cuaSo);
    }
}
