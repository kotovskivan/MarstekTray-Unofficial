// Marstek Tray (unofficial) — shortcut in the Start menu (so the program can be opened like any app), no admin rights.
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;
using System.Windows.Forms;

namespace MarstekTray
{
    static class Shortcut
    {
        [ComImport, Guid("00021401-0000-0000-C000-000000000046")]
        class ShellLink { }

        [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("000214F9-0000-0000-C000-000000000046")]
        interface IShellLinkW
        {
            void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszFile, int cchMaxPath, IntPtr pfd, int fFlags);
            void GetIDList(out IntPtr ppidl);
            void SetIDList(IntPtr pidl);
            void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszName, int cchMaxName);
            void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string pszName);
            void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszDir, int cchMaxPath);
            void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string pszDir);
            void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszArgs, int cchMaxPath);
            void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string pszArgs);
            void GetHotkey(out short pwHotkey);
            void SetHotkey(short wHotkey);
            void GetShowCmd(out int piShowCmd);
            void SetShowCmd(int iShowCmd);
            void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszIconPath, int cchIconPath, out int piIcon);
            void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string pszIconPath, int iIcon);
            void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string pszPathRel, int dwReserved);
            void Resolve(IntPtr hwnd, int fFlags);
            void SetPath([MarshalAs(UnmanagedType.LPWStr)] string pszFile);
        }

        public static string LinkPath
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Marstek Tray (unofficial).lnk"); }
        }

        // create it, or point it at this exe if the exe was moved
        public static void Ensure()
        {
#if DEMO || PROBA
            if (LinkPath.Length > 0) return;
#endif
            try
            {
                string exe = Application.ExecutablePath;
                if (File.Exists(LinkPath))
                {
                    IShellLinkW old = (IShellLinkW)new ShellLink();
                    ((IPersistFile)old).Load(LinkPath, 0);
                    StringBuilder sb = new StringBuilder(1024);
                    old.GetPath(sb, sb.Capacity, IntPtr.Zero, 0);
                    if (string.Equals(sb.ToString(), exe, StringComparison.OrdinalIgnoreCase)) return;
                }
                IShellLinkW link = (IShellLinkW)new ShellLink();
                link.SetPath(exe);
                link.SetWorkingDirectory(Path.GetDirectoryName(exe));
                link.SetDescription("Marstek Tray (unofficial)");
                link.SetIconLocation(exe, 0);
                ((IPersistFile)link).Save(LinkPath, true);
                Log.Write("start menu shortcut: " + LinkPath);
            }
            catch (Exception e) { Log.Write("shortcut: " + e.Message); }
        }
    }
}
