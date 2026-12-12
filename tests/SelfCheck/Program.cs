// Self-check for the save-file value layer (SCS float/text formats).
// Run: dotnet run --project tests/SelfCheck
using System;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using TS_SE_Tool.Save.DataFormat;
using TS_SE_Tool.Utilities;

static class SelfCheck
{
    static int failed;
    static int passed;

    [DllImport("SII_Decrypt.dll", EntryPoint = "GetMemoryFormat")]
    static extern unsafe int SIIGetMemoryFormat(byte* input, nuint size);

    [DllImport("SII_Decrypt.dll", EntryPoint = "DecryptAndDecodeMemory")]
    static extern unsafe int SIIDecryptAndDecodeMemory(byte* input, nuint inputSize, byte* output, nuint* outputSize);

    [DllImport("SII_Decrypt.dll", EntryPoint = "DecodeMemory")]
    static extern unsafe int SIIDecodeMemory(byte* input, nuint inputSize, byte* output, nuint* outputSize);

    // Same sequence as FormMain.NewDecodeFile; also used to dump a save for manual inspection.
    static unsafe string[] DecodeFile(string path)
    {
        byte[] data = File.ReadAllBytes(path);
        int format;
        nuint size = 0;
        fixed (byte* p = data) { format = SIIGetMemoryFormat(p, (nuint)data.Length); }

        if (format == 1)
            return Encoding.UTF8.GetString(data).Split(new[] { "\r\n" }, StringSplitOptions.None);
        if (format != 2 && format != 3 && format != 4)
            throw new InvalidDataException("unexpected format " + format);

        fixed (byte* p = data) { SIIDecryptAndDecodeMemory(p, (nuint)data.Length, null, &size); }
        byte[] outp = new byte[(int)size];
        int result;
        fixed (byte* p = data)
        fixed (byte* q = outp)
            result = format == 2
                ? SIIDecryptAndDecodeMemory(p, (nuint)data.Length, q, &size)
                : SIIDecodeMemory(p, (nuint)data.Length, q, &size);
        if (result != 0)
            throw new InvalidDataException("decode failed " + result);

        return Encoding.UTF8.GetString(outp).Split(new[] { "\r\n" }, StringSplitOptions.None);
    }

    static void Check(bool ok, string name, string detail = "")
    {
        if (ok) { passed++; return; }
        failed++;
        Console.WriteLine("FAIL: " + name + (detail == "" ? "" : " -> " + detail));
    }

    static void Around(Action body, string name)
    {
        try { body(); }
        catch (Exception ex)
        {
            failed++;
            Exception inner = ex.InnerException ?? ex;
            Console.WriteLine("FAIL: " + name + " threw " + inner.GetType().Name + ": " + inner.Message);
        }
    }

