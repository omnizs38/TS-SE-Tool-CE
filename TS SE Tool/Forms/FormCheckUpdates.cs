/*
   Copyright 2016-2022 LIPtoH <liptoh.codebase@gmail.com>

   Licensed under the Apache License, Version 2.0 (the "License");
   you may not use this file except in compliance with the License.
   You may obtain a copy of the License at

       http://www.apache.org/licenses/LICENSE-2.0

   Unless required by applicable law or agreed to in writing, software
   distributed under the License is distributed on an "AS IS" BASIS,
   WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
   See the License for the specific language governing permissions and
   limitations under the License.
*/
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Reflection;
using System.IO;
using System.Threading;
using System.Net;
using System.Net.Http;
using System.Net.Mime;
using System.Diagnostics;
using System.Security.Cryptography;
using TS_SE_Tool.Utilities;

namespace TS_SE_Tool
{
    public partial class FormCheckUpdates : Form
    {
        internal string[] NewVersion = { "", "" };
        string FormMode = "check";

        public FormCheckUpdates(string _formMode)
        {
            InitializeComponent();
            this.Size = new Size(300, 130);
            FormMode = _formMode;
            buttonOK.Click += new EventHandler(this.buttonOk_Click);
        }

        private void FormCheckUpdates_Load(object sender, EventArgs e)
        {
            buttonDownload.Text = "Download && Update";

            if (FormMode == "check")
                CheckLatestVersion();

            else if(FormMode == "download")
            {
                labelStatus.Text = labelStatus.Text = String.Format("New version {0} available!\r\nClick on Download to update.", NewVersion[0]);

                buttonDownload.Visible = true;
                buttonDownload.Click += new EventHandler(this.buttonDownload_Click);

                this.Size = new Size(300, 180);
            }
        }
        //Buttons
        private void buttonOk_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private async void buttonDownload_Click(object sender, EventArgs e)
        {
            this.Size = new Size(300, 225);

            buttonDownload.Enabled = false;
            buttonOK.Enabled = false;

            progressBarDownload.Visible = true;

            bool properFileDownloaded = false;
            byte trysCount = 0;

            do
            {
                trysCount++;
                if (trysCount == 6)
                    break;

                await startDownloadAsync();

                labelStatus.Text = "Checking file...";
                properFileDownloaded = checkFileHash(Directory.GetCurrentDirectory() + @"\updater\ts.set.newversion.zip", NewVersion[1]);

                if (!properFileDownloaded)
                    labelStatus.Text = "Hash not matching!";

                await Task.Delay(1000);
            } while (!properFileDownloaded);

            labelStatus.Text = "Ready for update.";
            progressBarDownload.Visible = false;

            if (properFileDownloaded)
            {
                buttonDownload.Click -= new EventHandler(this.buttonDownload_Click);
                //buttonDownload.Text = "Update";
                buttonDownload.Click += new EventHandler(this.buttonUpdate_Click);
                buttonDownload.Enabled = true;
                if (true)
                    buttonDownload.PerformClick();
            }
            else
            {
                MessageBox.Show("Unable to download new version. Try later or download new version manually.", "Download failed");
                this.DialogResult = DialogResult.Abort;
                this.Close();
            }
        }

