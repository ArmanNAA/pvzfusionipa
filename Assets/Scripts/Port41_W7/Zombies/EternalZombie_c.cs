using System.Collections.Generic;
using UnityEngine;

public class EternalZombie_c : EternalZombie_a
{
    private readonly Queue<Plant> _targets = new Queue<Plant>();
    private Plant _dashTarget;
    private Vector3 _dashStart;
    private Vector3 _dashEnd;
    private float _dashElapsed;
    private int _dashColumn;
    private bool _preparingDash;
    private const float DashDuration = 0.2f;
    private const int DashTargetLimit = 4;

    protected override void Awake()
    {
        base.Awake();
        attributeCountDown = Random.Range(4.4f, 7.54f);
    }

    protected override void Update()
    {
        base.Update();
        if (GameAPP.theGameStatus != 0 || theStatus == (int)ZombieStatus.Dying || theHealth <= 0f)
            return;

        if (theStatus == (int)ZombieStatus.Eternal_moving)
        {
            MoveUpdate();
            return;
        }

        if (_preparingDash) return;
        attributeCountDown -= Time.deltaTime;
        if (attributeCountDown <= 0f)
            AttributeEvent();
    }

    protected override void OnAnimatorMove()
    {
        if (theStatus != (int)ZombieStatus.Eternal_moving)
            base.OnAnimatorMove();
    }

    public virtual void AttributeEvent()
    {
        if (GameAPP.theGameStatus != 0 || board == null || anim == null || theSpeed <= 0f
            || beforeDying || theHealth <= 0f || !Lawnf.InLandStatus(this)
            || Column <= 4 || isMindControlled || _preparingDash
            || theStatus == (int)ZombieStatus.Eternal_moving)
            return;

        attributeCountDown = Random.Range(4.4f, 7.54f);
        SearchPlant();
        if (_targets.Count == 0) return;

        _preparingDash = true;
        anim.SetTrigger("quickMove");
    }

    public virtual void EndSpecialMove()
    {
        _preparingDash = false;
        _dashTarget = null;
        _targets.Clear();
        anim?.SetBool("moving", false);
        if (theStatus != (int)ZombieStatus.Eternal_moving) return;

        ChangeStatus((int)ZombieStatus.Default);
        var effect = CreateParticle.SetParticle(11, transform.position, Mathf.Clamp(theZombieRow, 0, 5));
        if (effect != null && board != null) effect.transform.SetParent(board.transform, true);
    }

    public virtual void EnterMoving()
    {
        if (GameAPP.theGameStatus != 0 || board == null || beforeDying
            || theStatus == (int)ZombieStatus.Dying || theHealth <= 0f
            || theStatus == (int)ZombieStatus.Eternal_moving)
            return;

        if (!_preparingDash) SearchPlant();
        _preparingDash = false;
        if (isMindControlled || _targets.Count == 0) return;

        GameAPP.PlaySound(42, 0.3f, 1.6f);
        ChangeStatus((int)ZombieStatus.Eternal_moving);
        anim?.SetBool("moving", true);
        SetNextTargetPosition();
    }

    public virtual void PlayEatSound2() { GameAPP.PlaySound(Random.Range(0, 3)); }

    private void SearchPlant()
    {
        _targets.Clear();
        var gridSystem = board.EnsureGridSystem();
        for (int column = Column; column >= 0 && _targets.Count < DashTargetLimit; column--)
        {
            var grid = gridSystem.GetGrid(column, theZombieRow);
            if (grid == null) continue;
            Plant target = null;
            foreach (var plant in grid.plants)
            {
                if (!IsDashTarget(plant) || plant.isLily || plant.isPot || plant.isFly) continue;
                if (target == null || plant.isPumpkin)
                    target = plant;
            }
            if (target != null) _targets.Enqueue(target);
        }
    }

    private bool IsDashTarget(Plant plant)
    {
        return plant != null && plant.board == board && plant.thePlantRow == theZombieRow
            && plant.thePlantHealth > 0 && plant.isActiveAndEnabled;
    }

    public virtual void SetNextTargetPosition()
    {
        if (theStatus != (int)ZombieStatus.Eternal_moving || GameAPP.theGameStatus != 0) return;

        _dashTarget = null;
        while (_targets.Count > 0)
        {
            var plant = _targets.Dequeue();
            if (!IsDashTarget(plant)) continue;
            _dashTarget = plant;
            _dashColumn = plant.thePlantColumn;
            _dashStart = transform.position;
            _dashEnd = _dashStart;
            _dashEnd.x = plant.transform.position.x;
            _dashElapsed = 0f;
            return;
        }
        EndSpecialMove();
    }

    protected new virtual void MoveUpdate()
    {
        if (GameAPP.theGameStatus != 0 || theStatus != (int)ZombieStatus.Eternal_moving) return;
        if (isMindControlled || board == null)
        {
            EndSpecialMove();
            return;
        }

        if (theSpeed <= 0f) return;
        if (!IsDashTarget(_dashTarget) || _dashTarget.thePlantColumn != _dashColumn)
        {
            SetNextTargetPosition();
            return;
        }

        _dashElapsed = Mathf.Min(DashDuration, _dashElapsed + Time.deltaTime);
        transform.position = Vector3.Lerp(_dashStart, _dashEnd, _dashElapsed / DashDuration);
        AdjustPosition();
        if (_dashElapsed < DashDuration) return;

        _dashTarget.FlashOnce();
        _dashTarget.TakeDamage(100);
        GameAPP.PlaySound(Random.Range(129, 131), 0.5f, 1f);
        SetNextTargetPosition();
    }
}
