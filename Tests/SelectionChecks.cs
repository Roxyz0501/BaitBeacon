using BaitBeacon;

internal static class SelectionChecks
{
    public static void Run(string root, BaitCatalog catalog, Action<bool, string> check)
    {
        var dir = Directory.CreateDirectory(Path.Combine(root, "selection")).FullName;
        var own = Directory.CreateDirectory(Path.Combine(dir, "BaitBeacon")).FullName;
        var lists = new SavedLists(own);
        check(lists.Error == "missing" && lists.ReadAttempts == 0, "missing companion is idle");
        var folder = Directory.CreateDirectory(Path.Combine(dir, "GATHERbuddyReborn")).FullName;
        var path = Path.Combine(folder, "auto_gather_lists.json");
        const string original = """
            [{"Name":"A","ItemIds":[0,36679,36679,41299,42,999999],"EnabledItems":{"41299":false}},
             {"Name":"B","ItemIds":[41299,36679]}]
            """;
        File.WriteAllText(path, original);
        check(lists.Reload() && lists.Lists[0].ItemIds.SequenceEqual([36679u, 42u, 999999u])
            && lists.Lists[1].ItemIds.SequenceEqual([41299u, 36679u]), "late discovery, deduplication and per-list flags");

        var visits = 0;
        var selection = new BaitSelection(catalog, id => { visits++; return id != 42; }, id => id is 36593 or 38808);
        selection.Select(lists.Lists, "/A");
        var result = selection.Result;
        check(result.BaitIds.SetEquals([36593u]) && result.UnknownFishIds.SetEquals([999999u]), "rod filter and missing bait");
        var firstVisits = visits;
        var stamp = File.GetLastWriteTimeUtc(path);
        File.WriteAllText(path, original.Replace("36679]}", "36683]}"));
        File.SetLastWriteTimeUtc(path, stamp.AddSeconds(2));
        check(lists.Reload(), "changed timestamp refreshes equal-sized file");
        selection.Select(lists.Lists, "/A");
        check(ReferenceEquals(result, selection.Result) && visits == firstVisits && selection.Selected == lists.Lists[0],
            "unrelated edit skips classification and keeps current selection");

        var calls = 0;
        var language = "ja";
        var rows = new BaitRows(id => { calls++; return language + id; });
        rows.Prepare(result, language);
        var text = rows.Bait.Single().Line(23);
        for (int i = 0; i < 100; i++) rows.Prepare(result, language);
        check(calls == 2 && rows.Unknown.Single() == "ja999999" && ReferenceEquals(text, rows.Bait.Single().Line(23)),
            "unchanged rows reuse names and lines");
        check(rows.Bait.Single().Line(0) == "ja36593  |  所持品内: 0", "inventory count updates to zero");
        language = "en";
        rows.Prepare(result, language);
        check(calls == 4 && rows.Unknown.Single() == "en999999" && rows.Bait.Single().Line(0) == "en36593  |  In inventory: 0",
            "language switch refreshes unknown fish, names and quantity labels");

        var preservedStamp = File.GetLastWriteTimeUtc(path);
        var changed = File.ReadAllText(path).Replace("36679", "41299");
        File.WriteAllText(path, changed);
        File.SetLastWriteTimeUtc(path, preservedStamp);
        check(!lists.Reload() && lists.Reload(retry: true), "manual refresh bypasses identical metadata");
        selection.Select(lists.Lists, "/A");
        rows.Prepare(selection.Result, language);
        check(rows.Bait.Length == 0 && rows.Unknown.Length == 1, "selected content change removes stale markers");
        selection.Select(lists.Lists, "/B");
        rows.Prepare(selection.Result, language);
        check(rows.Bait.Single().Id == 38808, "switching lists updates bait immediately");
        File.WriteAllText(path, "[]");
        check(lists.Reload(), "length change reloads a cleared list");
        selection.Select(lists.Lists, "/B");
        rows.Prepare(selection.Result, language);
        check(selection.Selected == null && rows.Bait.Length == 0 && rows.Unknown.Length == 0, "removed selection clears rows");
    }
}
