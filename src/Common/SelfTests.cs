using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using Zip.Core;
using Zip.Common;

namespace Zip.Common
{
    public static class SelfTests
    {
        private static int _passed;
        private static int _failed;

        public static void Run()
        {
            _passed = _failed = 0;

            TestDoubleTransposition();
            TestA52();
            TestImageA52();
            TestMd5();
            Console.WriteLine();
            Console.WriteLine($"Rezultat: prošlo {_passed}, palo {_failed}");
        }

        private static void TestMd5()
        {
            Console.WriteLine("=== MD5 ===");
            var md5 = new MD5_Hasher();

            string H(string s) => Hex(md5.ComputeHash(Encoding.ASCII.GetBytes(s)));

            // 1. Test vektori iz RFC 1321
            Check("MD5(\"\")", "d41d8cd98f00b204e9800998ecf8427e", H(""));
            Check("MD5(\"a\")", "0cc175b9c0f1b6a831c399e269772661", H("a"));
            Check("MD5(\"abc\")", "900150983cd24fb0d6963f7d28e17f72", H("abc"));
            Check("MD5(\"message digest\")", "f96b697d7cb7938d525a2f31aaf161d0", H("message digest"));
            Check("MD5(a-z)", "c3fcd3d76192e4007dfb496cca67e13b", H("abcdefghijklmnopqrstuvwxyz"));
            Check("MD5(A-Za-z0-9)", "d174ab98d277d9f5a5611c2c9f419d9f",
                H("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789"));
            Check("MD5(80 cifara)", "57edf4a22be3c955ac49da2e2107b67a",
                H("12345678901234567890123456789012345678901234567890123456789012345678901234567890"));

            // 2. Granice paddinga: dužine oko 56 i 64 bajta su najčešći izvor grešaka
            (int Length, string Expected)[] boundaries =
            [
                (55, "ef1772b6dff9a122358552954ad0df65"),
        (56, "3b0c8ac703f828b04c6c197006d17218"),
        (57, "652b906d60af96844ebd21b674f35e93"),
        (63, "b06521f39153d618550606be297466d5"),
        (64, "014842d480b571495a4a0363793f7367"),
        (65, "c743a45e0d2e6a95cb859adae0248435"),
        (119, "8a7bd0732ed6a28ce75f6dabc90e1613"),
        (120, "5f61c0ccad4cac44c75ff505e1f1e537"),
        (128, "e510683b3f5ffe4093d021808bc6ff70"),
    ];
            foreach (var (length, expected) in boundaries)
                Check($"MD5('a' x {length})", expected, H(new string('a', length)));

            // 3. Milion slova 'a', poslato u delovima
            md5.Reset();
            byte[] thousand = Encoding.ASCII.GetBytes(new string('a', 1000));
            for (int i = 0; i < 1000; i++) md5.Update(thousand);
            Check("MD5(milion 'a')", "7707d6ae4e027c70eea2a935c2296f21", Hex(md5.Finish()));

            // 4. Rezultat ne sme da zavisi od toga kako se ulaz deli na delove
            byte[] data = Encoding.ASCII.GetBytes(new string('x', 1000));
            string whole = Hex(md5.ComputeHash(data));
            foreach (int chunk in new[] { 1, 7, 63, 64, 65, 100 })
            {
                md5.Reset();
                for (int i = 0; i < data.Length; i += chunk)
                    md5.Update(data.AsSpan(i, Math.Min(chunk, data.Length - i)));
                Check($"MD5 po delovima od {chunk} B", whole, Hex(md5.Finish()));
            }

            // 5. Hash preko Stream-a (kao kod velikih fajlova) mora da da isti rezultat
            using var stream = new MemoryStream(data);
            Check("MD5 preko Stream-a", whole, Hex(md5.ComputeHash(stream)));
        }

