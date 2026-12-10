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
