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
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Diagnostics;
using System.Timers;

using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Reflection;
using System.IO;
using System.Threading;
using System.Net.Mime;
using System.Security.Cryptography;
using TS_SE_Tool.Utilities;

namespace TS_SE_Tool.Utilities
{
    public class Web_Utilities
    {
        public static Web_Utilities External = new Web_Utilities();

        internal string linkCheckVersion    = "https://github.com/omnizs38/TS-SE-Tool-CE/releases/latest/download/fileData.txt";
        internal string linkDownloadVersion = "https://github.com/omnizs38/TS-SE-Tool-CE/releases/latest/download";
        internal string linkYoutubeTutorial = "https://rebrand.ly/TS-SET-Tutorial";

        internal string linkHelpDeveloper = "https://www.paypal.me/LIPtoHCode";
        internal string linkMailDeveloper = "https://github.com/omnizs38/TS-SE-Tool-CE/issues";

        internal string linGithub = "https://github.com/omnizs38/TS-SE-Tool-CE";

        internal string linGithubReleases = "https://github.com/omnizs38/TS-SE-Tool-CE/releases";
        internal string linGithubReleasesLatest = "https://github.com/omnizs38/TS-SE-Tool-CE/releases/latest";

        private static System.Timers.Timer aTimer;
        private static byte atimerCounter = 0;
        private static string aTimerControlText = "";

        //Check for new version
        internal bool CheckNewVersionTimeElapsed(DateTime _lastTime)
        {
            TimeSpan timeDifference = DateTime.Now.Subtract(_lastTime);

            if (timeDifference.TotalHours > 24)
                return true;
            else
                return false;
        }

        internal string[] CheckNewVersionAvailability(Control _control)
        {
            aTimerControlText = _control.Text;
            SetTimer(_control);

            string[] NewVersion = { "", "", "" };
            string newversionData = GetLatestVersionData(linkCheckVersion);

            if (newversionData != null)
            {
                string[] feed = newversionData.Trim().Split(new char[] { '\t' });

                if (feed.Length >= 2 && feed[0].Trim() != "" && feed[1].Trim() != "")
                {
                    string fileName = feed[0].Trim();

                    NewVersion[0] = fileName.Replace("TS.SE.Tool.", "").Replace(".zip", "");
                    NewVersion[1] = feed[1].Trim();
                    NewVersion[2] = fileName;

                    aTimer.Stop();
                    aTimer.Dispose();

                    return NewVersion;
                }
            }

            aTimer.Stop();
            aTimer.Dispose();

            return null;
        }

        private string GetLatestVersionData(string url)
        {
            string result = null;

            using (WebClientWithTO client = new WebClientWithTO())
            {
                try
                {
                    client.Timeout = 5;
                    result = client.DownloadString(url);
                }
                catch { }

                client.Dispose();
            }

            return result;
        }

        internal bool? CheckNewVersionStatus(string[] _NewVersion)
        {
            bool? betterVersion = null;

            // Release tags are free-form ("v1.0"), so compare parsed versions instead of byte-by-byte
            Version remote = ParseVersion(_NewVersion[0]), local = ParseVersion(AssemblyData.AssemblyVersion);

            if (remote != null && local != null)
                betterVersion = remote > local;

            return betterVersion;
        }

        // "0.4.1" and "0.4.1.0" are the same release; System.Version treats the missing part as -1
        private static Version ParseVersion(string _input)
        {
            if (!Version.TryParse(_input, out Version parsed))
                return null;

            return new Version(parsed.Major, parsed.Minor, Math.Max(parsed.Build, 0), Math.Max(parsed.Revision, 0));
        }
        //
        private static void SetTimer(Control _control)
        {
            aTimer = new System.Timers.Timer(200);
            aTimer.Elapsed += (Object source, ElapsedEventArgs e) => OnTimedEvent(source, e, _control);
            aTimer.AutoReset = true;
            aTimer.Enabled = true;
        }

        private static void OnTimedEvent(Object source, ElapsedEventArgs e, Control _control)
        {
            _control.BeginInvoke((System.Windows.Forms.MethodInvoker)delegate ()
            {
                atimerCounter++;

                if (atimerCounter < 5)
                    _control.Text += ".";
                else
                {
                    atimerCounter = 0;
                    _control.Text = aTimerControlText;
                }
            });
        }

        private class WebClientWithTO : WebClient
        {
            public UInt16 Timeout { get; set; }

            protected override WebRequest GetWebRequest(Uri uri)
            {
                WebRequest lWebRequest = base.GetWebRequest(uri);
                lWebRequest.Timeout = Timeout * 1000;
                ((HttpWebRequest)lWebRequest).ReadWriteTimeout = Timeout * 1000;

                return lWebRequest;
            }
        }
    }
}
