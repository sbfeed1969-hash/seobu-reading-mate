// 서부 리딩 메이트 PC 앱 (Windows)
// - 처음 실행: 설치 창 → 내 PC(사용자 폴더)에 복사, 바탕화면·시작 메뉴 아이콘, 앱 목록(제거) 등록
// - 설치 뒤 실행: Edge(없으면 Chrome)의 앱 창으로 사이트를 엽니다 → 항상 최신 버전
// - /install [/quiet] · /uninstall [/quiet] 명령도 지원
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("서부 리딩 메이트")]
[assembly: AssemblyProduct("서부 리딩 메이트")]
[assembly: AssemblyDescription("서부 리딩 메이트 독서 데스크톱 앱")]
[assembly: AssemblyCompany("서부사료")]
[assembly: AssemblyVersion("1.1.0.0")]
[assembly: AssemblyFileVersion("1.1.0.0")]

internal static class ReadingMate
{
    private const string URL = "https://seobu-reading-mate.vercel.app/";
    private const string NAME = "서부 리딩 메이트";
    private const string VERSION = "1.1.0";
    private const string KEY = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\SeobuReadingMate";

    private static readonly string Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Programs\SeobuReadingMate");
    private static readonly string Exe = Path.Combine(Dir, "ReadingMate.exe");
    private static readonly string DeskLnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), NAME + ".lnk");
    private static readonly string MenuLnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), NAME + ".lnk");

    [DllImport("user32.dll")] private static extern bool SetProcessDPIAware();
    // 아이콘을 바꿔 다시 설치했을 때 바탕화면·시작 메뉴가 옛 아이콘을 계속 보여 주지 않도록 탐색기에 알림
    [DllImport("shell32.dll")] private static extern void SHChangeNotify(int eventId, uint flags, IntPtr item1, IntPtr item2);

    [STAThread]
    private static void Main(string[] args)
    {
        try { SetProcessDPIAware(); } catch { }
        string self = Assembly.GetExecutingAssembly().Location;
        string cmd = args.Length > 0 ? args[0].ToLower() : "";
        bool quiet = Array.Exists(args, x => x.ToLower() == "/quiet");
        if (cmd == "/uninstall") Uninstall(quiet);
        else if (cmd == "/install") { Install(self); if (!quiet) Launch(); }
        else if (string.Equals(Path.GetFullPath(self), Path.GetFullPath(Exe), StringComparison.OrdinalIgnoreCase)) Launch();
        else { Application.EnableVisualStyles(); Application.Run(new SetupForm(self)); }
    }

    // 앱 아이콘(여러 크기)을 실행 파일 안에서 꺼냄: 크기에 맞는 그림을 골라 쓰므로 흐릿하지 않음
    private static Icon AppIcon(int size)
    {
        try
        {
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("ReadingMate.app.ico"))
                if (s != null) return size > 0 ? new Icon(s, size, size) : new Icon(s);
        }
        catch { }
        try { return Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location); } catch { return null; }
    }

    private class SetupForm : Form
    {
        public SetupForm(string self)
        {
            Text = NAME + " 설치";
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(420, 250);
            BackColor = Color.FromArgb(10, 49, 144);
            ForeColor = Color.White;
            Font = new Font("맑은 고딕", 10f);
            Icon = AppIcon(0);

            var logo = new PictureBox { Location = new Point(28, 28), Size = new Size(64, 64), SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.Transparent };
            int px = (int)Math.Round(64 * DeviceDpi / 96.0);
            try { using (Icon ic = AppIcon(px >= 96 ? 128 : px >= 72 ? 96 : 64)) if (ic != null) logo.Image = ic.ToBitmap(); } catch { }

            var title = new Label { Text = NAME, Font = new Font("맑은 고딕", 16f, FontStyle.Bold), Location = new Point(108, 30), AutoSize = true };
            var sub = new Label { Text = "함께 성장하는 독서 파트너 · 데스크톱 앱", ForeColor = Color.FromArgb(201, 214, 255), Location = new Point(110, 66), AutoSize = true };
            bool installed = File.Exists(Exe);
            var info = new Label { Text = "✓ 바탕화면·시작 메뉴 아이콘으로 바로 실행\n✓ 자기 창에서 열리고 항상 최신 버전", Location = new Point(30, 112), Size = new Size(370, 48) };
            var go = new Button { Text = installed ? "다시 설치하고 열기" : "설치하기", Location = new Point(28, 180), Size = new Size(250, 44), FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(240, 138, 75), ForeColor = Color.White, Font = new Font("맑은 고딕", 11f, FontStyle.Bold), Cursor = Cursors.Hand };
            go.FlatAppearance.BorderSize = 0;
            var cancel = new Button { Text = "취소", Location = new Point(290, 180), Size = new Size(102, 44), FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(43, 79, 216), ForeColor = Color.FromArgb(214, 222, 250), Cursor = Cursors.Hand };
            cancel.FlatAppearance.BorderSize = 0;

            go.Click += delegate
            {
                go.Enabled = false; go.Text = "설치 중…"; Refresh();
                try { Install(self); Launch(); Close(); }
                catch (Exception ex)
                {
                    go.Enabled = true; go.Text = "설치하기";
                    MessageBox.Show("설치하지 못했어요.\n" + ex.Message, NAME, MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                }
            };
            cancel.Click += delegate { Close(); };
            AcceptButton = go;
            CancelButton = cancel;
            Controls.AddRange(new Control[] { logo, title, sub, info, go, cancel });
        }
    }

    private static string FindBrowser()
    {
        string pf86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
        string pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        foreach (string p in new[] {
            Path.Combine(pf86, @"Microsoft\Edge\Application\msedge.exe"),
            Path.Combine(pf, @"Microsoft\Edge\Application\msedge.exe"),
            Path.Combine(pf, @"Google\Chrome\Application\chrome.exe"),
            Path.Combine(pf86, @"Google\Chrome\Application\chrome.exe"),
            Path.Combine(local, @"Google\Chrome\Application\chrome.exe") })
            if (File.Exists(p)) return p;
        foreach (string n in new[] { "msedge.exe", "chrome.exe" })
        {
            object v = Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\" + n, "", null);
            if (v != null && File.Exists(v.ToString())) return v.ToString();
        }
        return null;
    }

    public static void Launch()
    {
        string browser = FindBrowser();
        try
        {
            if (browser != null) Process.Start(new ProcessStartInfo(browser, "--app=" + URL + " --window-size=1280,860 --no-first-run") { UseShellExecute = false });
            else Process.Start(URL);
        }
        catch (Exception ex)
        {
            MessageBox.Show("앱을 열지 못했어요.\n" + ex.Message, NAME, MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
        }
    }

    private static void Shortcut(string lnk, string target)
    {
        try { File.Delete(lnk); } catch { } // 옛 바로가기를 지우고 새로 만들어 새 아이콘이 바로 보이게
        Type t = Type.GetTypeFromProgID("WScript.Shell");
        object sh = Activator.CreateInstance(t);
        object l = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, sh, new object[] { lnk });
        Type lt = l.GetType();
        lt.InvokeMember("TargetPath", BindingFlags.SetProperty, null, l, new object[] { target });
        lt.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, l, new object[] { Dir });
        lt.InvokeMember("IconLocation", BindingFlags.SetProperty, null, l, new object[] { target + ",0" });
        lt.InvokeMember("Description", BindingFlags.SetProperty, null, l, new object[] { NAME });
        lt.InvokeMember("Save", BindingFlags.InvokeMethod, null, l, null);
        Marshal.FinalReleaseComObject(l);
        Marshal.FinalReleaseComObject(sh);
    }

    public static void Install(string self)
    {
        Directory.CreateDirectory(Dir);
        if (!string.Equals(Path.GetFullPath(self), Path.GetFullPath(Exe), StringComparison.OrdinalIgnoreCase))
            File.Copy(self, Exe, true);
        Shortcut(DeskLnk, Exe);
        Shortcut(MenuLnk, Exe);
        using (RegistryKey k = Registry.CurrentUser.CreateSubKey(KEY))
        {
            k.SetValue("DisplayName", NAME);
            k.SetValue("DisplayIcon", Exe + ",0");
            k.SetValue("DisplayVersion", VERSION);
            k.SetValue("Publisher", "서부사료");
            k.SetValue("InstallLocation", Dir);
            k.SetValue("UninstallString", "\"" + Exe + "\" /uninstall");
            k.SetValue("NoModify", 1, RegistryValueKind.DWord);
            k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
            k.SetValue("EstimatedSize", (int)(new FileInfo(Exe).Length / 1024 + 1), RegistryValueKind.DWord);
        }
        try { SHChangeNotify(0x08000000 /* SHCNE_ASSOCCHANGED */, 0, IntPtr.Zero, IntPtr.Zero); } catch { }
    }

    private static void Uninstall(bool quiet)
    {
        if (!quiet && MessageBox.Show(NAME + " 앱을 PC에서 지울까요?", NAME, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        try { File.Delete(DeskLnk); } catch { }
        try { File.Delete(MenuLnk); } catch { }
        try { Registry.CurrentUser.DeleteSubKeyTree(KEY); } catch { }
        try
        {
            Process.Start(new ProcessStartInfo("cmd.exe", "/c timeout /t 2 /nobreak >nul & rmdir /s /q \"" + Dir + "\"") { CreateNoWindow = true, UseShellExecute = false });
        }
        catch { }
        try { SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero); } catch { }
        if (!quiet) MessageBox.Show(NAME + " 앱을 지웠어요.", NAME, MessageBoxButtons.OK, MessageBoxIcon.Information);
    }
}
