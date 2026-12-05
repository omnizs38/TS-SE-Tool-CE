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
using System.Windows.Forms;
using Microsoft.Win32;
using TS_SE_Tool.Utilities;

namespace TS_SE_Tool
{
    public class DetectEnviroment
    {
        internal static void DetectOS()
        {
            try
            {
                string RunningOS = "", Details = "";

                PlatformID pID = Environment.OSVersion.Platform;

                switch (pID)
                {
                    case PlatformID.Win32NT:
                        {
                            RunningOS = "Windows";
                            Details = "TESTED";

                            if (Registry.LocalMachine.OpenSubKey("Software\\Wine") != null)
                            {
                                RunningOS = "Windows with Wine";
                                Details = "NOT TESTED";
                            }
                            break;
                        }
                    case PlatformID.Unix:
                        {
                            RunningOS = "Unix";
                            Details = "NOT TESTED";
                            break;
                        }
                    case PlatformID.MacOSX:
                        {
                            RunningOS = "MacOSX";
                            Details = "NOT TESTED";
                            break;
                        }
                    default:
                        IO_Utilities.LogWriter("OS detection FAILED");
                        break;
                }

                IO_Utilities.LogWriter("Enviroment - " + RunningOS + " (" + Details + ")");
            }
            catch
            {
                IO_Utilities.LogWriter("OS detection FAILED");
            }
        }
    }
}
