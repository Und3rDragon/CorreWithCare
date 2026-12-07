using System;
using Celeste;

namespace CorreWithCare.Entities.Endscreen;

[exa.Credits("Xaphan for XaphanHelper Custom Endscreen Controller codes")]
[exa.Note("Partially inspired from Chronia Points Game and XaphanHelper")]
public static class EndscreenStats
{
    public static bool IsCampaign(int requirementsCheck)
    {
        return requirementsCheck == CheckScope.Campaign;
    }

    public static bool CheckFlags(Session session, string flags)
    {
        foreach (string flag in flags.Split(','))
        {
            string name = flag.Trim();

            if (name.Length == 0)
            {
                continue;
            }

            if (!session.GetFlag(name))
            {
                return false;
            }
        }

        return true;
    }

    public static long GetTime(int requirementsCheck, Session session)
    {
        if (!IsCampaign(requirementsCheck))
        {
            return session.Time;
        }

        long time = 0;

        foreach (AreaStats area in SaveData.Instance.LevelSetStats.Areas)
        {
            foreach (AreaModeStats mode in area.Modes)
            {
                if (mode != null)
                {
                    time += mode.TimePlayed;
                }
            }
        }

        return time;
    }

    public static string GetTimeString(int requirementsCheck, Session session)
    {
        return TimeSpan.FromTicks(GetTime(requirementsCheck, session)).ShortGameplayFormat();
    }

    public static int GetStrawberries(int requirementsCheck, Session session)
    {
        if (!IsCampaign(requirementsCheck))
        {
            return session.Strawberries.Count;
        }

        return SaveData.Instance.TotalStrawberries_Safe;
    }

    public static int GetMaxStrawberries(int requirementsCheck, Session session)
    {
        if (!IsCampaign(requirementsCheck))
        {
            return session.MapData.DetectedStrawberries;
        }

        return SaveData.Instance.LevelSetStats.MaxStrawberries;
    }

    public static float GetItemPercent(int requirementsCheck, Session session)
    {
        int currentStrawberries;
        int totalStrawberries;
        int currentHearts;
        int totalHearts;
        int currentCassettes;
        int totalCassettes;

        if (!IsCampaign(requirementsCheck))
        {
            currentStrawberries = session.Strawberries.Count;
            totalStrawberries = session.MapData.DetectedStrawberries;
            currentHearts = session.HeartGem ? 1 : 0;
            totalHearts = session.MapData.DetectedHeartGem ? 1 : 0;
            currentCassettes = session.Cassette ? 1 : 0;
            totalCassettes = session.MapData.DetectedCassette ? 1 : 0;
        }
        else
        {
            LevelSetStats stats = SaveData.Instance.LevelSetStats;

            currentStrawberries = SaveData.Instance.TotalStrawberries_Safe;
            totalStrawberries = stats.MaxStrawberries;
            currentHearts = stats.TotalHeartGems;
            totalHearts = stats.MaxHeartGems;
            currentCassettes = stats.TotalCassettes;
            totalCassettes = stats.MaxCassettes;
        }

        int total = totalStrawberries + totalHearts + totalCassettes;

        if (total == 0)
        {
            return 0f;
        }

        return (currentStrawberries + currentHearts + currentCassettes) * 100f / total;
    }
}
