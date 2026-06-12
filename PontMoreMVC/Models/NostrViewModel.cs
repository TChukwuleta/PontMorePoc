using System.ComponentModel.DataAnnotations;
using System.Text.Json;

namespace PontMoreMVC.Models;

public class PublishAgentViewModel
{
    [Required] public string Name { get; set; } = "Pontmore Agent";
    [Required] public string About { get; set; } = "A PIP-00 agent.";
    public string DTag { get; set; } = "agent";
    public string PreferredRelay { get; set; } = "wss://nos.lol";

    [Display(Name = "Offers (comma-separated)")]
    public string Offers { get; set; } = "buy-bitcoin,sell-bitcoin";

    [Display(Name = "Accepts (comma-separated)")]
    public string Accepts { get; set; } = "buy-bitcoin,sell-bitcoin";

    [Display(Name = "Fiat Currencies (comma-separated)")]
    public string FiatCurrencies { get; set; } = "NGN,USD,EUR,KES";

    public string PricingModel { get; set; } = "flat";

    [Display(Name = "Fee Rate (ppm)")]
    public int FeeRatePpm { get; set; } = 500;

    [Display(Name = "Min Sats")]
    public int MinSats { get; set; } = 5000;

    [Display(Name = "Escrow Provider Pubkey")]
    public string EscrowProviderPubkey { get; set; } = "0000000000000000000000000000000000000000000000000000000000000001";

    [Display(Name = "Escrow Descriptor D-Tag")]
    public string EscrowDescriptorDTag { get; set; } = "default";

    public string ClientHint { get; set; } = "minmoto";
}

public class PublishResultViewModel
{
    public bool Success { get; set; }
    public string Message { get; set; } = "";
    public string EventId { get; set; } = "";
    public string Pubkey { get; set; } = "";
    public string Address { get; set; } = "";
    public string RelayUrl { get; set; } = "";
}

public class AgentCardViewModel
{
    public string Name { get; set; } = "";
    public string About { get; set; } = "";
    public string Pubkey { get; set; } = "";
    public List<string> Offers { get; set; } = new();
    public List<string> Accepts { get; set; } = new();
    public List<string> FiatCurrencies { get; set; } = new();
    public string EventId { get; set; } = "";
    public long CreatedAt { get; set; }
    public DateTimeOffset CreatedAtUtc => DateTimeOffset.FromUnixTimeSeconds(CreatedAt);

    public static AgentCardViewModel FromEvent(PontMoreMVC.Services.NostrEvent ev)
    {
        var card = new AgentCardViewModel
        {
            Pubkey = ev.Pubkey,
            EventId = ev.Id,
            CreatedAt = ev.CreatedAt,
        };

        foreach (var tag in ev.Tags)
        {
            if (tag.Count >= 2 && tag[0] == "f")
                card.FiatCurrencies.Add(tag[1]);
        }

        try
        {
            var doc = JsonDocument.Parse(ev.Content);
            var root = doc.RootElement;

            card.Name = root.TryGetProperty("name", out var n) ? n.GetString() ?? "" : "";
            card.About = root.TryGetProperty("about", out var a) ? a.GetString() ?? "" : "";

            if (root.TryGetProperty("capabilities", out var caps))
            {
                if (caps.TryGetProperty("offers", out var offers))
                    card.Offers = offers.EnumerateArray().Select(x => x.GetString() ?? "").ToList();
                if (caps.TryGetProperty("accepts", out var accepts))
                    card.Accepts = accepts.EnumerateArray().Select(x => x.GetString() ?? "").ToList();
            }
        }
        catch { }

        return card;
    }
}

public class DiscoverViewModel
{
    public List<AgentCardViewModel> Agents { get; set; } = new();
    public string RelayUrl { get; set; } = "wss://nos.lol";
    public string Error { get; set; } = "";
    public bool Queried { get; set; } = false;
}
