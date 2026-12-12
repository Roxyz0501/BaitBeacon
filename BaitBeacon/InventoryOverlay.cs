using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Client.UI.Misc;
using Bounds = FFXIVClientStructs.FFXIV.Common.Math.Bounds;
using FFXIVClientStructs.FFXIV.Component.GUI;

namespace BaitBeacon;

public sealed unsafe class InventoryOverlay(IGameGui gui)
{
    private const uint Border = 0xFF00BFFF;
    private const uint Fill = 0x3300BFFF;

    private static readonly string[] LargeGrids = ["InventoryGrid0", "InventoryGrid1"];
    private static readonly string[] ExpandedGrids = ["InventoryGrid0E", "InventoryGrid1E", "InventoryGrid2E", "InventoryGrid3E"];
    private long nextProbe;
    private int lastTargets;

    // Setup/show events wake the next draw. Periodically check for missed notifications too.
    internal void ProbeNow() => nextProbe = 0;

    public void Draw(IReadOnlySet<uint> bait, Configuration config)
        => DrawAt(bait, config, Environment.TickCount64);

    internal void DrawAt(IReadOnlySet<uint> bait, Configuration config, long now)
    {
        if (!config.HighlightEnabled || bait.Count == 0 ||
            !(config.HighlightInventory || config.HighlightRetainer || config.HighlightSaddlebag))
        {
            ProbeNow();
            return;
        }
        var targets = (config.HighlightInventory ? 1 : 0) | (config.HighlightRetainer ? 2 : 0)
            | (config.HighlightSaddlebag ? 4 : 0);
        if (targets == lastTargets && now < nextProbe) return;
        lastTargets = targets;
        nextProbe = 0;

        var normal = config.HighlightInventory ? FindVisible("Inventory") : null;
        var large = config.HighlightInventory ? FindVisible("InventoryLarge") : null;
        var expanded = config.HighlightInventory ? FindVisible("InventoryExpansion") : null;
        var retainer = config.HighlightRetainer ? FindVisible("InventoryRetainer") : null;
        var saddle = config.HighlightSaddlebag ? FindVisible("InventoryBuddy") : null;
        if (normal == null && large == null && expanded == null && retainer == null && saddle == null)
        {
            nextProbe = now + 100;
            return;
        }

        var order = ItemOrderModule.Instance();
        var inventory = InventoryManager.Instance();
        if (order == null || inventory == null) return;

        // The sorter can point to any physical page. Reuse containers only within this draw
        // and container family. Always read current slots, tab indices and node bounds.
        var playerSorter = order->InventorySorter;
        if (playerSorter != null && (normal != null || large != null || expanded != null))
        {
            Span<nint> pages = stackalloc nint[4];
            pages.Clear();
            if (normal != null)
                DrawGrid("InventoryGrid", playerSorter, inventory, bait, ((AddonInventory*)normal)->TabIndex, 0, pages);
            if (large != null)
            {
                var tab = ((AddonInventoryLarge*)large)->TabIndex;
                for (var grid = 0; grid < LargeGrids.Length; grid++)
                    DrawGrid(LargeGrids[grid], playerSorter, inventory, bait, tab * 2 + grid, 0, pages);
            }
            if (expanded != null)
                for (var grid = 0; grid < ExpandedGrids.Length; grid++)
                    DrawGrid(ExpandedGrids[grid], playerSorter, inventory, bait, grid, 0, pages);
        }

        if (retainer != null)
        {
            var sorter = order->GetActiveRetainerSorter();
            if (sorter != null)
            {
                Span<nint> pages = stackalloc nint[7];
                pages.Clear();
                DrawGrid("RetainerGrid", sorter, inventory, bait, ((AddonInventoryRetainer*)retainer)->TabIndex, 10000, pages);
            }
        }

        if (saddle != null) DrawSaddlebag(saddle, order, inventory, bait);
    }

    private AtkUnitBase* FindVisible(string name)
    {
        var addon = gui.GetAddonByName<AtkUnitBase>(name);
        return Visible(addon) ? addon : null;
    }

    private static void DrawSaddlebag(AtkUnitBase* addon, ItemOrderModule* order, InventoryManager* inventory, IReadOnlySet<uint> bait)
    {
        Span<nint> pages = stackalloc nint[2];
        pages.Clear();
        var tab = ((AddonInventoryBuddy*)addon)->TabIndex;
        if (tab > 1) return;
        var sorter = tab == 0 ? order->SaddleBagSorter : order->PremiumSaddleBagSorter;
        var typeBase = tab == 0 ? 4000 : 4100;
        if (sorter == null) return;
        for (var pane = 0; pane < 2; pane++)
        {
            for (var cell = 0; cell < 35; cell++)
            {
                if (!Matches(sorter, inventory, bait, pane * 35 + cell, typeBase, pages)) continue;
                var nodeIndex = (pane == 0 ? 44 : 8) + (34 - cell);
                DrawNode(addon, nodeIndex);
            }
        }
    }

    private static bool Visible(AtkUnitBase* addon) => addon != null && addon->IsVisible;

    private void DrawGrid(string name, ItemOrderModuleSorter* sorter, InventoryManager* inventory,
        IReadOnlySet<uint> bait, int page, int typeBase, Span<nint> pages)
    {
        if (!InventoryPages.IsValid(typeBase, page)) return;
        var grid = gui.GetAddonByName<AtkUnitBase>(name);
        if (!Visible(grid)) return;
        for (var cell = 0; cell < 35; cell++)
        {
            if (Matches(sorter, inventory, bait, page * 35 + cell, typeBase, pages))
                DrawNode(grid, 3 + 34 - cell);
        }
    }

    private static bool Matches(ItemOrderModuleSorter* sorter, InventoryManager* inventory,
        IReadOnlySet<uint> bait, int sortedIndex, int typeBase, Span<nint> pages)
    {
        if (sorter == null || sorter->Items.First == null || sortedIndex < 0 || sortedIndex >= sorter->Items.Count) return false;
        var entry = sorter->Items[sortedIndex].Value;
        if (entry == null || entry->Slot >= 35 || !InventoryPages.IsValid(typeBase, entry->Page)) return false;
        ref var cached = ref pages[entry->Page];
        if (cached == 0) cached = (nint)inventory->GetInventoryContainer((InventoryType)(typeBase + entry->Page));
        var bag = (InventoryContainer*)cached;
        if (bag == null || !bag->IsLoaded || entry->Slot >= bag->Size) return false;
        var item = bag->GetInventorySlot(entry->Slot);
        return item != null && bait.Contains(item->ItemId);
    }

    private static void DrawNode(AtkUnitBase* addon, int index)
    {
        if (index < 0 || index >= addon->UldManager.NodeListCount) return;
        var node = addon->UldManager.NodeList[index];
        if (node == null || !node->IsVisible()) return;
        Bounds bounds = default;
        node->GetBounds(&bounds);
        if (bounds.Width is < 8 or > 100 || bounds.Height is < 8 or > 100) return;
        var min = new Vector2(bounds.Pos1.X, bounds.Pos1.Y);
        var max = new Vector2(bounds.Pos2.X, bounds.Pos2.Y);
        var draw = ImGui.GetForegroundDrawList();
        draw.AddRectFilled(min, max, Fill, 3);
        draw.AddRect(min, max, Border, 3, ImDrawFlags.None, 2.5f);
    }
}
