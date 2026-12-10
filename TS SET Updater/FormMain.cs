using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.IO;
using System.IO.Compression;
using System.Windows.Forms;
using System.Diagnostics;
using System.Security.Cryptography;

namespace TS_SET_Updater
{
    
    public partial class FormMain : Form
    {
        bool updateStatus = false;
        int ProcessID = -1;

        string FileHashnew = "Error", FileHashold = "Error";

        public FormMain(string[] args)
        {
            InitializeComponent();

            if (args.Length >= 3)
            {
                if (!bool.TryParse(args[0], out updateStatus) || !int.TryParse(args[2], out ProcessID))
                {
                    Application.Exit();
                    return;
                }

                FileHashold = args[1];
            }
            else if (args.Length == 1 && File.Exists(args[0]))
            {
                // Manual release: updater.exe <zip> writes fileData.txt next to the archive
                updateStatus = false;
                FileHashold = args[0];
            }
            else
            {
                Application.Exit();
            }
        }

        private void FormMain_Shown(object sender, EventArgs e)
        {
            if (updateStatus)
            {
                extWinPos wp = new extWinPos();
                Rectangle wpR = wp.GetExtWinRectangle(ProcessID);
                this.Location = new Point(wpR.X + (wpR.Width - this.Width) / 2, wpR.Y + (wpR.Height - this.Height) / 2);

                Updater();
            }
            else
                createDatafile(FileHashold);
        }

        private async void Updater()
        {
            // The editor may already be gone by the time the updater starts; centering and waiting are optional
            string SourceFileName = Path.Combine(Directory.GetCurrentDirectory(), "TS SE Tool.exe");

            try
            {
                Process tsset = Process.GetProcessById(ProcessID);
                SourceFileName = tsset.MainModule.FileName;

                this.Text = "Updater Waiting for " + Path.GetFileName(SourceFileName) + " exit";
                tsset.WaitForExit(60000);
            }
            catch
            {
                // Updating in place is fine when the process object is unavailable
            }

            if (!File.Exists(SourceFileName))
                SourceFileName = Path.Combine(Directory.GetCurrentDirectory(), "TS SE Tool.exe");
            this.Text = "Updater";
            this.WindowState = FormWindowState.Normal;

            string updFilePath = @".\updater\ts.set.newversion.zip";

            if (File.Exists(updFilePath))
            {
                bool goodFile = checkFileHash(updFilePath, FileHashold);

                if (goodFile)
                {
                    this.Size = new Size(300, 160);

                    string extractPath = @".\";

                    labelStatus.Text = "Extracting update files.";
                    progressBar1.Visible = true;

                    bool extracted = true;

                    try
                    {
                        await Task.Run(() => ExtractZipFile(updFilePath, extractPath));
                    }
                    catch (Exception ex)
                    {
                        // Locked file, no permission, disk full: keep the archive so the update can be retried
                        extracted = false;
                        MessageBox.Show("Could not extract the update: " + ex.Message + Environment.NewLine + Environment.NewLine +
                            "Close the editor and try again, or unpack " + Path.GetFileName(updFilePath) + " manually.",
                            "Update failed");
                    }

                    labelStatus.Text = extracted ? "All files extracted." : "Extraction failed.";
                    progressBar1.Visible = false;

                    this.Size = new Size(300, 130);

                    try
                    {   
                        if (extracted && File.Exists(SourceFileName))
                            Process.Start(SourceFileName);

                        if (extracted)
                            File.Delete(updFilePath);
                    }
                    catch
                    {
                        MessageBox.Show("EXE file missing.", "File not exist");
                    }
                    finally
                    {
                        Application.Exit();
                    }
                }
                else
                {
                    labelStatus.Text = "Error";
                    MessageBox.Show("Update file failed integrity check. Please update manually of try again."+
                        "\r\nExpected Hash: " + FileHashold + "\r\nCalculated Hash: " + FileHashnew, "File was corrupted");
                    Application.Exit();
                }
            }
            else
            {
                labelStatus.Text = "Error";
                MessageBox.Show("Unable to find Update files. Please update manually.", "File not exist");
                Application.Exit();
            }
        }

        public Progress<ZipProgress> _progress;

        private void Report(object sender, ZipProgress zipProgress)
        {
            int persentagComplete = zipProgress.Total > 0 ? zipProgress.Processed * 100 / zipProgress.Total : 0;

            progressBar1.Value = persentagComplete;
        }

        public void ExtractZipFile (string _zipPath, string _extractPath)
        {
            _progress = new Progress<ZipProgress>();
            _progress.ProgressChanged += Report;

            using (Stream zipReadingStream = File.OpenRead(_zipPath))
            using (ZipArchive zip = new ZipArchive(zipReadingStream))
            {
                zip.ExtractToDirectory(_extractPath, _progress, true);
            }
        }

        private bool checkFileHash(string _filepath, string _hashtocompare)
        {
            bool SameHash = false;

            using (var hash = SHA512.Create())
            {
                using (var stream = File.OpenRead(_filepath))
                {
                    var fileHash = hash.ComputeHash(stream);
                    FileHashnew = BitConverter.ToString(fileHash).Replace("-", "").ToUpperInvariant();

                    if (_hashtocompare == FileHashnew)
                        SameHash = true;

                    return SameHash;
                }
            }
        }

        private void createDatafile(string _filepath)
        {
            _filepath = Path.GetFullPath(_filepath);
            string FileName = Path.GetFileName(_filepath).Replace(' ','.');// "";
            string FullPath = Path.GetDirectoryName(_filepath);
            string HashData = "";

            using (var hash = SHA512.Create())
            {
                using (var stream = File.OpenRead(_filepath))
                {
                    var fileHash = hash.ComputeHash(stream);
                    HashData = BitConverter.ToString(fileHash).ToUpperInvariant().Replace("-", "");
                }
            }

            try
            {
                using (StreamWriter writer = new StreamWriter(FullPath + @"\fileData.txt", false))
                {
                    writer.Write(FileName + "\t" + HashData);
                }
            }
            catch
            {
            }
            finally
            {
                Application.Exit();
            }

        }

    }    
}
