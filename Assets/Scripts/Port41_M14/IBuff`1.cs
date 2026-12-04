using System;
using System.Collections.Generic;
using UnityEngine;
using PlantType = MixData.PlantType;

public interface IBuff<T>
{
    T BuffType { get; }
    string Description { get; }
    void OnBoardEnd(Board board);
    void OnBoardLateStart(Board board);
    void OnBoardStart(Board board);
    void OnSelect(Board board);
    void ReinforcePlant(Board board, Plant plant);
    void ReinforceZombie(Zombie zombie);
}
