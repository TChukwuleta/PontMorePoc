using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PontMoreMVC.Services;

public class NostrEvent
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("pubkey")]
    public string Pubkey { get; set; } = "";

    [JsonPropertyName("created_at")]
    public long CreatedAt { get; set; }

    [JsonPropertyName("kind")]
    public int Kind { get; set; }

    [JsonPropertyName("tags")]
    public List<List<string>> Tags { get; set; } = new();

    [JsonPropertyName("content")]
    public string Content { get; set; } = "";

    [JsonPropertyName("sig")]
    public string Sig { get; set; } = "";

    private static readonly JsonSerializerOptions _opts = new()
    {
        WriteIndented = false,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public void ComputeId()
    {
        var array = new object[] { 0, Pubkey, CreatedAt, Kind, Tags, Content };
        var canonical = JsonSerializer.Serialize(array, _opts);
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(canonical));
        Id = NostrKeyPair.ToHex(bytes);
    }

    public void Sign(NostrKeyPair keys)
    {
        Pubkey = keys.PublicKeyHex;
        ComputeId();
        Sig = keys.Sign(Id);
    }

    public string ToPublishJson()
    {
        return JsonSerializer.Serialize(new object[] { "EVENT", this }, _opts);
    }

    public static NostrEvent? FromJson(string json)
    {
        return JsonSerializer.Deserialize<NostrEvent>(json);
    }
}
