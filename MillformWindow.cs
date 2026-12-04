using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace MillformSw
{
    public class MillformWindow : Form
    {
        private readonly WebView2 web = new WebView2 { Dock = DockStyle.Fill };
        private readonly string jobDir;

        public MillformWindow(string jobDir)
        {
            this.jobDir = jobDir;
            Text = "MILLFORM";
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(1280, 800);
            MinimumSize = new Size(900, 600);
            BackColor = Color.FromArgb(20, 23, 28);
            Controls.Add(web);
            Shown += async (s, e) =>
            {
                try
                {
                    string data = Path.Combine(Path.GetTempPath(), "MillformWebView2");
                    Directory.CreateDirectory(data);
                    CoreWebView2Environment env = await CoreWebView2Environment.CreateAsync(null, data);
                    await web.EnsureCoreWebView2Async(env);
                    web.CoreWebView2.SetVirtualHostNameToFolderMapping("millform.local", Addin.UiDir(), CoreWebView2HostResourceAccessKind.Allow);
                    if (!string.IsNullOrEmpty(jobDir) && Directory.Exists(jobDir))
                    {
                        web.CoreWebView2.SetVirtualHostNameToFolderMapping("millform.job", jobDir, CoreWebView2HostResourceAccessKind.Allow);
                        web.CoreWebView2.Navigate("https://millform.local/job.html");
                    }
                    else web.CoreWebView2.Navigate("https://millform.local/index.html");
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, "MILLFORM");
                }
            };
        }
    }
}
