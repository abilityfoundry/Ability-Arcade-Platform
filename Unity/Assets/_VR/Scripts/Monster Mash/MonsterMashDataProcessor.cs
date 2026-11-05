using System;
using System.Collections.Generic;

public static class MonsterMashDataProcessor
{

    public static List<MonsterMashDailyDataPoint> CalculateMonsterMashDailyAverages(List<MonsterMashSessionRecord> records)
    {
        // Sort by time
        records.Sort((a, b) => DateTime.Parse(a.Timestamp).CompareTo(DateTime.Parse(b.Timestamp)));

        List<MonsterMashDailyDataPoint> dailyDataList = new List<MonsterMashDailyDataPoint>();
        if (records.Count == 0)
            return dailyDataList;

        DateTime currentDate = DateTime.Parse(records[0].Timestamp).Date;
        float sumCompletion = 0f;
        float sumAccuracy = 0f;
        int count = 0;

        foreach (var r in records)
        {
            DateTime rDate = DateTime.Parse(r.Timestamp).Date;
            if (rDate == currentDate)
            {
                sumCompletion += r.CompletionTime;
                sumAccuracy += r.Accuracy;
                count++;
            }
            else
            {
                dailyDataList.Add(new MonsterMashDailyDataPoint(
                    currentDate.ToString("yyyy-MM-dd"),
                    sumCompletion / count,
                    sumAccuracy / count,
                    count
                ));

                // Initialize the next day
                currentDate = rDate;
                sumCompletion = r.CompletionTime;
                sumAccuracy = r.Accuracy;
                count = 1;
            }
        }

        // Final group of data
        dailyDataList.Add(new MonsterMashDailyDataPoint(
            currentDate.ToString("yyyy-MM-dd"),
            sumCompletion / count,
            sumAccuracy / count,
            count
        ));

        dailyDataList.Sort((a, b) => a.Date.CompareTo(b.Date));
        return dailyDataList;
    }

    public static List<MonsterMashAttemptDataPoint> CalculateMonsterMashAttemptData(List<MonsterMashSessionRecord> records)
    {
        records.Sort((a, b) => DateTime.Parse(a.Timestamp).CompareTo(DateTime.Parse(b.Timestamp)));

        List<MonsterMashAttemptDataPoint> attemptDataList = new List<MonsterMashAttemptDataPoint>();
        for (int i = 0; i < records.Count; i++)
        {
            var r = records[i];
            attemptDataList.Add(new MonsterMashAttemptDataPoint(i + 1, r.CompletionTime, r.Accuracy));
        }

        return attemptDataList;
    }

}
