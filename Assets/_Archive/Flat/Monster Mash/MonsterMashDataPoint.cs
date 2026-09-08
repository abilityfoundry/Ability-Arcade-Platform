using System;

[System.Serializable]
public class MonsterMashDailyDataPoint
{
    public string DateString;      // 格式 "yyyy-MM-dd"
    public float AvgCompletionTime;
    public float AvgAccuracy;
    public int Count;

    public DateTime Date => DateTime.Parse(DateString);

    public MonsterMashDailyDataPoint(string dateString, float avgCompletion, float avgAccuracy, int count)
    {
        DateString = dateString;
        AvgCompletionTime = avgCompletion;
        AvgAccuracy = avgAccuracy;
        Count = count;
    }
}

[System.Serializable]
public class MonsterMashAttemptDataPoint
{
    public int AttemptIndex;       // 第几次尝试
    public float CompletionTime;
    public float Accuracy;

    public MonsterMashAttemptDataPoint(int attemptIndex, float completionTime, float accuracy)
    {
        AttemptIndex = attemptIndex;
        CompletionTime = completionTime;
        Accuracy = accuracy;
    }
}
