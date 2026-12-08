using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Zip.Common;
using Zip.Interfaces;

namespace Zip.Core
{
    public class DoubleTranspositionCipher : ICryptoStrategy
    {
        public const int BlockSize = 64 * 1024;//64KB
        private readonly int[] order1;
        private readonly int[] order2;
        public string AlgorithmName => "Double transposition";
        public DoubleTranspositionCipher(string key1, string key2)
        {
            order1 = BuildOrder(key1);
            order2 = BuildOrder(key2);
        }

        private static int[] BuildOrder(string key)
        {
            if (string.IsNullOrEmpty(key))
                throw new ArgumentException("Unesi kljuc!");

            return Enumerable.Range(0, key.Length).OrderBy(i => key[i]).ThenBy(i => i).ToArray();//order ide po vrednostima ASCII tabele(koristi sva velika/mala slova)
        }

        //upis red po red, citanje kolona odredjenim kljucem
        private static void Transponse(ReadOnlySpan<byte> input, Span<byte> output, int[] order)
        {
            int n = order.Length;
            int pos = 0;
            foreach(int col in order)
            {
                for(int i = col; i < input.Length; i+=n)
                {
                    output[pos++] = input[i];
                }
            }
        }
        private static void Untransponse(ReadOnlySpan<byte> input, Span<byte> output, int[] order)//invert transponse
        {
            int n = order.Length;
            int pos = 0;
            foreach(int col in order)
            {
                for(int i = col; i < output.Length; i +=n)
                {
                    output[i] = input[pos++];
                }
            }
        }

        private void Process(Stream input, Stream output, bool encrypt)
        {
            byte[] block = new byte[BlockSize];
            byte[] temp = new byte[BlockSize];
            int read;

            while((read = input.ReadBlock(block, block.Length)) > 0)
            {
                Span<byte> data = block.AsSpan(0, read);
                Span<byte> tmp = temp.AsSpan(0, read);

                if(encrypt)
                {
                    Transponse(data, tmp, order1);
                    Transponse(tmp, data, order2);
                }
                else 
                {
                    Untransponse(data, tmp, order2);
                    Untransponse(tmp, data, order1);
                }
                output.Write(data);
            }
        }

        public void Decrypt(Stream input, Stream output)
        {
            Process(input, output, false);
        }

        public void Encrypt(Stream input, Stream output)
        {
            Process(input, output, true);
        }
    }
}
