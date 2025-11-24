using System;

namespace MyPortafolio.Models
{
    public class FileViewModel
    {
        public string StoredName { get; set; } = string.Empty;
        public string OriginalName { get; set; } = string.Empty;
        public long Size { get; set; }
        public DateTime Created { get; set; }
    }


}