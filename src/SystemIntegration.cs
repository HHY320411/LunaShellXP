using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows.Forms;

namespace LunaShell
{
    internal partial class ShellController
    {
        private XpSecurityCenterDialog securityCenterDialog;
        private bool logoffPending;
        private XpLogoffScreenForm logoffScreen;

        public void ShowSecurityCenter(IWin32Window ownerHint)
        {
            if (shuttingDown) return;
            if (securityCenterDialog != null && !securityCenterDialog.IsDisposed)
            {
                try { securityCenterDialog.Activate(); } catch { }
                return;
            }
            using (XpSecurityCenterDialog dlg = new XpSecurityCenterDialog(this))
            {
                securityCenterDialog = dlg;
                try { ShowDialog(dlg, ownerHint); }
                finally { securityCenterDialog = null; }
            }
        }

        public void ShowSoundProperties(IWin32Window ownerHint)
        {
            if (shuttingDown) return;
            using (XpSoundPropertiesDialog dlg = new XpSoundPropertiesDialog())
                ShowDialog(dlg, ownerHint);
        }

        /// <summary>
        /// The only safe management route for real protection settings: restore Windows 11
        /// first, then let Microsoft's own Windows Security app open untouched by our shield.
        /// </summary>
        public void ReturnToWindowsSecurity()
        {
            if (IsActive) Deactivate();
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo("windowsdefender:");
                psi.UseShellExecute = true;
                Process.Start(psi);
            }
            catch (Exception ex)
            {
                Log.Write("打开 Windows 安全中心失败: " + ex.Message);
                try { XpMessageBox.Error(null, "未能打开 Windows 11 安全中心。\r\n\r\n请通过 Windows 11 开始菜单 → 设置 → 隐私和安全性 → Windows 安全中心 打开。\r\n\r\n" + ex.Message, "Windows 安全中心"); } catch { }
            }
        }

        public void ShowLogoffDialog(IWin32Window ownerHint)
        {
            if (shuttingDown) return;
            using (XpLogoffDialog dlg = new XpLogoffDialog(this)) ShowDialog(dlg, ownerHint);
        }

        /// <summary>
        /// Confirmed, non-forced Windows logoff. Our own unsaved documents are checked first.
        /// A short XP transition is shown, then it is CLOSED before calling ExitWindowsEx so
        /// it can never cover another application's save/block prompt during logoff.
        /// </summary>
        public void RequestWindowsLogoff()
        {
            if (shuttingDown || logoffPending) return;
            DialogResult r = XpMessageBox.Show(GetDialogOwner(Taskbar),
                "注销 Windows 会结束当前用户会话，并显示 Windows 11 登录界面。\r\n\r\n请先保存所有打开的工作。未保存的更改可能丢失。\r\n\r\n是否继续？",
                "注销 Windows", XpMessageButtons.OKCancel, XpMessageIcon.Warning);
            if (r != DialogResult.OK) return;
            try
            {
                foreach (XpWindowForm w in new List<XpWindowForm>(windows))
                {
                    if (w.IsDisposed) continue;
                    if (w is XpNotepadForm && !((XpNotepadForm)w).ConfirmClose()) return;
                }
            }
            catch (Exception ex)
            {
                Log.Write("注销前检查未保存文档失败: " + ex.Message);
                return;
            }
            HideStartMenu();
            logoffPending = true;
            logoffScreen = new XpLogoffScreenForm(this);
            try
            {
                logoffScreen.Show();
                logoffScreen.Refresh();
            }
            catch (Exception ex)
            {
                Log.Write("显示注销过渡画面失败: " + ex.Message);
                try { logoffScreen.Dispose(); } catch { }
                logoffScreen = null;
                CommitWindowsLogoff(null);
            }
        }

        public void CommitWindowsLogoff(XpLogoffScreenForm overlay)
        {
            if (!logoffPending || shuttingDown) return;
            if (overlay != null)
            {
                try { overlay.Close(); } catch { }
                try { overlay.Dispose(); } catch { }
                if (ReferenceEquals(logoffScreen, overlay)) logoffScreen = null;
            }
            int error;
            if (!WindowsLogoffNative.RequestLogoff(out error))
            {
                logoffPending = false;
                Log.Write("请求 Windows 注销失败，Win32 " + error);
                string hint = error == 1300 ? "\r\n当前账户没有注销所需的 SeShutdownPrivilege 权限。" : "\r\nWin32 错误码: " + error;
                try { XpMessageBox.Error(GetDialogOwner(Taskbar), "Windows 无法开始注销。" + hint + "\r\n\r\nWindows 仍保持登录状态。请保存工作后使用 Windows 11 开始菜单注销。", "注销 Windows"); } catch { }
            }
        }

        public void OnWindowsLogoffCancelled()
        {
            if (!logoffPending) return;
            logoffPending = false;
            if (logoffScreen != null && !logoffScreen.IsDisposed)
            {
                try { logoffScreen.Close(); } catch { }
                try { logoffScreen.Dispose(); } catch { }
            }
            logoffScreen = null;
            Log.Write("Windows 注销被取消或未完成。");
            try { XpMessageBox.Info(GetDialogOwner(Taskbar), "注销已取消，Windows 仍保持登录状态。\r\n可能是有程序阻止了注销。请保存工作后重试，或使用 Windows 11 开始菜单注销。", "注销 Windows"); } catch { }
        }
    }
}
