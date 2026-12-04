using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.Networking;
using UnityEngine.Pool;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using SortingGroup = UnityEngine.Rendering.SortingGroup;
using SkeletonRenderer = Spine.Unity.SkeletonRenderer;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Unity.Collections;
using Unity.Jobs;
using Unity.VisualScripting;
using UnityEngine.U2D;
using PlantType = MixData.PlantType;
using Towards = Corner.Towards;
using BulletType = CreateBullet.BulletType;
using Layer = PlaceRule.Layer;
using BoardTag = Board.BoardTag;
using BLiveConfig = OpenBLive.Runtime.BLiveConfig;
using WorkView = HoverGardenInterface.WorkView;
using Indicator = HoverGardenInterface.Indicator;
using Core;
using GameLevel;
using GameLevel.Scene;
using GameLevel.IZ;
using GameLevel.Abyss;
using GameLevel.Tower;
using GameLevel.OnLine;
using GameLevel.EventNodes;
using GameLevel.RogueShooting;
using GameLevel.RogueShooting.CurseBuffs;
using AdvBuffData;
using ZenGarden;
using AutoChess;
using RhythmGame;
using RhythmGameEditor;
using VarietyFX;
using PVPScaryPot;
using HuaLun;
using UI;

public class DoubleArrIO
{
    public DoubleArrIO()
    {
    }
    public static string ArrToString<T>(T[,] arr)
    {
        if (arr == null) return string.Empty;
        int r = arr.GetLength(0), c = arr.GetLength(1);
        var sb = new StringBuilder();
        sb.Append(r).Append('x').Append(c).Append(':');
        for (int i = 0; i < r; i++)
        {
            if (i > 0) sb.Append(';');
            for (int j = 0; j < c; j++)
            {
                if (j > 0) sb.Append(',');
                sb.Append(arr[i, j]);
            }
        }
        return sb.ToString();
    }
    public static T[,] StringToArr<T>(string str)
    {
        if (string.IsNullOrEmpty(str)) return new T[0, 0];
        int colon = str.IndexOf(':');
        if (colon <= 0) return new T[0, 0];
        var dims = str.Substring(0, colon).Split('x');
        if (dims.Length != 2 || !int.TryParse(dims[0], out int rows) || !int.TryParse(dims[1], out int cols)) return new T[0, 0];
        var res = new T[rows, cols];
        var rowStrs = str.Substring(colon + 1).Split(';');
        for (int i = 0; i < Math.Min(rows, rowStrs.Length); i++)
        {
            var cells = rowStrs[i].Split(',');
            for (int j = 0; j < Math.Min(cols, cells.Length); j++)
                res[i, j] = (T)Convert.ChangeType(cells[j], typeof(T));
        }
        return res;
    }
}
