using System;
using System.Collections.Generic;
using System.Text;

namespace Zip.Interfaces
{
    public interface IHash
    {
        string Name { get; }
        int DigestSize {  get; }//u bajtovima

        void Update(ReadOnlySpan<byte> data);

        byte[] Finish();

        void Reset();
    }
}
