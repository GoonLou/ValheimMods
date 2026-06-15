using System;
using ConfigurableFire;

public static class FireConfigProfileTests
{
    public static int Main()
    {
        AssertMatch("fire_pit(Clone)", "fire_pit");
        AssertMatch("bonfire", "bonfire");
        AssertMatch("hearth(Clone)", "hearth");
        AssertMatch("groundtorch_wood(Clone)", "wood_torch");
        AssertMatch("groundtorch_green(Clone)", "green_torch");
        AssertMatch("groundtorch_blue(Clone)", "blue_torch");
        AssertMatch("groundtorch(Clone)", "iron_torch");
        AssertMatch("walltorch(Clone)", "sconce");
        AssertMatch("piece_bathtub(Clone)", "hot_tub");
        AssertNoMatch("piece_workbench(Clone)");

        Console.WriteLine("FireConfigProfileTests passed");
        return 0;
    }

    private static void AssertMatch(string prefabName, string expectedKey)
    {
        FireConfigProfile profile = FireConfigProfile.Match(prefabName);
        if (profile == null || profile.Key != expectedKey)
        {
            string actualKey = profile == null ? "<null>" : profile.Key;
            throw new InvalidOperationException(prefabName + " matched " + actualKey + ", expected " + expectedKey);
        }
    }

    private static void AssertNoMatch(string prefabName)
    {
        FireConfigProfile profile = FireConfigProfile.Match(prefabName);
        if (profile != null)
        {
            throw new InvalidOperationException(prefabName + " unexpectedly matched " + profile.Key);
        }
    }
}