        private static void TestImageA52(string fileName = "test.png")
        {
            Console.WriteLine();
            Console.WriteLine("=== A5/2 nad slikom ===");

            string? sourcePath = FindProjectFile(fileName);
            if (sourcePath == null)
            {
                Console.WriteLine($"  Preskočeno: '{fileName}' nije pronađen.");
                Console.WriteLine("  Stavi ga u koren projekta (pored .csproj).");
                return;
            }

            // Izlazni fajlovi idu pored izvršnog fajla (bin), da ne zagađuju koren projekta
            string encPath = Path.Combine(AppContext.BaseDirectory, "test_a52.enc");
            string decPath = Path.Combine(AppContext.BaseDirectory, "test_a52_decrypted.png");

            byte[] key = [0x01, 0x23, 0x45, 0x67, 0x89, 0xAB, 0xCD, 0xEF];
            ulong frame = 0x21;

            var sw = Stopwatch.StartNew();
            XorWithA52(sourcePath, encPath, key, frame);   // šifrovanje
            XorWithA52(encPath, decPath, key, frame);      // dešifrovanje (isti keystream)
            sw.Stop();

            byte[] original = File.ReadAllBytes(sourcePath);
            byte[] encrypted = File.ReadAllBytes(encPath);
            byte[] decrypted = File.ReadAllBytes(decPath);

            Console.WriteLine($"  Original:    {sourcePath} ({original.Length} B)");
            Console.WriteLine($"  Šifrat:      {encPath} ({encrypted.Length} B)");
            Console.WriteLine($"  Dešifrovano: {decPath} ({decrypted.Length} B)");
            Console.WriteLine($"  Vreme (šifrovanje + dešifrovanje): {sw.ElapsedMilliseconds} ms");

            byte[] pngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

            Check("Slika: original ima PNG potpis", true, original.AsSpan().StartsWith(pngSignature));
            Check("Slika: šifrat ima istu veličinu", original.Length, encrypted.Length);
            Check("Slika: šifrat se razlikuje od originala", true, !original.SequenceEqual(encrypted));
            Check("Slika: šifrat nema PNG potpis", true, !encrypted.AsSpan().StartsWith(pngSignature));
            Check("Slika: dešifrovana == original (bajt po bajt)", true, original.SequenceEqual(decrypted));

            Console.WriteLine($"  Otvori {decPath} da proveriš sliku i očima.");
        }

        /// Strujni šifrator: XOR svakog bajta sa keystream-om. Isti postupak šifruje i dešifruje.
        private static void XorWithA52(string inputPath, string outputPath, byte[] key, ulong frame)
        {
            var a52 = new A5_2(key, frame);
            byte[] buffer = new byte[81920];

            using var input = File.OpenRead(inputPath);
            using var output = File.Create(outputPath);

            int read;
            while ((read = input.Read(buffer, 0, buffer.Length)) > 0)
            {
                for (int i = 0; i < read; i++)
                    buffer[i] ^= a52.NextByte();

                output.Write(buffer, 0, read);
            }
        }

        /// Traži fajl od foldera izvršnog fajla naviše (bin\Debug\net10.0 -> bin -> koren projekta).
        private static string? FindProjectFile(string fileName)
        {
            string dir = AppContext.BaseDirectory;
            for (int i = 0; i < 6; i++)
            {
                string candidate = Path.Combine(dir, fileName);
                if (File.Exists(candidate)) return candidate;
                dir = Path.GetFullPath(Path.Combine(dir, ".."));
            }
            return null;
        }

        private static void TestA52()
        {
            Console.WriteLine();
            Console.WriteLine("=== A5/2 ===");

            // Zvanični test vektor iz referentne implementacije
            byte[] key = [0x00, 0xfc, 0xff, 0xff, 0xff, 0xff, 0xff, 0xff];
            var a52 = new A5_2(key, 0x21);

            byte[] aToB = new byte[15];
            byte[] bToA = new byte[15];
            FillBits(a52, aToB, 114);
            FillBits(a52, bToA, 114);

            Check("A5/2 A->B", "f4512cac13593764460b722dadd500", Hex(aToB));
            Check("A5/2 B->A", "4800d4328e16a14dcd7b9722265100", Hex(bToA));

            // NextByte mora da da isto što i 8 uzastopnih bitova
            var x = new A5_2(key, 0x21);
            var y = new A5_2(key, 0x21);
            byte[] viaBytes = new byte[10];
            for (int i = 0; i < viaBytes.Length; i++) viaBytes[i] = x.NextByte();
            byte[] viaBits = new byte[10];
            FillBits(y, viaBits, 80);
            Check("A5/2 NextByte == 8 bitova", Hex(viaBits), Hex(viaBytes));

            // Drugi frame number mora da da drugi keystream
            var z = new A5_2(key, 0x22);
            Check("A5/2 drugi frame -> drugi keystream", true, z.NextByte() != viaBytes[0] || z.NextByte() != viaBytes[1]);
        }