        private void buttonUpdate_Click(object sender, EventArgs e)
        {
            //Close Start updater and TSSET
            buttonDownload.Visible = false;
            labelStatus.Text = "Starting Updater";
            buttonOK.Text = "OK";
            string updaterSource = Directory.GetCurrentDirectory() + @"\updater";

            if (!File.Exists(updaterSource + @"\updater.exe"))
            {
                MessageBox.Show("Updater is not included in this build. Opening the releases page.", "Updater missing");
                IO_Utilities.OpenInShell(Web_Utilities.External.linGithubReleasesLatest);
                labelStatus.Text = "Updater.exe doesn't exist";
                return;
            }

            try
            {
                // The updater is a normal .NET app: it needs updater.dll and its json files.
                // Run the whole folder from TEMP so it can overwrite the install directory.
                string updaterTemp = Path.Combine(Path.GetTempPath(), "tsse-updater-" + Guid.NewGuid().ToString("N"));
                IO_Utilities.DirectoryCopy(updaterSource, updaterTemp, true);

                this.Size = new Size(300, 130);
                ProcessStartInfo startInfo = new ProcessStartInfo(Path.Combine(updaterTemp, "updater.exe"),
                    "true " + NewVersion[1] + " " + Process.GetCurrentProcess().Id.ToString());
                startInfo.WorkingDirectory = Directory.GetCurrentDirectory();

                Process.Start(startInfo);
                labelStatus.Text = "You can now finish your work.\r\nUpdate will start on exit.";
                Application.Exit();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Unable to start the updater: " + ex.Message + Environment.NewLine + "Please update manually.", "Update failed");
                labelStatus.Text = "Updater failed to start";
            }

            buttonOK.Enabled = true;
        }
        //Events
        //Check
        private async void CheckLatestVersion()
        {
            labelStatus.Text = "Checking for updates";
            buttonOK.Enabled = false;

            NewVersion = await Task.Run(() => Web_Utilities.External.CheckNewVersionAvailability(labelStatus));

            if (NewVersion != null && NewVersion[0] != "" && NewVersion[1] != "")
            {
                bool? betterVersion = false;
                betterVersion = Web_Utilities.External.CheckNewVersionStatus(NewVersion);

                if (betterVersion is bool checkBool)
                {
                    this.Size = new Size(300, 170);

                    buttonDownload.Visible = true;
                    buttonDownload.Click += new EventHandler(this.buttonDownload_Click);
                    buttonOK.Text = "Cancel";


                    if (checkBool)
                    {
                        labelStatus.Text = String.Format("New version {0} available!", NewVersion[0]);

                        SetStatusLabelvisual(visualStatus.good);
                    }
                    else
                    {
                        labelStatus.Text = String.Format("You are using latest version!");

                        SetStatusLabelvisual(visualStatus.neutral);

                        buttonDownload.Text = "Download && Repair";
                    }
                }
                else
                {
                    labelStatus.Text = String.Format("Hello developer =)");

                    SetStatusLabelvisual(visualStatus.neutral);
                }
            }
            else
            {
                labelStatus.Text = String.Format("Cannot check for updates!");

                SetStatusLabelvisual(visualStatus.bad);
            }

            buttonOK.Enabled = true;
        }

        internal enum visualStatus : SByte
        {
            neutral = 0,
            good = 1,
            bad = -1
        }

        private void SetStatusLabelvisual(visualStatus _status)
        {
            switch (_status)
            {
                case visualStatus.neutral:
                    {
                        labelStatus.ForeColor = this.ForeColor;
                        labelStatus.Font = new Font("Microsoft Sans Serif", 8.25F, FontStyle.Regular, GraphicsUnit.Point, 204);

                        break;
                    }

                case visualStatus.good:
                    {
                        labelStatus.ForeColor = Color.LimeGreen;
                        labelStatus.Font = new Font("Microsoft Sans Serif", 8.25F, FontStyle.Bold, GraphicsUnit.Point, 204);

                        break;
                    }
                case visualStatus.bad:
                    {
                        labelStatus.ForeColor = Color.Crimson;
                        labelStatus.Font = new Font("Microsoft Sans Serif", 8.25F, FontStyle.Bold, GraphicsUnit.Point, 204);

                        break;
                    }
            }
        }

        //
        private bool checkFileHash(string _filepath, string _hashtocompare)
        {
            bool SameHash = false;

            // A failed download leaves no file; report a hash mismatch instead of throwing
            if (!File.Exists(_filepath))
                return false;

            try
            {
                using (var hash = SHA512.Create())
                {
                    using (var stream = File.OpenRead(_filepath))
                    {
                        var fileHash = hash.ComputeHash(stream);
                        string newHash = BitConverter.ToString(fileHash).Replace("-", "").ToUpperInvariant();

                        if (_hashtocompare == newHash)
                            SameHash = true;

                        return SameHash;
                    }
                }
            }
            catch
            {
                return false;
            }
        }

