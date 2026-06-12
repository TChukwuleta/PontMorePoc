using System.Text.Json;
using Websocket.Client;

namespace PontMoreMVC.Services;

public class NostrRelayService
{
    public async Task<(bool Accepted, string Message)> PublishAsync(NostrEvent ev, string relayUrl)
    {

        using var client = new WebsocketClient(new Uri(relayUrl))
        {
            ReconnectTimeout = TimeSpan.FromSeconds(10),
            IsReconnectionEnabled = false,
        };

        var tcs = new TaskCompletionSource<(bool, string)>();

        client.MessageReceived.Subscribe(msg =>
        {
            try
            {
                var doc = JsonDocument.Parse(msg.Text ?? "");
                var arr = doc.RootElement;
                if (arr.GetArrayLength() >= 3 &&
                    arr[0].GetString() == "OK" &&
                    arr[1].GetString() == ev.Id)
                {
                    tcs.TrySetResult((arr[2].GetBoolean(), arr.GetArrayLength() > 3 ? arr[3].GetString() ?? "" : ""));
                }
            }
            catch { }
        });

        await client.StartOrFail();
        client.Send(ev.ToPublishJson());

        var winner = await Task.WhenAny(tcs.Task, Task.Delay(TimeSpan.FromSeconds(10)));
        if (winner != tcs.Task) return (false, "timeout");
        return await tcs.Task;
    }

    public async Task<List<NostrEvent>> DiscoverAgentsAsync(string relayUrl)
    {
        var results = new List<NostrEvent>();
        var eose = new TaskCompletionSource();


        using var client = new WebsocketClient(new Uri(relayUrl))
        {
            ReconnectTimeout = TimeSpan.FromSeconds(10),
            IsReconnectionEnabled = false,
        };

        client.MessageReceived.Subscribe(msg =>
        {
            try
            {
                var doc = JsonDocument.Parse(msg.Text ?? "");
                var arr = doc.RootElement;
                var type = arr[0].GetString();

                if (type == "EVENT")
                {
                    var ev = JsonSerializer.Deserialize<NostrEvent>(arr[2].GetRawText());
                    if (ev != null) results.Add(ev);
                }

                if (type == "EOSE") eose.TrySetResult();
            }
            catch { }
        });

        await client.StartOrFail();

        var filter = new { kinds = new[] { 30360 }, limit = 50 };
        var req = JsonSerializer.Serialize(new object[] { "REQ", "discover", filter });
        client.Send(req);

        await Task.WhenAny(eose.Task, Task.Delay(TimeSpan.FromSeconds(10)));
        return results;
    }
}
