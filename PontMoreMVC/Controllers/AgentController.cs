using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using PontMoreMVC.Models;
using PontMoreMVC.Services;

namespace PontMoreMVC.Controllers;

public class AgentController : Controller
{
    private readonly NostrKeyService _keys;
    private readonly NostrEventService _eventService;
    private readonly NostrRelayService _relayService;

    public AgentController(NostrKeyService keys, NostrEventService eventService, NostrRelayService relayService)
    {
        _keys = keys;
        _eventService = eventService;
        _relayService = relayService;
    }

    // ── Discover ─────────────────────────────────────────────────────────

    [HttpGet]
    public IActionResult Discover()
    {
        return View(new DiscoverViewModel());
    }

    [HttpPost]
    public async Task<IActionResult> Discover(string relayUrl = "wss://nos.lol")
    {
        var model = new DiscoverViewModel { RelayUrl = relayUrl, Queried = true };
        try
        {
            var events = await _relayService.DiscoverAgentsAsync(relayUrl);
            model.Agents = events.Select(AgentCardViewModel.FromEvent).ToList();
        }
        catch (Exception ex)
        {
            model.Error = ex.Message;
        }
        return View(model);
    }

    // ── Publish ──────────────────────────────────────────────────────────

    [HttpGet]
    public IActionResult Publish()
    {
        ViewBag.Pubkey = _keys.KeyPair.PublicKeyHex;
        return View(new PublishAgentViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Publish(PublishAgentViewModel form)
    {
        ViewBag.Pubkey = _keys.KeyPair.PublicKeyHex;

        if (!ModelState.IsValid)
            return View(form);

        var ev = _eventService.BuildAgentDefinition(form, _keys.KeyPair);
        var (accepted, message) = await _relayService.PublishAsync(ev, form.PreferredRelay);

        var result = new PublishResultViewModel
        {
            Success = accepted,
            Message = accepted ? "Accepted by relay" : message,
            EventId = ev.Id,
            Pubkey = ev.Pubkey,
            Address = $"30360:{ev.Pubkey}:{form.DTag}",
            RelayUrl = form.PreferredRelay,
        };

        return View("PublishResult", result);
    }
}