    static int Main(string[] args)
    {
        if (args.Length == 2 && args[0] == "--decode")
        {
            foreach (string line in DecodeFile(args[1]))
                Console.WriteLine(line);
            return 0;
        }

        if (args.Length >= 2 && args[0] == "--roundtrip")
        {
            string[] lines = DecodeFile(args[1]);
            Assembly asm = typeof(TS_SE_Tool.FormMain).Assembly;
            Type siiType = asm.GetType("TS_SE_Tool.Save.Items.SiiNunit");
            FieldInfo dataField = typeof(TS_SE_Tool.FormMain).GetField("SiiNunitData",
                BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            object sii = Activator.CreateInstance(siiType,
                BindingFlags.Instance | BindingFlags.NonPublic, null, new object[] { lines }, null);
            dataField.SetValue(null, sii);
            string text = (string)siiType.GetMethod("PrintOut",
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public, null,
                new[] { typeof(uint) }, null).Invoke(sii, new object[] { 0u });

            int Count(string haystack, string needle)
            {
                int count = 0;
                for (int i = haystack.IndexOf(needle, StringComparison.Ordinal); i >= 0;
                     i = haystack.IndexOf(needle, i + needle.Length, StringComparison.Ordinal))
                    count++;
                return count;
            }

            string input = string.Join("\n", lines);
            Check(Count(text, "bus_stop : ") == Count(input, "bus_stop : "),
                "round-trip keeps bus stops", $"{Count(text, "bus_stop : ")} of {Count(input, "bus_stop : ")}");
            Check(text.Contains("bus_job_log : "), "round-trip keeps bus job log");
            Check(text.Contains("player_bus_job : "), "round-trip keeps current bus job");
            Check(text.Contains("line_offer_data : ") || !input.Contains("line_offer_data : "),
                "round-trip keeps line offers");
            foreach (string skill in new[] { "long_duty", "tight_schedule", "satisfaction_decrease", "low_acceleration", "satisfaction_increase", "ecodriving" })
            {
                bool inInput = input.Contains(" " + skill + ": ");
                Check(!inInput || text.Contains(" " + skill + ": "), "round-trip keeps coach skill " + skill);
            }
            Console.WriteLine($"{passed} passed, {failed} failed");
            if (args.Length > 2)
                File.WriteAllText(args[2], text);
            return failed == 0 ? 0 : 1;
        }

        if (args.Length == 1 && File.Exists(args[0]))
            Around(() =>
            {
                string[] lines = DecodeFile(args[0]);
                Check(lines.Length > 100 && lines[0] == "SiiNunit", "decode real save", $"{lines.Length} lines, first \"{lines[0]}\"");
                Check(lines.Any(l => l.Contains("economy")), "decoded save contains economy block");
            }, "decode real save");

        CultureInfo original = Thread.CurrentThread.CurrentCulture;
        try
        {
            // Numbers must not depend on the user's locale (comma decimal separator would corrupt saves).
            foreach (string culture in new[] { "en-US", "ru-RU", "de-DE" })
            {
                Thread.CurrentThread.CurrentCulture = new CultureInfo(culture);
                RunNumericRoundTrips(culture);
                RunTextRoundTrips(culture);
            }
            Thread.CurrentThread.CurrentCulture = original;

            RunHexConversions();
            RunBusCases();
            RunZipCases();
            RunBusModelFuzz();
            RunPlayerLevelCases();
            RunVersionCases();
            RunSaveModelCases();
            RunColorCases();
            RunSaveLineCases();
            RunExplicitTextCases();
            RunVersionComparison();
        }
        finally
        {
            Thread.CurrentThread.CurrentCulture = original;
        }

        Console.WriteLine($"{passed} passed, {failed} failed");
        return failed == 0 ? 0 : 1;
    }

    static void RunNumericRoundTrips(string culture)
    {
        float[] values =
        {
            0f, -0f, 1f, -1f, 0.5f, -0.5f, 1.5f, 1e6f, 1e7f, 1e-7f, float.Epsilon,
            3.4028235e38f, float.NaN, float.PositiveInfinity, float.NegativeInfinity,
            1f / 3f, 123.456f, -98765.4321f, 9999999f, -9999999f, 10000001f, int.MaxValue,
        };

        foreach (float v in values)
        {
            string text = NumericUtilities.SingleFloatToString(v);
            float back;
            try { back = NumericUtilities.HexFloatToSingleFloat(text); }
            catch (Exception ex)
            {
                failed++;
                Console.WriteLine($"FAIL [{culture}] float {v:R} -> \"{text}\" does not parse back: {ex.Message}");
                continue;
            }

            bool same = float.IsNaN(v) ? float.IsNaN(back) : v.Equals(back);
            Check(same, $"[{culture}] float round-trip {v:R}", $"\"{text}\" -> {back:R}");
        }

        // Integers below the hex threshold stay plain digits regardless of locale.
        Check(NumericUtilities.SingleFloatToString(1f) == "1", $"[{culture}] 1f serializes as 1",
            NumericUtilities.SingleFloatToString(1f));
        Check(NumericUtilities.SingleFloatToString(-42f) == "-42", $"[{culture}] -42f serializes as -42",
            NumericUtilities.SingleFloatToString(-42f));
    }

    static void RunTextRoundTrips(string culture)
    {
        // Plain (unquoted) values: what the file holds must come back unchanged.
        string[] plain = { "abc", "a_b", "", "a.b", "trailer.scs_box", "line1_line2" };
        foreach (string s in plain)
        {
            Around(() =>
            {
                string stored = TextUtilities.FromStringToOutputString(s);
                string back = TextUtilities.FromOutputStringToString(stored);
                Check(back == s, $"[{culture}] plain text round-trip \"{s}\"", $"stored \"{stored}\", back \"{back}\"");
            }, $"[{culture}] plain text round-trip \"{s}\"");
        }

        // Values that need quoting/escaping are read back through CheckAndClearStringFromQuotes.
        MethodInfo readValue = typeof(TextUtilities).GetMethod("CheckAndClearStringFromQuotes",
            System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
        Check(readValue != null, "CheckAndClearStringFromQuotes found");
        if (readValue == null) return;

        string[] quoted = { "a b", "hello world", "x:y", "\"quoted\"", "Тест", "日本語", "Ünïcödé", "  spaced  " };
        foreach (string s in quoted)
        {
            Around(() =>
            {
                string stored = TextUtilities.FromStringToOutputString(s);
                string back = (string)readValue.Invoke(null, new object[] { stored });
                Check(back == s, $"[{culture}] quoted text round-trip \"{s}\"", $"stored \"{stored}\", back \"{back}\"");
            }, $"[{culture}] quoted text round-trip \"{s}\"");
        }

        // SCS_String is assigned the raw text from the file, so it must return the file form unchanged.
        Around(() =>
        {
            SCS_String raw = "\"two words\"";
            Check(raw.ToString() == "\"two words\"", $"[{culture}] SCS_String keeps quoted raw value", raw.ToString());
            SCS_String simple = "trailer.scs_box";
            string simpleBack = (string)readValue.Invoke(null, new object[] { simple.ToString() });
            Check(simpleBack == "trailer.scs_box", $"[{culture}] SCS_String keeps plain raw value", simple.ToString());
        }, $"[{culture}] SCS_String");
    }

    static void RunHexConversions()
    {
        Check(TextUtilities.FromHexToString("d0a2") == "Т", "FromHexToString utf8");
        Check(TextUtilities.FromUtfHexToString("\\xd0\\xa2") == "Т", "FromUtfHexToString utf8");
        Check(TextUtilities.FromHexToString("zz") == null, "FromHexToString invalid input returns null");
        Check(NumericUtilities.SingleFloatToHexFloat(1f) == "3f800000", "SingleFloatToHexFloat(1f)");
        Check(NumericUtilities.HexFloatToSingleFloat("&3f800000") == 1f, "HexFloatToSingleFloat");
        Check(NumericUtilities.SplitNConvertSSCHexColor("0a141e28", 2).SequenceEqual(new[] { 0x0a, 0x14, 0x1e, 0x28 }),
            "SplitNConvertSSCHexColor");
        Check(NumericUtilities.IntegerToHexString(10) == "0000000A", "IntegerToHexString");
    }

    static void RunBusCases()
    {
        Assembly asm = typeof(TS_SE_Tool.FormMain).Assembly;
        Type economyType = asm.GetType("TS_SE_Tool.Save.Items.Economy");
        Type siiNunitType = asm.GetType("TS_SE_Tool.Save.Items.SiiNunit");
        Type globalsType = asm.GetType("TS_SE_Tool.Globals");

        Check(economyType != null && siiNunitType != null && globalsType != null, "Coaches types found");
        if (economyType == null || siiNunitType == null || globalsType == null)
            return;

        globalsType.GetField("PlayerLevelUps").SetValue(null, new int[]
        {
            200, 500, 700, 900, 1000, 1100, 1300, 1600, 1700, 2100, 2300, 2600, 2700,
            2900, 3000, 3100, 3400, 3700, 4000, 4300, 4600, 4700, 4900, 5200, 5700, 5900, 6000, 6200, 6600, 6800
        });

        FieldInfo dataField = typeof(TS_SE_Tool.FormMain).GetField("SiiNunitData",
            BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
        Check(dataField != null, "SiiNunitData field found");
        if (dataField == null)
            return;

        object previousData = dataField.GetValue(null);

        try
        {
            // PrintOut unregisters the block it wrote, so the main form needs a live save object.
            dataField.SetValue(null, Activator.CreateInstance(siiNunitType, true));

            ConstructorInfo ctor = economyType.GetConstructor(
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public, null, new[] { typeof(string[]) }, null);
            PropertyInfo busXp = economyType.GetProperty("bus_experience_points",
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            MethodInfo busLvl = economyType.GetMethod("getBusLvl",
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            MethodInfo printOut = economyType.GetMethod("PrintOut",
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public, null,
                new[] { typeof(uint), typeof(string) }, null);

            Check(ctor != null && busXp != null && busLvl != null && printOut != null, "Coaches members found");
            if (ctor == null || busXp == null || busLvl == null || printOut == null)
                return;

            object economy = ctor.Invoke(new object[] { new[] { " mechanical: 6" } });

            busXp.SetValue(economy, 0);
            int[] level = (int[])busLvl.Invoke(economy, null);
            Check(level[0] == 0 && level[1] == 200, "coach level 0 / 200", $"{level[0]} / {level[1]}");

            busXp.SetValue(economy, 11100);
            level = (int[])busLvl.Invoke(economy, null);
            Check(level[0] == 10 && level[1] == 13400, "coach level 10 / 13400", $"{level[0]} / {level[1]}");

            busXp.SetValue(economy, 99700);
            level = (int[])busLvl.Invoke(economy, null);
            Check(level[0] == 30 && level[1] == 106500, "coach level 30 / 106500", $"{level[0]} / {level[1]}");

            string withoutSkills = (string)printOut.Invoke(economy, new object[] { 0u, "test" });
            Check(!withoutSkills.Contains("long_duty"), "1.61 economy does not gain coach skills");

            object withSkills = ctor.Invoke(new object[] { new[] { " mechanical: 6", " long_duty: 2", " ecodriving: 1" } });
            string printed = (string)printOut.Invoke(withSkills, new object[] { 0u, "test" });
            Check(printed.Contains(" long_duty: 2") && printed.Contains(" ecodriving: 1"),
                "coach skills survive the save round-trip");
        }
        finally
        {
            dataField.SetValue(null, previousData);
        }
    }

    static void RunZipCases()
    {
        Type zipType = typeof(TS_SE_Tool.FormMain).Assembly.GetType("TS_SE_Tool.Utilities.ZipDataUtilities");
        Check(zipType != null, "ZipDataUtilities type found");
        if (zipType == null)
            return;

        MethodInfo zip = zipType.GetMethod("zipText", BindingFlags.Static | BindingFlags.NonPublic);
        MethodInfo unzip = zipType.GetMethod("unzipText", BindingFlags.Static | BindingFlags.NonPublic);
        Check(zip != null && unzip != null, "ZipDataUtilities methods found");
        if (zip == null || unzip == null)
            return;

        // The paste buttons run with whatever the clipboard holds; bad data must not throw.
        Around(() =>
        {
            Check((string)unzip.Invoke(null, new object[] { null }) == null, "unzip null returns null");
            Check((string)unzip.Invoke(null, new object[] { "" }) == null, "unzip empty returns null");
            Check((string)unzip.Invoke(null, new object[] { "ZZ" }) == null, "unzip non-hex returns null");
            Check(string.IsNullOrEmpty((string)unzip.Invoke(null, new object[] { "1F8B" })), "unzip truncated gzip returns empty");
        }, "unzip invalid input");

        Around(() =>
        {
            string data = "GPS_TruckPosition\r\n(0, 0, 0) (1; 0, 0, 0)";
            string hex = BitConverter.ToString((byte[])zip.Invoke(null, new object[] { data })).Replace("-", "");
            Check((string)unzip.Invoke(null, new object[] { hex }) == data, "zip/unzip round-trip");
        }, "zip round-trip");

        Around(() =>
        {
            // Whatever a user has in the clipboard must fail as null, never as an exception.
            Random rnd = new Random(4321);
            string alphabet = "0123456789ABCDEFabcdefXYZ _-\r\n{}[]:;\"'";
            int bad = 0;

            for (int i = 0; i < 1000; i++)
            {
                int len = rnd.Next(0, 120);
                char[] chars = new char[len];
                for (int j = 0; j < len; j++)
                    chars[j] = alphabet[rnd.Next(alphabet.Length)];

                try { unzip.Invoke(null, new object[] { new string(chars) }); }
                catch (Exception ex)
                {
                    bad++;
                    if (bad == 1)
                        Console.WriteLine("FAIL: unzip fuzz threw " + (ex.InnerException ?? ex).Message);
                }
            }

            Check(bad == 0, "unzip fuzz (1000 random strings)");
        }, "unzip fuzz");
    }

    static void RunBusModelFuzz()
    {
        Assembly asm = typeof(TS_SE_Tool.FormMain).Assembly;
        Type economyType = asm.GetType("TS_SE_Tool.Save.Items.Economy");
        Type siiType = asm.GetType("TS_SE_Tool.Save.Items.SiiNunit");
        if (economyType == null || siiType == null) { Check(false, "Economy/SiiNunit for fuzz"); return; }

        ConstructorInfo ctor = economyType.GetConstructor(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public, null, new[] { typeof(string[]) }, null);
        MethodInfo printOut = economyType.GetMethod("PrintOut", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public, null, new[] { typeof(uint), typeof(string) }, null);
        if (ctor == null || printOut == null) { Check(false, "Economy fuzz members"); return; }

        FieldInfo dataField = typeof(TS_SE_Tool.FormMain).GetField("SiiNunitData", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
        object previous = dataField.GetValue(null);
        dataField.SetValue(null, Activator.CreateInstance(siiType, true));

        try
        {
            Random rnd = new Random(20261212);
            string[] fields = { "bus_experience_points", "bus_total_distance", "bus_finished_job_count", "bus_cancelled_job_count", "bus_total_passengers", "bus_total_stops", "bus_game_time", "bus_playing_time" };

            for (int i = 0; i < 100; i++)
            {
                int[] values = new int[fields.Length];
                for (int f = 0; f < fields.Length; f++)
                    values[f] = rnd.Next(0, int.MaxValue);

                string[] skillNames = { "long_duty", "tight_schedule", "satisfaction_decrease", "low_acceleration", "satisfaction_increase", "ecodriving" };
                int[] skills = new int[skillNames.Length];
                string[] lines = new string[fields.Length + skillNames.Length];

                int li = 0;
                for (int f = 0; f < fields.Length; f++)
                {
                    lines[li++] = " " + fields[f] + ": " + values[f];
                }
                for (int s = 0; s < skillNames.Length; s++)
                {
                    skills[s] = rnd.Next(0, 4);
                    lines[li++] = " " + skillNames[s] + ": " + skills[s];
                }

                object economy = ctor.Invoke(new object[] { lines });
                string printed = (string)printOut.Invoke(economy, new object[] { 0u, "fuzz" });

                for (int f = 0; f < fields.Length; f++)
                    Check(printed.Contains(" " + fields[f] + ": " + values[f] + Environment.NewLine),
                        "fuzz keeps " + fields[f], values[f].ToString());

                for (int s = 0; s < skillNames.Length; s++)
                    Check(printed.Contains(" " + skillNames[s] + ": " + skills[s] + Environment.NewLine),
                        "fuzz keeps skill " + skillNames[s], skills[s].ToString());
            }
        }
        finally
        {
            dataField.SetValue(null, previous);
        }
    }

    static void RunPlayerLevelCases()
    {
        Assembly asm = typeof(TS_SE_Tool.FormMain).Assembly;
        Type economyType = asm.GetType("TS_SE_Tool.Save.Items.Economy");
        if (economyType == null) { Check(false, "Economy type for levels"); return; }

        ConstructorInfo ctor = economyType.GetConstructor(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public, null, new[] { typeof(string[]) }, null);
        MethodInfo setExp = economyType.GetMethod("setPlayerExp", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        MethodInfo getLvl = economyType.GetMethod("getPlayerLvl", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        if (ctor == null || setExp == null || getLvl == null) { Check(false, "Player level members"); return; }

        object economy = ctor.Invoke(new object[] { new[] { " experience_points: 0" } });

        foreach (int wanted in new[] { 0, 1, 9, 10, 18, 30, 50, 100, 150 })
        {
            setExp.Invoke(economy, new object[] { wanted });
            int[] level = (int[])getLvl.Invoke(economy, null);
            Check(level[0] == wanted, "setPlayerExp(" + wanted + ")", "got " + level[0]);
        }

        setExp.Invoke(economy, new object[] { -5 });
        Check(((int[])getLvl.Invoke(economy, null))[0] == 0, "setPlayerExp(-5) clamps to 0");
        setExp.Invoke(economy, new object[] { 500 });
        Check(((int[])getLvl.Invoke(economy, null))[0] == 150, "setPlayerExp(500) clamps to 150");
    }

    static void RunVersionCases()
    {
        Assembly asm = typeof(TS_SE_Tool.FormMain).Assembly;
        Type webType = asm.GetType("TS_SE_Tool.Utilities.Web_Utilities");
        if (webType == null) { Check(false, "Web_Utilities type"); return; }

        FieldInfo external = webType.GetField("External", BindingFlags.Static | BindingFlags.Public);
        MethodInfo check = webType.GetMethod("CheckNewVersionStatus", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        if (external == null || check == null) { Check(false, "version compare members"); return; }

        object instance = external.GetValue(null);
        string local = asm.GetName().Version.ToString();

        Check((bool?)check.Invoke(instance, new object[] { new[] { "999.0", "" } }) == true, "newer remote version detected");
        Check((bool?)check.Invoke(instance, new object[] { new[] { "0.0.1", "" } }) == false, "older remote version ignored");
        Check((bool?)check.Invoke(instance, new object[] { new[] { local, "" } }) == false, "same version is not newer", local);
        Check((bool?)check.Invoke(instance, new object[] { new[] { "not-a-version", "" } }) == null, "garbage version is ignored");
    }

    static void RunSaveModelCases()
    {
        Assembly asm = typeof(TS_SE_Tool.FormMain).Assembly;
        Type siiType = asm.GetType("TS_SE_Tool.Save.Items.SiiNunit");
        Type economyType = asm.GetType("TS_SE_Tool.Save.Items.Economy");
        if (siiType == null || economyType == null) { Check(false, "save model types"); return; }

        FieldInfo dataField = typeof(TS_SE_Tool.FormMain).GetField("SiiNunitData", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
        object previous = dataField.GetValue(null);

        try
        {
            string[] save =
            {
                "SiiNunit",
                "{",
                "economy : _nameless.1 {",
                " bank: _nameless.2",
                " player: _nameless.3",
                " game_time: 100",
                " experience_points: 405699",
                " adr: 6",
                " long_dist: 6",
                " heavy: 6",
                " fragile: 6",
                " urgent: 6",
                " mechanical: 6",
                " long_duty: 2",
                " tight_schedule: 1",
                " satisfaction_decrease: 0",
                " low_acceleration: 3",
                " satisfaction_increase: 0",
                " ecodriving: 2",
                " future_economy_field: 42",
                " bus_stops: 1",
                " bus_stops[0]: bus_stop.city.beograd",
                " bus_job_log: _nameless.4",
                " bus_experience_points: 11100",
                " bus_total_distance: 100",
                "}",
                "bank : _nameless.2 {",
                " money_account: 1000",
                "}",
                "player : _nameless.3 {",
                " assigned_truck: null",
                " current_bus_job: _nameless.5",
                "}",
                "bus_stop : bus_stop.city.beograd {",
                " discovered: true",
                " lines_offer: 0",
                "}",
                "bus_job_log : _nameless.4 {",
                " version: 0",
                " entries: 1",
                " entries[0]: _nameless.6",
                "}",
                "bus_job_log_entry : _nameless.6 {",
                " reward: 100",
                "}",
                "player_bus_job : _nameless.5 {",
                " job_type: \"regular\"",
                " stages: 1",
                " stages[0]: _nameless.7",
                " stage_idx: 0",
                " passengers: 10",
                "}",
                "player_bus_job_stage : _nameless.7 {",
                " source_bus_stop: bus_stop.city.beograd",
                " target_bus_stop: bus_stop.city.novisad",
                " planned_distance: 100",
                " travelled_distance: 50",
                "}",
                "line_offer_data : _nameless.8 {",
                " type: \"regular\"",
                "}",
                "future_block : _nameless.9 {",
                " some_field: 5",
                "}",
                "}"
            };

            object sii = Activator.CreateInstance(siiType, BindingFlags.Instance | BindingFlags.NonPublic, null, new object[] { save }, null);
            dataField.SetValue(null, sii);

            string printed = (string)siiType.GetMethod("PrintOut", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public, null, new[] { typeof(uint) }, null).Invoke(sii, new object[] { 0u });

            Check(printed.Contains("bus_stop : bus_stop.city.beograd"), "round-trip keeps bus stop");
            Check(printed.Contains("bus_job_log_entry : _nameless.6"), "round-trip keeps bus job log entry");
            Check(printed.Contains("player_bus_job : _nameless.5"), "round-trip keeps current bus job");
            Check(printed.Contains("player_bus_job_stage : _nameless.7"), "round-trip keeps bus job stage");
            Check(printed.Contains("line_offer_data : _nameless.8"), "round-trip keeps line offer");
            Check(printed.Contains("future_block : _nameless.9"), "round-trip keeps unknown block");
            Check(printed.Contains(" future_economy_field: 42"), "round-trip keeps unknown economy field");
            Check(printed.Contains(" long_duty: 2"), "round-trip keeps coach skill");

            Check(CountText(printed, "bus_stop : ") == 1, "bus stop is not duplicated");
            Check(CountText(printed, "player_bus_job : ") == 1, "current bus job is not duplicated");
            Check(CountText(printed, "line_offer_data : ") == 1, "line offer is not duplicated");
            Check(CountText(printed, " future_economy_field: ") == 1, "unknown economy field is not duplicated");

            object economy = siiType.GetProperty("Economy", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).GetValue(sii);
            PropertyInfo xpProp = economyType.GetProperty("bus_experience_points", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            PropertyInfo skillProp = economyType.GetProperty("long_duty", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Check(Convert.ToInt32(xpProp.GetValue(economy)) == 11100, "economy parsed coach XP");
            Check(Convert.ToInt32(skillProp.GetValue(economy)) == 2, "economy parsed coach skill");

            int[] level = (int[])economyType.GetMethod("getBusLvl", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).Invoke(economy, null);
            Check(level[0] == 10 && level[1] == 13400, "economy parsed coach level", level[0] + " / " + level[1]);
        }
        finally
        {
            dataField.SetValue(null, previous);
        }
    }

    static int CountText(string haystack, string needle)
    {
        int count = 0;
        for (int i = haystack.IndexOf(needle, StringComparison.Ordinal); i >= 0;
             i = haystack.IndexOf(needle, i + needle.Length, StringComparison.Ordinal))
            count++;
        return count;
    }

    static void RunColorCases()
    {
        var colorType = typeof(SCS_String).Assembly.GetType("TS_SE_Tool.Save.DataFormat.SCS_Color");
        if (colorType == null) { Check(false, "SCS_Color type found"); return; }

        var ctor4 = colorType.GetConstructor(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic,
            null, new[] { typeof(int), typeof(int), typeof(int), typeof(int) }, null);
        var ctorText = colorType.GetConstructor(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic,
            null, new[] { typeof(string) }, null);
        var colorProperty = colorType.GetProperty("color", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

        if (ctor4 == null || ctorText == null || colorProperty == null) { Check(false, "SCS_Color members found"); return; }

        Around(() =>
        {
            object original = ctor4.Invoke(new object[] { 64, 255, 0, 0 });
            object recreated = ctorText.Invoke(new object[] { original.ToString() });
            Color color = (Color)colorProperty.GetValue(recreated);

            Check(color.A == 64 && color.R == 255 && color.G == 0 && color.B == 0,
                "SCS_Color keeps alpha and RGB", $"{color.A},{color.R},{color.G},{color.B}");
        }, "SCS_Color alpha round-trip");

        Around(() =>
        {
            object shortHex = ctorText.Invoke(new object[] { "16777215" });
            Check(shortHex != null, "SCS_Color accepts short hex");
        }, "SCS_Color short hex");
    }

    static void RunSaveLineCases()
    {
        var method = typeof(TS_SE_Tool.FormMain).GetMethod("SplitSaveLines",
            System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);

        Check(method != null, "SplitSaveLines found");
        if (method == null) return;

        var lines = (string[])method.Invoke(null, new object[] { "SiiNunit\r\n{\r\n" });
        Check(lines[0] == "SiiNunit", "first line is not stripped", lines[0]);

        lines = (string[])method.Invoke(null, new object[] { "\uFEFFSiiNunit\r\n{\r\n" });
        Check(lines[0] == "SiiNunit", "UTF-8 BOM is stripped", lines[0]);
    }

    static void RunExplicitTextCases()
    {
        Check(TextUtilities.FromStringToOutputString("") == "\"\"", "empty string written as quotes");
        Check(TextUtilities.FromStringToOutputString("abc") == "abc", "plain word written as is");
        Check(TextUtilities.FromStringToOutputString("a b") == "\"a b\"", "spaces force quotes");

        // Quotes, backslashes and non-BMP characters must survive the SII escaping.
        Check(TextUtilities.FromStringToOutputString("a\"b").Contains("\\x22"), "quote is escaped");
        Check(TextUtilities.FromStringToOutputString("back\\slash").Contains("\\x5c"), "backslash is escaped");
        Check(TextUtilities.FromStringToOutputString("😀").Contains("\\xf0\\x9f\\x98\\x80"), "emoji is encoded as one UTF-8 sequence");

        MethodInfo readQuoted = typeof(TextUtilities).GetMethod("CheckAndClearStringFromQuotes",
            System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);

        if (readQuoted != null)
            foreach (string value in new[] { "a\"b", "back\\slash", "😀" })
            {
                string stored = TextUtilities.FromStringToOutputString(value);
                string back = (string)readQuoted.Invoke(null, new object[] { stored });
                Check(back == value, $"special text round-trip \"{value}\"", $"stored \"{stored}\", back \"{back}\"");
            }
    }

    // The updater compares the release version from fileData.txt with its own; a malformed
    // or longer version string must not throw.
    static void RunVersionComparison()
    {
        var web = Web_Utilities.External;
        var method = web.GetType().GetMethod("CheckNewVersionStatus", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);

        Check(method != null, "CheckNewVersionStatus found");
        if (method == null) return;

        string cur = typeof(TS_SE_Tool.FormMain).Assembly.GetName().Version.ToString();
        Around(() =>
        {
            Check((bool?)method.Invoke(web, new object[] { new[] { cur, "", "" } }) == false, "same version not newer");
            Check((bool?)method.Invoke(web, new object[] { new[] { "999.0.0.0", "", "" } }) != false, "higher version newer");
            Check((bool?)method.Invoke(web, new object[] { new[] { "0.0.0.0", "", "" } }) == false, "lower version not newer");
            Check((bool?)method.Invoke(web, new object[] { new[] { "not-a-version", "", "" } }) == null, "malformed version ignored");

            // "0.4.1" and "0.4.1.0" are the same release; a shorter tag must not look newer
            string[] parts = cur.Split('.');
            string shortCur = string.Join(".", parts.Take(3));
            Check((bool?)method.Invoke(web, new object[] { new[] { shortCur, "", "" } }) == false, "shorter version not newer");

            // Numeric, not lexical: 0.10 is newer than 0.9
            string higher = "0.10.0.0";
            Check((bool?)method.Invoke(web, new object[] { new[] { higher, "", "" } }) == true, "0.10 newer than 0.9");
        }, "version comparison basic");

        Around(() =>
        {
            method.Invoke(web, new object[] { new[] { cur + ".1", "", "" } });
            passed++;
        }, "version comparison with longer remote version");
    }
}
