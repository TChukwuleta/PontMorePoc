using System.Text.Encodings.Web;
using System.Text.Json;
using PontMoreMVC.Models;

namespace PontMoreMVC.Services;

public class NostrEventService
{
    private static readonly JsonSerializerOptions _opts = new()
    {
        WriteIndented = false,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public NostrEvent BuildAgentDefinition(PublishAgentViewModel form, NostrKeyPair keys)
    {
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        var offers = form.Offers.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
        var accepts = form.Accepts.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
        var fiats = form.FiatCurrencies.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();

        var content = new
        {
            version = "1.0",
            name = form.Name,
            about = form.About,
            capabilities = new { offers, accepts },
            pricing_policy = new
            {
                model = form.PricingModel,
                fee_rate_ppm = form.FeeRatePpm,
                min_sats = form.MinSats,
            },
            escrow = new
            {
                provider_pubkey = form.EscrowProviderPubkey,
                descriptor_ref = $"30361:{form.EscrowProviderPubkey}:{form.EscrowDescriptorDTag}",
            },
            updated_at = now,
        };

        var tags = new List<List<string>>
        {
            new() { "d", form.DTag },
            new() { "t", "agent" },
            new() { "relay", form.PreferredRelay },
            new() { "a", $"30361:{form.EscrowProviderPubkey}:{form.EscrowDescriptorDTag}", form.PreferredRelay },
        };

        foreach (var f in fiats) tags.Add(new() { "f", f });
        if (!string.IsNullOrWhiteSpace(form.ClientHint)) tags.Add(new() { "client", form.ClientHint });

        var ev = new NostrEvent
        {
            Kind = 30360,
            CreatedAt = now,
            Content = JsonSerializer.Serialize(content, _opts),
            Tags = tags,
        };

        ev.Sign(keys);
        return ev;
    }
}
