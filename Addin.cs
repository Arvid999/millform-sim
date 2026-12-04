using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;
using SolidWorks.Interop.sldworks;
using SolidWorks.Interop.swconst;
using SolidWorks.Interop.swpublished;

namespace MillformSw
{
    [Guid("C3A1B5E2-7D44-4F1A-9C2E-6B8A0F2D4E17"), ComVisible(true), ProgId("MillformSw.Addin")]
    public class Addin : ISwAddin
    {
        private const int GroupId = 25110;
        private ISldWorks swApp;
        private int cookie;
        private ICommandManager cmdMgr;
        private ITaskpaneView taskPane;
        private MillformWindow window;

        [ComRegisterFunction]
        public static void Register(Type t)
        {
            try
            {
                string path = @"SOFTWARE\SolidWorks\Addins\{" + t.GUID + "}";
                using (RegistryKey key = Registry.LocalMachine.CreateSubKey(path))
                {
                    key.SetValue(null, 1);
                    key.SetValue("Description", "MILLFORM");
                    key.SetValue("Title", "MILLFORM");
                }
            }
            catch { }
        }

        [ComUnregisterFunction]
        public static void Unregister(Type t)
        {
            try { Registry.LocalMachine.DeleteSubKey(@"SOFTWARE\SolidWorks\Addins\{" + t.GUID + "}", false); }
            catch { }
        }

        public bool ConnectToSW(object ThisSW, int Cookie)
        {
            swApp = (ISldWorks)ThisSW;
            cookie = Cookie;
            swApp.SetAddinCallbackInfo2(0, this, cookie);
            cmdMgr = swApp.GetCommandManager(cookie);
            int openId;
            int stepId;
            BuildGroup(out openId, out stepId);
            BuildTab((int)swDocumentTypes_e.swDocPART, openId, stepId);
            BuildTab((int)swDocumentTypes_e.swDocASSEMBLY, openId, stepId);
            try
            {
                taskPane = swApp.CreateTaskpaneView2("", "MILLFORM");
                taskPane.AddControl("MillformSw.MillformHost", "");
            }
            catch { }
            return true;
        }

        public bool DisconnectFromSW()
        {
            try
            {
                if (window != null && !window.IsDisposed) window.Close();
                if (taskPane != null) taskPane.DeleteView();
                if (cmdMgr != null)
                {
                    cmdMgr.RemoveCommandGroup(GroupId);
                    cmdMgr.RemoveCommandTab((int)swDocumentTypes_e.swDocPART, "MILLFORM");
                    cmdMgr.RemoveCommandTab((int)swDocumentTypes_e.swDocASSEMBLY, "MILLFORM");
                }
            }
            catch { }
            return true;
        }

        private void BuildGroup(out int openId, out int stepId)
        {
            openId = 0;
            stepId = 0;
            cmdMgr.RemoveCommandGroup(GroupId);
            int errors = 0;
            ICommandGroup group = cmdMgr.CreateCommandGroup2(GroupId, "MILLFORM", "Platformning", "", -1, true, ref errors);
            if (group == null) return;
            int menuAndBar = (int)(swCommandItemType_e.swMenuItem | swCommandItemType_e.swToolbarItem);
            openId = group.AddCommandItem2("Oppna MILLFORM", -1, "Oppna fonstret", "Oppna MILLFORM", 0, "OnOpenMillform", "", 0, menuAndBar);
            stepId = group.AddCommandItem2("Exportera STEP", -1, "Spara STEP", "Exportera STEP", 1, "OnExportStep", "", 1, menuAndBar);
            group.HasMenu = true;
            group.HasToolbar = true;
            group.Activate();
        }

        private void BuildTab(int docType, int openId, int stepId)
        {
            if (openId == 0 && stepId == 0) return;
            cmdMgr.RemoveCommandTab(docType, "MILLFORM");
            ICommandTab tab = cmdMgr.AddCommandTab(docType, "MILLFORM");
            if (tab == null) return;
            ICommandTabBox box = tab.AddCommandTabBox();
            int text = (int)swCommandTabButtonTextDisplay_e.swCommandTabButton_TextBelow;
            box.AddCommands(new int[] { openId, stepId }, new int[] { text, text });
        }

        public void OnOpenMillform()
        {
            if (window == null || window.IsDisposed)
            {
                window = new MillformWindow(TryExport());
                try
                {
                    IFrame frame = (IFrame)swApp.Frame();
                    window.Show(new HwndOwner(frame.GetHWnd()));
                }
                catch { window.Show(); }
            }
            else { window.Show(); window.BringToFront(); }
        }

        public void OnExportStep()
        {
            ModelDoc2 model = (ModelDoc2)swApp.ActiveDoc;
            if (model == null) { swApp.SendMsgToUser("Oppna en part forst."); return; }
            string path = Path.Combine(Path.GetTempPath(), "MILLFORM_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".step");
            int errors = 0, warnings = 0;
            bool ok = model.Extension.SaveAs(path, (int)swSaveAsVersion_e.swSaveAsCurrentVersion, (int)swSaveAsOptions_e.swSaveAsOptions_Silent, null, ref errors, ref warnings);
            swApp.SendMsgToUser(ok ? path : "Export misslyckades " + errors);
        }

        private string TryExport()
        {
            try { return MeshExport.ExportActive(swApp); }
            catch (Exception ex) { swApp.SendMsgToUser(ex.Message); return null; }
        }

        internal static string UiDir()
        {
            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ui");
        }
    }

    public class HwndOwner : IWin32Window
    {
        public IntPtr Handle { get; }
        public HwndOwner(int hwnd) { Handle = new IntPtr(hwnd); }
    }

    [Guid("A91E4C27-5B0D-4E6F-8A33-1D7C2F0B9E44"), ComVisible(true), ProgId("MillformSw.MillformHost")]
    public class MillformHost : UserControl
    {
        public MillformHost()
        {
            Dock = DockStyle.Fill;
            var open = new Button { Text = "Oppna MILLFORM", Dock = DockStyle.Top, Height = 36 };
            open.Click += (s, e) => { new MillformWindow(null).Show(); };
            Controls.Add(open);
        }
    }
}
