using System;
using System.Collections.Generic;
using System.Text;
using Zip.Interfaces;

namespace Zip.Core
{
    public class MD5_Hasher : IHash//https://www.youtube.com/watch?v=5MiMK45gkTY&list=WL&index=62
    {
        //rotacije po rundama
        private static readonly int[] s =
        [
        7, 12, 17, 22, 7, 12, 17, 22, 7, 12, 17, 22, 7, 12, 17, 22,
        5,  9, 14, 20, 5,  9, 14, 20, 5,  9, 14, 20, 5,  9, 14, 20,
        4, 11, 16, 23, 4, 11, 16, 23, 4, 11, 16, 23, 4, 11, 16, 23,
        6, 10, 15, 21, 6, 10, 15, 21, 6, 10, 15, 21, 6, 10, 15, 21
        ];

        static uint[] K = new uint[64] {
            0xd76aa478, 0xe8c7b756, 0x242070db, 0xc1bdceee,
            0xf57c0faf, 0x4787c62a, 0xa8304613, 0xfd469501,
            0x698098d8, 0x8b44f7af, 0xffff5bb1, 0x895cd7be,
            0x6b901122, 0xfd987193, 0xa679438e, 0x49b40821,
            0xf61e2562, 0xc040b340, 0x265e5a51, 0xe9b6c7aa,
            0xd62f105d, 0x02441453, 0xd8a1e681, 0xe7d3fbc8,
            0x21e1cde6, 0xc33707d6, 0xf4d50d87, 0x455a14ed,
            0xa9e3e905, 0xfcefa3f8, 0x676f02d9, 0x8d2a4c8a,
            0xfffa3942, 0x8771f681, 0x6d9d6122, 0xfde5380c,
            0xa4beea44, 0x4bdecfa9, 0xf6bb4b60, 0xbebfbc70,
            0x289b7ec6, 0xeaa127fa, 0xd4ef3085, 0x04881d05,
            0xd9d4d039, 0xe6db99e5, 0x1fa27cf8, 0xc4ac5665,
            0xf4292244, 0x432aff97, 0xab9423a7, 0xfc93a039,
            0x655b59c3, 0x8f0ccc92, 0xffeff47d, 0x85845dd1,
            0x6fa87e4f, 0xfe2ce6e0, 0xa3014314, 0x4e0811a1,
            0xf7537e82, 0xbd3af235, 0x2ad7d2bb, 0xeb86d391
        };

        private uint _a, _b, _c, _d;
        private long _totalBytes;
        private byte[] _buffer = new byte[64];
        private int _bufferIdx;


        public string Name => "MD5";
        public int DigestSize => 16;
        public MD5_Hasher() { Reset(); }

        private static void WriteUInt(byte[] destination, int offset, uint value)
        {
            Array.Copy(BitConverter.GetBytes(value), 0, destination, offset, 4);
        }

        public void Reset()
        {
            _a = 0x67452301;
            _b = 0xefcdab89;
            _c = 0x98badcfe;
            _d = 0x10325476;
            _totalBytes = 0;
            _buffer = new byte[64];
            _bufferIdx = 0;
        }
        private static uint LeftRotate(uint x, int c) => (x << c) | (x >> (32 - c));

        public void Update(ReadOnlySpan<byte> data)
        {
            foreach (byte b in data)
            {
                _buffer[_bufferIdx++] = b;
                _totalBytes++;
                if (_bufferIdx == 64)
                {
                    ProcessBlock(_buffer);
                    _bufferIdx = 0;
                }
            }
        }

        private void ProcessBlock(byte[] block)
        {
            uint[] M = new uint[16];
            for (int j = 0; j < 16; j++)
                M[j] = BitConverter.ToUInt32(block, j * 4);

            uint A = _a, B = _b, C = _c, D = _d;

            for (int k = 0; k < 64; k++)
            {
                uint F;
                int g;

                if (k < 16) { F = (B & C) | (~B & D); g = k; }
                else if (k < 32) { F = (D & B) | (~D & C); g = (5 * k + 1) % 16; }
                else if (k < 48) { F = B ^ C ^ D; g = (3 * k + 5) % 16; }
                else { F = C ^ (B | ~D); g = (7 * k) % 16; }

                uint temp = D;
                D = C;
                C = B;
                B = B + LeftRotate(A + F + K[k] + M[g], s[k]);
                A = temp;
            }

            _a += A; _b += B; _c += C; _d += D;
        }

        public byte[] Finish()
        {
            long bitLength = _totalBytes * 8;

            //1. bajt 0x80; ako nema mesta za 8 bajtova duzine, dopuni blok nulama i obradi ga
            _buffer[_bufferIdx++] = 0x80;
            if (_bufferIdx > 56)
            {
                while (_bufferIdx < 64) _buffer[_bufferIdx++] = 0;
                ProcessBlock(_buffer);
                _bufferIdx = 0;
            }

            //2. nule do pozicije 56, pa duzina poruke u bitovima (8 bajtova)
            while (_bufferIdx < 56) _buffer[_bufferIdx++] = 0;
            Array.Copy(BitConverter.GetBytes(bitLength), 0, _buffer, 56, 8);
            ProcessBlock(_buffer);

            //3. rezultat: A, B, C, D (svaki 4 bajta)
            byte[] digest = new byte[16];
            WriteUInt(digest, 0, _a);
            WriteUInt(digest, 4, _b);
            WriteUInt(digest, 8, _c);
            WriteUInt(digest, 12, _d);
            return digest;
        }

    }
}
