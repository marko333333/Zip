using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Zip.Core;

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

            Console.WriteLine();
            Console.WriteLine($"Rezultat: prošlo {_passed}, palo {_failed}");
        }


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
