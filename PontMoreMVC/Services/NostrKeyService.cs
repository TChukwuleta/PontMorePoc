namespace PontMoreMVC.Services;

public class NostrKeyService
{
    private const string KeyFile = "keys.txt";
    public NostrKeyPair KeyPair { get; }

    public NostrKeyService()
    {
        if (File.Exists(KeyFile))
        {
            var hex = File.ReadAllText(KeyFile).Trim();
            KeyPair = NostrKeyPair.FromHex(hex);
        }
        else
        {
            KeyPair = NostrKeyPair.Generate();
            File.WriteAllText(KeyFile, KeyPair.PrivateKeyHex);
        }
    }
}
