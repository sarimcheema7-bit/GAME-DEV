using UnityEditor;

// Rebuilds every ChronoBlade setup step in order (each one is idempotent)
public static class RunAllSetup
{
    [MenuItem("ChronoBlade/Setup/Run All Phases", priority = 0)]
    public static void Run()
    {
        NeonSetup.Run();
        ElementSetup.Run();
        TimeSetup.Run();
        StorySetup.Run();
        PolishSetup.Run();
        CoverageSetup.Run();
        TouchSetup.Run();
        RiftSetup.Run();   // copies Ruins, so it comes last
    }
}
