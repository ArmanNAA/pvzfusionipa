using UnityEngine;

public interface IAirCrashable
{
    void OnAirCrash();
}

public interface IChargeByFire
{
    void ChargeByFire(int value = 1);
}

public interface IClickable
{
    int Priority { get; }
    bool OnClick(Mouse mouse);
}

public interface IGreenSign
{

    void BreakDown(int column, int row);
}

public interface IRedSignal
{

    void BreakDown(int column, int row);
}

public interface ISunCollector
{
    void OnCollectSun(int value);
}
