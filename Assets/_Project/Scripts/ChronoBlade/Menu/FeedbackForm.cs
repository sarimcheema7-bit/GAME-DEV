using System;
using System.IO;
using UnityEngine;
using UnityEngine.UIElements;

// "Send Feedback": a short form (rating, what was played, comments) saved
// as a JSON file under persistentDataPath/feedback/ for the playtest log
public static class FeedbackForm
{
    [Serializable]
    private class Entry
    {
        public string time, version, mode, difficulty, comments;
        public int rating;
        public string bestRift;
    }

    public static string Folder => Path.Combine(Application.persistentDataPath, "feedback");

    public static void Bind(VisualElement panel, Action close)
    {
        var rating = panel.Q<SliderInt>("feedback-rating");
        var mode = panel.Q<DropdownField>("feedback-mode");
        var text = panel.Q<TextField>("feedback-text");
        var status = panel.Q<Label>("feedback-status");
        mode.choices = new() { "Story", "Chrono Rift", "Both" };
        mode.index = 0;

        panel.Q<Button>("feedback-send").clicked += () =>
        {
            if (string.IsNullOrWhiteSpace(text.value))
            {
                status.text = "Write a few words first.";
                return;
            }
            string path = Save(rating.value, mode.value, text.value);
            status.text = "Thanks! Saved to " + path;
            text.value = "";
        };
        panel.Q<Button>("feedback-back").clicked += () =>
        {
            status.text = "";
            close();
        };
    }

    public static string Save(int rating, string mode, string comments)
    {
        Directory.CreateDirectory(Folder);
        var entry = new Entry
        {
            time = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
            version = Application.version,
            mode = mode,
            difficulty = Difficulty.Names[Difficulty.Index],
            rating = rating,
            comments = comments.Trim(),
            bestRift = RiftDirector.BestText(),
        };
        string path = Path.Combine(Folder, $"feedback_{DateTime.Now:yyyyMMdd_HHmmss}.json");
        File.WriteAllText(path, JsonUtility.ToJson(entry, true));
        return path;
    }
}
