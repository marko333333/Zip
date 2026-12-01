using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Zip.Interfaces
{
    public interface ICryptoStrategy
    {
        string AlgorithmName { get; }

        void Encrypt(Stream input, Stream output);

        void Decrypt(Stream input, Stream output);
    }
}
