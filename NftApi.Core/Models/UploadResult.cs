using System.Collections.Generic;

namespace NftApi.Core.Models
{
    public class UploadResult
    {
        public int SuccessfulRecords { get; set; }
        public int FailedRecords { get; set; }
        public List<string> Errors { get; set; } = new List<string>();
    }
}
