using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Zip.Common
{
    public static  class StreamExtensions
    {
        public static int ReadBlock(this Stream stream, byte[] buffer, int count)
        {
            int totalRead = 0;

            while(totalRead < count)
            {
                int bytesRead = stream.Read(buffer, totalRead, count - totalRead);
                if (bytesRead == 0)
                    break;
                totalRead+= bytesRead;
            }

            return totalRead;
        }
    }
}
