using UnityEngine;

public class PaddleController : MonoBehaviour
{
    public float speed = 10f;
    public float boundaryX = 4f;

    private bool useMouse = true;
    private int? touchOwner;

    private void Update()
    {
        if (!M16WorldPointer.CanPlay || TouchSkillRouter.ModalOpen)
        {
            touchOwner = null;
            return;
        }

        Vector3 position = transform.position;
        var board = Board.Instance;
        float minY = board?.SceneLayout?.Bounds.yMin ?? -boundaryX;
        var camera = Camera.main;
        int touchCount = M16WorldPointer.TouchCount;
        if (touchOwner is int owner)
        {
            if (!M16WorldPointer.TryRead(owner, out var screen, out var phase)
                || phase == TouchPhase.Ended || phase == TouchPhase.Canceled)
                touchOwner = null;
            else if (M16WorldPointer.TryToWorld(camera, screen, position.z, out var world))
                position.y = world.y;
        }

        if (touchCount > 0)
        {
            for (int i = 0; !touchOwner.HasValue && i < touchCount; i++)
            {
                var touch = M16WorldPointer.GetTouch(i);
                if (touch.phase != TouchPhase.Began
                    || !M16WorldPointer.CanBeginOnLawn(touch.fingerId, touch.position)
                    || !M16WorldPointer.TryToWorld(camera, touch.position, position.z, out var world))
                    continue;
                touchOwner = touch.fingerId;
                position.y = world.y;
            }
        }
        else if (useMouse)
        {
            if (Input.mousePresent && M16WorldPointer.CanBeginOnLawn(M16WorldPointer.MouseId, Input.mousePosition)
                && M16WorldPointer.TryToWorld(camera, Input.mousePosition, position.z, out var world))
                position.y = world.y;
        }
        else
        {
            position.y += Input.GetAxis("Vertical") * speed * Time.deltaTime;
        }

        position.y = Mathf.Clamp(position.y, minY, 3.5f);
        transform.position = position;

        if (Input.GetKeyDown(KeyCode.Tab))
        {
            useMouse = !useMouse;
            InGameText.Instance?.ShowText(useMouse ? "鼠标控制模式" : "键盘控制模式", 3f, -400f);
        }
    }
}