        private static void FillBits(A5_2 cipher, byte[] buffer, int bitCount)
        {
            for (int i = 0; i < bitCount; i++)
                buffer[i / 8] |= (byte)(cipher.NextKeystreamBit() << (7 - (i & 7)));
        }

        private static string Hex(byte[] bytes) => Convert.ToHexString(bytes).ToLowerInvariant();

        private static void TestDoubleTransposition()
        {
            Console.WriteLine();
            Console.WriteLine("=== Double transposition ===");

            Check("\"abcd\", ključevi BA/BA", "dcba", Encrypt("BA", "BA", "abcd"));
            Check("ATTACKATDAWN, ključevi LIME/CAB", "TKCANADWATAT", Encrypt("LIME", "CAB", "ATTACKATDAWN"));

            // Ciklus šifruj pa dešifruj nad tekstom (ćirilica i specijalni znaci, UTF-8)
            var dt = new DoubleTranspositionCipher("KLJUC", "DRUGI");
            string text = "Здраво свете! Šđčćž 123 @#$";
            byte[] textBytes = Encoding.UTF8.GetBytes(text);
            byte[] textEnc = Run(dt, textBytes, encrypt: true);
            byte[] textDec = Run(dt, textEnc, encrypt: false);
            Console.WriteLine($"  Tekst:      {text}");
            Console.WriteLine($"  Šifrat hex: {Convert.ToHexString(textEnc)}");
            Console.WriteLine($"  Dešifrovan: {Encoding.UTF8.GetString(textDec)}");
            Check("Ciklus teksta (UTF-8)", text, Encoding.UTF8.GetString(textDec));

            // Ciklus nad nasumičnim bajtovima raznih dužina (uključujući prazan ulaz i više blokova)
            foreach (int len in new[] { 0, 1, 4, 5, 100, 70000, 200000 })
            {
                byte[] data = new byte[len];
                Random.Shared.NextBytes(data);

                byte[] enc = Run(dt, data, encrypt: true);
                byte[] dec = Run(dt, enc, encrypt: false);

                Console.WriteLine($"  Dužina {len}: šifrat {enc.Length} B, dešifrovano {dec.Length} B");
                Check($"Ciklus bajtova, dužina {len}", true, enc.Length == len && dec.SequenceEqual(data));
            }
        }

        private static string Encrypt(string key1, string key2, string text)
        {
            var cipher = new DoubleTranspositionCipher(key1, key2);
            return Encoding.ASCII.GetString(Run(cipher, Encoding.ASCII.GetBytes(text), encrypt: true));
        }

        private static byte[] Run(DoubleTranspositionCipher cipher, byte[] data, bool encrypt)
        {
            using var input = new MemoryStream(data);
            using var output = new MemoryStream();

            if (encrypt) cipher.Encrypt(input, output);
            else cipher.Decrypt(input, output);

            return output.ToArray();
        }

        private static void Check<T>(string name, T expected, T actual)
        {
            bool ok = EqualityComparer<T>.Default.Equals(expected, actual);
            if (ok) _passed++; else _failed++;

            Console.ForegroundColor = ok ? ConsoleColor.Green : ConsoleColor.Red;
            Console.Write(ok ? "[OK]     " : "[GREŠKA] ");
            Console.ResetColor();

            Console.WriteLine(ok ? name : $"{name}  (očekivano: {expected}, dobijeno: {actual})");
        }
    }
}
