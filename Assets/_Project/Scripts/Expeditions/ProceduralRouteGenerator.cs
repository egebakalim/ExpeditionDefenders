
using System;
using UnityEngine;

public static class ProceduralRouteGenerator
{
    private const float StartX = -20f;
    private const float EndX = 20f;

    private const float MinimumZ = -14f;
    private const float RowSpacing = 7f;

    private const int RowCount = 5;

    private static readonly float[] TurnColumns =
    {
        -12f,
        -4f,
        4f,
        12f
    };

    public static Vector3[] Generate(int seed)
    {
        System.Random random =
            new System.Random(seed);

        int currentRow = random.Next(RowCount);

        Vector3[] waypoints =
            new Vector3[TurnColumns.Length * 2 + 2];

        int index = 0;

        waypoints[index++] = new Vector3(
            StartX,
            0f,
            GetRowZ(currentRow));

        foreach (float column in TurnColumns)
        {
            waypoints[index++] = new Vector3(
                column,
                0f,
                GetRowZ(currentRow));

            currentRow = SelectNextRow(
                currentRow,
                random);

            waypoints[index++] = new Vector3(
                column,
                0f,
                GetRowZ(currentRow));
        }

        waypoints[index] = new Vector3(
            EndX,
            0f,
            GetRowZ(currentRow));

        return waypoints;
    }

    private static int SelectNextRow(
        int currentRow,
        System.Random random)
    {
        int minimum = Mathf.Max(
            0, currentRow - 2);

        int maximum = Mathf.Min(
            RowCount - 1, currentRow + 2);

        int candidateCount = maximum - minimum;

        int selected =
            minimum + random.Next(candidateCount);

        if (selected >= currentRow)
        {
            selected++;
        }

        return selected;
    }

    private static float GetRowZ(int row)
    {
        return MinimumZ + row * RowSpacing;
    }

    public static float CalculateLength(
        Vector3[] waypoints)
    {
        if (waypoints == null)
            return 0f;

        float length = 0f;

        for (int i = 1; i < waypoints.Length; i++)
        {
            length += Vector3.Distance(
                waypoints[i - 1],
                waypoints[i]);
        }

        return length;
    }
}
