using System.ComponentModel.DataAnnotations;

namespace HepsiburadaOrderService.Options
{
    public sealed class HepsiburadaApiOptions
    {
        public const string SectionName = "HepsiburadaApi";

        [Required]
        [Url]
        public string BaseUrl { get; set; } = "https://oms-external.hepsiburada.com";

        [Required]
        public string Username { get; set; } = string.Empty;

        [Required]
        public string Password { get; set; } = string.Empty;

        [Required]
        public string MerchantId { get; set; } = string.Empty;

        [Range(1, 720)]
        public int TimespanHours { get; set; } = 96;

        [Range(1, 86400)]
        public int PollIntervalSeconds { get; set; } = 10;
    }
}
