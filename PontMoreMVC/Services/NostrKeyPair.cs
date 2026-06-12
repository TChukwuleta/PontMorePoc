using System.Security.Cryptography;
using System.Text;
using NBitcoin.Secp256k1;

namespace PontMoreMVC.Services;

public class NostrKeyPair
{
    public byte[] PrivateKeyBytes { get; }
    public byte[] PublicKeyBytes { get; }
    public string PrivateKeyHex => ToHex(PrivateKeyBytes);
    public string PublicKeyHex => ToHex(PublicKeyBytes);

    private NostrKeyPair(byte[] priv, byte[] pub)
    {
        PrivateKeyBytes = priv;
        PublicKeyBytes = pub;
    }

    public static NostrKeyPair Generate()
    {
        Span<byte> priv = stackalloc byte[32];
        do { RandomNumberGenerator.Fill(priv); }
        while (!ECPrivKey.TryCreate(priv, out _));

        ECPrivKey.TryCreate(priv, out var key);
        var pub = key!.CreateXOnlyPubKey();
        Span<byte> pubBytes = stackalloc byte[32];
        pub.WriteToSpan(pubBytes);
        return new NostrKeyPair(priv.ToArray(), pubBytes.ToArray());
    }

    public static NostrKeyPair FromHex(string hex)
    {
        var priv = HexToBytes(hex);
        ECPrivKey.TryCreate(priv, out var key);
        var pub = key!.CreateXOnlyPubKey();
        Span<byte> pubBytes = stackalloc byte[32];
        pub.WriteToSpan(pubBytes);
        return new NostrKeyPair(priv, pubBytes.ToArray());
    }

    public string Sign(string eventId)
    {
        var msgBytes = HexToBytes(eventId);
        ECPrivKey.TryCreate(PrivateKeyBytes, out var key);
        var sig = key!.SignBIP340(msgBytes);
        byte[] sigBytes = new byte[64];
        sig.WriteToSpan(sigBytes);
        return ToHex(sigBytes);
    }

    public static string ToHex(ReadOnlySpan<byte> bytes)
    {
        var sb = new StringBuilder(bytes.Length * 2);
        foreach (var b in bytes) sb.Append(b.ToString("x2"));
        return sb.ToString();
    }

    private static byte[] HexToBytes(string hex)
    {
        var bytes = new byte[hex.Length / 2];
        for (int i = 0; i < bytes.Length; i++)
            bytes[i] = Convert.ToByte(hex.Substring(i * 2, 2), 16);
        return bytes;
    }
}
