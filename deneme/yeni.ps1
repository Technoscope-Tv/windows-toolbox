$c = "HKCU:\Software\Classes"
function K($p){ if(-not(Test-Path "$c\$p")){ New-Item -Path "$c\$p" -Force | Out-Null }; "$c\$p" }
# A: yeni uzanti + MenuText
Set-Item (K ".kk1") "Kk1.Sinif"; Set-Item (K "Kk1.Sinif") "SinifAdiA"
Set-ItemProperty (K ".kk1\ShellNew") NullFile ""; Set-ItemProperty (K ".kk1\ShellNew") MenuText "MenuMetniA"
# B: var olan .txt + MenuText
Set-ItemProperty (K ".txt\ShellNew") NullFile ""; Set-ItemProperty (K ".txt\ShellNew") MenuText "MenuMetniTXT"
# C: var olan .bmp sinifina FriendlyTypeName
$bmp = (Get-ItemProperty "Registry::HKEY_CLASSES_ROOT\.bmp").'(default)'
"bmp sinifi: $bmp"
Set-ItemProperty (K $bmp) FriendlyTypeName "SinifAdiBMP"
# D: yeni uzanti, MenuText yok
Set-Item (K ".kk2") "Kk2.Sinif"; Set-Item (K "Kk2.Sinif") "SinifAdiD"; Set-ItemProperty (K ".kk2\ShellNew") NullFile ""
Add-Type -ReferencedAssemblies System.Windows.Forms -TypeDefinition @'
using System; using System.Text; using System.Collections.Generic; using System.Runtime.InteropServices;
public static class M {
 [ComImport, Guid("000214E6-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface IShellFolder { void a(); void b(); void c(); void d(); void e(); [PreserveSig] int CreateViewObject(IntPtr w, ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object o); }
 [ComImport, Guid("000214F4-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface IContextMenu2 { [PreserveSig] int QueryContextMenu(IntPtr m, uint i, uint first, uint last, uint f); [PreserveSig] int InvokeCommand(IntPtr p); [PreserveSig] int GetCommandString(UIntPtr id, uint f, IntPtr r, IntPtr n, uint c); [PreserveSig] int HandleMenuMsg(uint msg, IntPtr w, IntPtr l); }
 [DllImport("shell32.dll")] static extern int SHGetDesktopFolder(out IShellFolder f);
 [DllImport("user32.dll")] static extern IntPtr CreatePopupMenu();
 [DllImport("user32.dll")] static extern int GetMenuItemCount(IntPtr m);
 [DllImport("user32.dll")] static extern IntPtr GetSubMenu(IntPtr m, int i);
 [DllImport("user32.dll", CharSet=CharSet.Unicode)] static extern int GetMenuString(IntPtr m, uint i, StringBuilder s, int n, uint f);
 public static string[] Run() {
  var l = new List<string>(); IShellFolder d; SHGetDesktopFolder(out d);
  var w = new System.Windows.Forms.Form(); var iid = new Guid("000214E4-0000-0000-C000-000000000046"); object o; d.CreateViewObject(w.Handle, ref iid, out o);
  if (o == null) return new[]{"menu yok " + w.Handle}; var cm = (IContextMenu2)o; var m = CreatePopupMenu(); cm.QueryContextMenu(m, 0, 1, 0x7FFF, 0);
  for (int i = 0; i < GetMenuItemCount(m); i++) {
   var s = new StringBuilder(256); GetMenuString(m, (uint)i, s, 256, 0x400); var sub = GetSubMenu(m, i);
   l.Add("UST " + s);
   if (sub != IntPtr.Zero) { cm.HandleMenuMsg(0x117, sub, (IntPtr)i);
    for (int j = 0; j < GetMenuItemCount(sub); j++) { var t = new StringBuilder(256); GetMenuString(sub, (uint)j, t, 256, 0x400); l.Add("   ALT " + t); } }
  }
  return l.ToArray();
 }
}
'@
try { "--- 1"; [M]::Run(); Start-Sleep 5; "--- 2"; [M]::Run() } catch { $_.Exception.ToString() }
