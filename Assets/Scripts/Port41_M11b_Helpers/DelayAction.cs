using System;
using System.Collections.Generic;
using UnityEngine;

public class DelayAction : MonoBehaviour
{
    public class ActionClip
    {
        private float timer;
        private readonly Action action;
        public bool active = true;

        public ActionClip(Action action, float timer)
        {
            this.action = action;
            this.timer = timer;
        }

        public void Update()
        {
            if (!active) return;
            timer -= Time.deltaTime;
            if (timer <= 0f)
            {
                active = false;
                action?.Invoke();
            }
        }
    }

    private readonly List<ActionClip> actions = new List<ActionClip>();

    public void SetAction(Action action, float timer)
    {
        if (action == null) return;
        actions.Add(new ActionClip(action, Mathf.Max(0f, timer)));
    }

    private void Update()
    {
        if (GameAPP.theGameStatus != 0) return;
        for (int i = actions.Count - 1; i >= 0; i--)
        {
            actions[i].Update();
            if (!actions[i].active) actions.RemoveAt(i);
        }
    }
}
