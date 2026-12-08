using System;
using System.Collections.Generic;
using System.Text;

namespace Zip.Core
{
    public class A5_2
    {
        private uint r1, r2, r3, r4, delayBit;
        private const uint R1Mask = 0x07FFFF; // 19 bita
        private const uint R2Mask = 0x3FFFFF; // 22 bita
        private const uint R3Mask = 0x7FFFFF; // 23 bita
        private const uint R4Mask = 0x01FFFF; // 17 bita

        private const uint R1Taps = 0x072000; // bitovi 18, 17, 16, 13
        private const uint R2Taps = 0x300000; // bitovi 21, 20
        private const uint R3Taps = 0x700080; // bitovi 22, 21, 20, 7
        private const uint R4Taps = 0x010800; // bitovi 16, 11

        // Bitovi R4 koji kontrolisu taktovanje R1, R2 i R3
        private const uint R4Tap1 = 10;//0x000400; // bit 10
        private const uint R4Tap2 = 3;//0x000008; // bit 3
        private const uint R4Tap3 = 7;//0x000080; // bit 7

        public A5_2(byte[]key, ulong frameNumber, int frameBits = 22)
        {
            InitializeRegisters(key, frameNumber, frameBits);
        }

        private void InitializeRegisters(byte[] key, ulong frameNumber, int frameBits)
        {
            if (key.Length != 8)
                throw new ArgumentException("Kljuc mora imati tacno 8 bajtova!");
            if (frameBits < 1 || frameBits > 64)
                throw new ArgumentOutOfRangeException(nameof(frameBits));
            r1 = r2 = r3 = r4 = 0;
            delayBit = 0;
            //ucitavanje kljuca
            for(int i = 0; i < 64; i ++)
            {
                Clock(true,false);
                Xor((uint)(key[i / 8] >> (i % 8)) & 1);
            }
            //ucitavanje frame numbera
            for(int i = 0; i < frameBits; i ++)
            {
                Clock(true, i == frameBits - 1);
                Xor((uint)(frameNumber >> i) & 1);
            }
            //warm up
            for(int i = 0; i < 100; i ++)
            {
                Clock(false,false);
            }
            GetOutputBit();
        }

        public int NextKeystreamBit()
        {
            Clock(false, false);
            return (int)GetOutputBit();
        }

        public byte NextByte()
        {
            int result = 0;
            for (int i = 0; i < 8; i++)
                result = (result << 1) | NextKeystreamBit();
            return (byte)result;
        }

        private static uint Parity(uint n)
        {
            n ^= n >> 16;
            n ^= n >>8;
            n ^= n >> 4;
            n ^= n >> 2;
            n ^= n >> 1;

            return n & 1;
        }

        private void Clock(bool allRegisters, bool loaded)
        {
            uint p1 = (r4 >> ((int)R4Tap1)) & 1;
            uint p2 = (r4 >> ((int)R4Tap2)) &1;
            uint p3 = (r4 >> ((int)R4Tap3)) &1;

            uint maj = Majority(p1, p2, p3);
            uint load = loaded ? 1u : 0u;

            if (allRegisters || p1 == maj)
                r1 =Shift(r1, R1Mask, R1Taps, load << 15);
            if (allRegisters || p2 == maj)
                r2 = Shift(r2, R2Mask, R2Taps, load << 16);
            if (allRegisters || p3 == maj)
                r3 = Shift(r3, R3Mask, R3Taps, load << 18);
            r4 = Shift(r4, R4Mask, R4Taps, load << 10);//uvek se shiftuje//15,16,18,10 preporucene vrednosti iz a5/2 specifikacije
        }
        private static uint Shift(uint reg, uint mask, uint taps, uint loadedBit)
        {
            uint feedback = Parity(reg & taps);
            reg = ((reg << 1) | feedback | loadedBit) & mask;
            return reg;
        }

        private static uint Majority(uint a, uint b, uint c)
        {
            return (a & b) | (a & c) | (b & c);
        }

        private uint GetOutputBit()
        {
            uint top =  ((r1 >> 18) ^ (r2 >> 21) ^ (r3 >> 22)) & 1;

            uint nonLinear =
                Majority((r1 >> 15), (r1 >> 14) ^ 1, (r1 >> 12)) ^
                Majority((r2 >> 16) ^ 1, (r2 >> 13), (r2 >> 9)) ^
                Majority((r3 >> 18), (r3 >> 16), (r3 >> 13) ^ 1);

            uint result = delayBit;
            delayBit = (top ^ nonLinear) & 1;
            return result;
            ////^ majority(R1 & 0x8000, (~R1) & 0x4000, R1 & 0x1000) -> 14
            //^majority((~R2) & 0x10000, R2 & 0x2000, R2 & 0x200) -> 16
            //^ majority(R3 & 0x40000, R3 & 0x10000, (~R3) & 0x2000) -> 13
            //https://git.gnumonks.org/cgit/airprobe/tree/gsm-receiver/src/lib/decoder/a5-1-2.h
        }

        private void Xor(uint bit)
        {
            r1 ^= bit;
            r2 ^= bit;
            r3 ^= bit;
            r4 ^= bit;
        }
    }
}
