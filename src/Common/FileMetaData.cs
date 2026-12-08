using System;
using System.Collections.Generic;
using System.Net.Mime;
using System.Text;

namespace Zip.Common
{
    public class FileMetaData
    {
        public ContentType Type { get; set; }//message/file
        public string Sender { get; set; }
        public long EncryptedSize { get; set; }
        public DateTime SentAt { get; set; }
        public string Algorithm { get; set; }
        public string? FileName {  get; set; }
        public string Hash { get; set; }
    }
}