        //Download
        private async Task startDownloadAsync()
        {
            labelStatus.ForeColor = this.ForeColor;
            labelStatus.Text = "Downloading...";

            string fileName = (NewVersion.Length > 2 && !string.IsNullOrEmpty(NewVersion[2]))
                ? NewVersion[2]
                : "TS.SE.Tool." + NewVersion[0] + ".zip";

            string url = Web_Utilities.External.linkDownloadVersion.TrimEnd('/') + "/" + fileName;
            string filename = Directory.GetCurrentDirectory() + @"\updater\ts.set.newversion.zip";

            try
            {
                await Task.Run(() => DownloadFast(url, filename));

                buttonOK.Enabled = true;
                labelStatus.Text = "Downloaded!";
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        // Parallel ranged download from the GitHub release CDN, with a single-stream fallback
        private void DownloadFast(string _url, string _path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path));

            using HttpClient client = new HttpClient();
            client.DefaultRequestHeaders.UserAgent.ParseAdd("TS-SE-Tool-CE");
            client.Timeout = TimeSpan.FromMinutes(30);

            long total = -1;
            bool rangeSupported = false;

            try
            {
                using (HttpResponseMessage head = client.Send(new HttpRequestMessage(HttpMethod.Head, _url), HttpCompletionOption.ResponseHeadersRead))
                {
                    head.EnsureSuccessStatusCode();
                    total = head.Content.Headers.ContentLength ?? -1;
                    rangeSupported = head.Headers.AcceptRanges.Any(x => string.Equals(x, "bytes", StringComparison.OrdinalIgnoreCase));
                }
            }
            catch
            {
                // Proxies that reject HEAD still allow a normal GET.
                DownloadSingle(client, _url, _path);
                return;
            }

            if (!rangeSupported || total < 4 * 1024 * 1024)
            {
                DownloadSingle(client, _url, _path);
                return;
            }

            int parts = (int)Math.Min(6, Math.Max(2, total / (2 * 1024 * 1024)));
            List<string> partFiles = new List<string>();
            long downloaded = 0;

            try
            {
                Task[] tasks = new Task[parts];

                for (int i = 0; i < parts; i++)
                {
                    int part = i;
                    long from = total * part / parts;
                    long to = total * (part + 1) / parts - 1;
                    string partFile = _path + ".part" + part;
                    partFiles.Add(partFile);

                    tasks[part] = Task.Run(async () =>
                    {
                        using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, _url);
                        request.Headers.Range = new System.Net.Http.Headers.RangeHeaderValue(from, to);

                        using HttpResponseMessage response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead).ConfigureAwait(false);

                        // A proxy that ignores Range answers 200 with the whole file; concatenating six of those corrupts the archive
                        if (response.StatusCode != HttpStatusCode.PartialContent)
                            throw new HttpRequestException("Server ignored the range request");

                        using Stream input = await response.Content.ReadAsStreamAsync().ConfigureAwait(false);
                        using FileStream output = new FileStream(partFile, FileMode.Create, FileAccess.Write, FileShare.None, 128 * 1024);

                        byte[] buffer = new byte[128 * 1024];
                        int read;

                        while ((read = await input.ReadAsync(buffer, 0, buffer.Length).ConfigureAwait(false)) > 0)
                        {
                            await output.WriteAsync(buffer, 0, read).ConfigureAwait(false);
                            ReportDownloadProgress(Interlocked.Add(ref downloaded, read), total);
                        }
                    });
                }

                Task.WaitAll(tasks);

                using (FileStream target = new FileStream(_path, FileMode.Create, FileAccess.Write, FileShare.None, 1024 * 1024))
                {
                    foreach (string partFile in partFiles)
                    {
                        using FileStream source = File.OpenRead(partFile);
                        source.CopyTo(target);
                    }

                    if (target.Length != total)
                        throw new IOException("Downloaded size does not match Content-Length");
                }
            }
            catch
            {
                foreach (string partFile in partFiles)
                    if (File.Exists(partFile))
                        File.Delete(partFile);

                DownloadSingle(client, _url, _path);
                return;
            }
            finally
            {
                foreach (string partFile in partFiles)
                    if (File.Exists(partFile))
                        File.Delete(partFile);
            }

            ReportDownloadProgress(total, total);
        }

        private void DownloadSingle(HttpClient _client, string _url, string _path)
        {
            using HttpResponseMessage response = _client.Send(new HttpRequestMessage(HttpMethod.Get, _url), HttpCompletionOption.ResponseHeadersRead);
            response.EnsureSuccessStatusCode();

            long total = response.Content.Headers.ContentLength ?? -1;
            long done = 0;

            using Stream input = response.Content.ReadAsStream();
            using FileStream output = new FileStream(_path, FileMode.Create, FileAccess.Write, FileShare.None, 128 * 1024);
            byte[] buffer = new byte[128 * 1024];
            int read;

            while ((read = input.Read(buffer, 0, buffer.Length)) > 0)
            {
                output.Write(buffer, 0, read);
                done += read;
                ReportDownloadProgress(done, total);
            }
        }

        private void ReportDownloadProgress(long _done, long _total)
        {
            int percentage = _total > 0 ? (int)Math.Min(100, _done * 100 / _total) : 0;

            if (!this.IsHandleCreated)
                return;

            this.BeginInvoke((System.Windows.Forms.MethodInvoker)delegate
            {
                progressBarDownload.Value = Math.Max(0, Math.Min(100, percentage));
            });
        }
        //
    }
}
