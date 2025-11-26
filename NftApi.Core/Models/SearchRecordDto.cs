using System;

namespace NftApi.Core.Models
{
    public class SearchRecordDto
    {
        public int Id { get; set; }
        public string? Person { get; set; }
        public string? AccountType { get; set; }
        public decimal? InitialAmount { get; set; }
        public decimal? RemainingAmount { get; set; }
        public DateTime TransactionDate { get; set; }
        public string? Status { get; set; }
        public decimal? InterestRate { get; set; }
        public bool IsOpen { get; set; }
        public int? DaysSinceTransaction { get; set; }
    }
}
