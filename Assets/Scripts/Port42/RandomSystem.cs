using System;
using System.Collections.Generic;
using UnityEngine;

public static class RandomSystem
{
    public static float Value => UnityEngine.Random.value;

    public static float Range(float min, float max) => UnityEngine.Random.Range(min, max);

    public static int Range(int min, int max) => UnityEngine.Random.Range(min, max);
}
