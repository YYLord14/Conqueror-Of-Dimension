using System;
using System.IO;
using System.Runtime.InteropServices;
using UnityEngine;

namespace ConquerorOfDimension.Core
{
    /// <summary>
    /// Windows standalone sürümünde görev çubuğu ve pencere simgesini app_icon.ico olarak ayarlar.
    /// </summary>
    public static class RuntimeTaskbarIconSetter
    {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        private const int WM_SETICON = 0x0080;
        private const int ICON_SMALL = 0;
        private const int ICON_BIG = 1;
        private const uint IMAGE_ICON = 1;
        private const uint LR_LOADFROMFILE = 0x0010;
        private const uint LR_DEFAULTSIZE = 0x0040;

        [DllImport("user32.dll")]
        private static extern IntPtr GetActiveWindow();

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern IntPtr LoadImage(IntPtr hInst, string lpszName, uint uType, int cxDesired, int cyDesired, uint fuLoad);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void ApplyWindowsTaskbarIcon()
        {
            try
            {
                string icoPath = Path.Combine(Application.streamingAssetsPath, "app_icon.ico");
                if (!File.Exists(icoPath)) return;

                IntPtr hwnd = GetActiveWindow();
                if (hwnd == IntPtr.Zero) return;

                IntPtr hIconSmall = LoadImage(IntPtr.Zero, icoPath, IMAGE_ICON, 16, 16, LR_LOADFROMFILE);
                IntPtr hIconBig = LoadImage(IntPtr.Zero, icoPath, IMAGE_ICON, 0, 0, LR_LOADFROMFILE | LR_DEFAULTSIZE);
                if (hIconSmall != IntPtr.Zero) SendMessage(hwnd, WM_SETICON, (IntPtr)ICON_SMALL, hIconSmall);
                if (hIconBig != IntPtr.Zero) SendMessage(hwnd, WM_SETICON, (IntPtr)ICON_BIG, hIconBig);
            }
            catch
            {
                // İkon ayarlanamazsa sessizce geç
            }
        }
#endif
    }
}
