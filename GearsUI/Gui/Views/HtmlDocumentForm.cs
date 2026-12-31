using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace Bolsover.Gears.Gui.Views
{
    /// <summary>
    /// A popup window that shows an HTML document that ships with the program (the read me and the license) in an embedded browser.
    /// Links to other local pages are followed inside the window; links to web sites open in the default browser.
    /// </summary>
    public sealed class HtmlDocumentForm : Form
    {
        private readonly WebBrowser _browser;
        private bool _printWhenReady;

        public HtmlDocumentForm(string title, string path)
            : this(title, path, null, false)
        {
        }

        private HtmlDocumentForm(string title, string path, string html, bool printWhenReady)
        {
            if (string.IsNullOrEmpty(path) && html == null) throw new ArgumentException("A document path or HTML content is required.");

            Text = title;
            StartPosition = FormStartPosition.CenterParent;
            Size = new Size(900, 700);
            ShowIcon = false;
            ShowInTaskbar = false;
            MinimizeBox = false;
            KeyPreview = true;

            _browser = new WebBrowser
            {
                Dock = DockStyle.Fill,
                AllowWebBrowserDrop = false,
                IsWebBrowserContextMenuEnabled = false,
                ScriptErrorsSuppressed = true,
                WebBrowserShortcutsEnabled = true
            };
            _browser.Navigating += OnNavigating;
            _browser.DocumentCompleted += OnDocumentCompleted;
            Controls.Add(_browser);
            _printWhenReady = printWhenReady;

            KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Escape) Close();
            };

            if (html != null) _browser.DocumentText = html;
            else _browser.Navigate(new Uri(path));
        }

        public static HtmlDocumentForm FromHtml(string title, string html, bool printWhenReady = false)
        {
            if (html == null) throw new ArgumentNullException(nameof(html));
            return new HtmlDocumentForm(title, null, html, printWhenReady);
        }

        /// <summary>Opens the standard Windows print dialog for the displayed document.</summary>
        public void Print() => _browser.ShowPrintDialog();

        private void OnDocumentCompleted(object sender, WebBrowserDocumentCompletedEventArgs e)
        {
            if (!_printWhenReady) return;
            _printWhenReady = false;
            Print();
        }

        private void OnNavigating(object sender, WebBrowserNavigatingEventArgs e)
        {
            var url = e.Url;
            if (url == null || url.IsFile || url.Scheme == "about") return;

            e.Cancel = true;
            if (url.Scheme != Uri.UriSchemeHttp && url.Scheme != Uri.UriSchemeHttps) return;

            try
            {
                Process.Start(new ProcessStartInfo(url.AbsoluteUri) { UseShellExecute = true });
            }
            catch (Exception)
            {
                // A link that cannot be opened is ignored.
            }
        }
    }
}