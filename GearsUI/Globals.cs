
using Microsoft.Win32;

namespace Bolsover.Gears
{
    public class Globals
    {
        public static readonly string InstallPath = (string) Registry.GetValue(
            @"HKEY_LOCAL_MACHINE\SOFTWARE\Alibre Design Add-Ons\",
            "{305297BD-DE8D-4F36-86A4-AA5E69538A69}", "");
        
        
    }
}