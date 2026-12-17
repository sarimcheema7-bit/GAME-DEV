public static class SaveMigrations
{
    public static SaveData Upgrade(SaveData data, int target)
    {
        while (data.version < target)
        {
            switch (data.version)
            {
                case 1: FromV1(data); break;
                case 2: FromV2(data); break;
                case 3: FromV3(data); break;
            }
            data.version++;
        }
        return data;
    }

    // v1 → v2: появился инвентарь — пустой по умолчанию
    private static void FromV1(SaveData d) { /* добавить пустую запись */ }

    // v2 → v3: поле gold переехало в кошелёк
    private static void FromV2(SaveData d) { /* перенести значение */ }

    // v3 -> v4: ChronoBlade story. A Ruins save from before the story has
    // already reached the hub, so it continues at the start of Chapter 1
    // with no shards; StoryDirector fills in the defaults.
    public const string StoryEntrySuffix = "/StoryDirector";

    private static void FromV3(SaveData d)
    {
        foreach (var e in d.entries)
            if (e.id.EndsWith(StoryEntrySuffix)) return;   // already has a story
        d.entries.Add(new SaveEntry
        {
            id = "story" + StoryEntrySuffix,
            json = "{\"chapter\":1,\"migrated\":true}",
        });
    }
}
