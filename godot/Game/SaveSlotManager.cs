#nullable enable
using Godot;
using ProjectMenagerie.Core;
using System.Collections.Generic;

namespace ProjectMenagerie.Game;

/// <summary>
/// Manages 3 manual save slots (slot_0..slot_2) plus autosave.json in user://.
/// </summary>
public static class SaveSlotManager
{
    public static string ActiveSlotId { get; set; } = "slot_0";

    private static string PathFor(string slotId) => $"user://{slotId}.json";

    public static SaveFile LoadOrCreate(string slotId)
    {
        ActiveSlotId = slotId;
        SaveFile? parsed = TryLoad(slotId);
        if (parsed != null) return parsed;
        SaveFile fresh = SaveSystem.CreateEmptySave((long)Time.GetUnixTimeFromSystem());
        SaveToSlot(slotId, fresh);
        return fresh;
    }

    public static SaveFile? TryLoad(string slotId)
    {
        string path = PathFor(slotId);
        if (!FileAccess.FileExists(path)) return null;
        using var f = FileAccess.Open(path, FileAccess.ModeFlags.Read);
        return f != null ? SaveSystem.ParseEnvelope(f.GetAsText()) : null;
    }

    public static void SaveToSlot(string slotId, SaveFile save)
    {
        save.SavedAt = (long)Time.GetUnixTimeFromSystem();
        using var f = FileAccess.Open(PathFor(slotId), FileAccess.ModeFlags.Write);
        f?.StoreString(SaveSystem.SerializeEnvelope(save));
    }

    public static void SaveActiveAndAuto(SaveFile save)
    {
        SaveToSlot(ActiveSlotId, save);
        if (ActiveSlotId != "autosave")
            SaveToSlot("autosave", save);
    }

    public static List<SaveSlotSummary> ListSummaries()
    {
        var list = new List<SaveSlotSummary>(SaveSystem.SaveSlotIds.Length);
        foreach (string id in SaveSystem.SaveSlotIds)
        {
            SaveFile? s = TryLoad(id);
            if (s == null)
                list.Add(new SaveSlotSummary(id, false, "Empty", "-", 0, 0, 0, 0, 0));
            else
                list.Add(new SaveSlotSummary(id, true, s.Player.Name, s.Player.MapId, s.Party.Count, s.Box.Count, s.Currencies.Coins, s.Currencies.Sigils, s.SavedAt));
        }
        return list;
    }
}
