using UnityEngine;
using UnityEngine.EventSystems;

namespace NewPVZ.Game.BoardInput
{
    public class BoardInput
    {
        private const float DragThresholdSq = 24f * 24f;

        public Board board;
        [SerializeReference]
        public InputItem inputItem;
        private bool locked;

        private int armedTouchId = -1;
        private Vector2 armedStartPos;
        private bool touchDragged;
        private int multiTouchCancelFrame = -1;

        internal bool IsMultiTouchBlocked => Input.touchCount >= 2 || multiTouchCancelFrame == Time.frameCount;

        public BoardInput(Board board)
        {
            this.board = board;
            inputItem = new Input_None();
        }

        public bool ChangeInputType(InputType inputType, object obj = null)
        {
            if (locked) return false;
            if (inputType != InputType.None && IsMultiTouchBlocked) return false;
            armedTouchId = -1;
            touchDragged = false;

            InputItem next = CreateInputItem(inputType);
            if (!next.Check(obj))
            {
                GameAPP.audioManager?.PlaySound(SoundType.Buzzer, 0.5f);
                return false;
            }

            locked = true;
            try
            {
                inputItem?.OnExit();
                inputItem = next;
                inputItem.OnEnter(obj);
                return true;
            }
            finally
            {
                locked = false;
            }
        }

        internal void ArmTouchDrag(int pointerId, Vector2 startPos)
        {
            if (pointerId < 0 || IsMultiTouchBlocked) return;
            armedTouchId = pointerId;
            armedStartPos = startPos;
            touchDragged = false;
        }

        public void OnUpdate()
        {
            if (inputItem == null) return;

            if (Input.touchCount >= 2)
            {
                multiTouchCancelFrame = Time.frameCount;
                armedTouchId = -1;
                touchDragged = false;
                if (inputItem is not Input_None)
                    inputItem.MouseRightDown(this);
                return;
            }

            if (Input.touchCount > 0)
            {
                if (armedTouchId >= 0)
                {
                    bool found = false;
                    for (int i = 0; i < Input.touchCount; i++)
                    {
                        Touch t = Input.GetTouch(i);
                        if (t.fingerId != armedTouchId) continue;
                        found = true;
                        InputManager.RecordPointerPosition(t.position);
                        if (!touchDragged && (t.position - armedStartPos).sqrMagnitude >= DragThresholdSq)
                            touchDragged = true;

                        inputItem.OnUpdate();

                        if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
                        {
                            bool wasDragged = touchDragged;
                            armedTouchId = -1;
                            touchDragged = false;
                            if (wasDragged && t.phase == TouchPhase.Ended)
                                DispatchTouchRelease(t.position);
                        }
                        return;
                    }

                    if (!found)
                    {
                        armedTouchId = -1;
                        touchDragged = false;
                    }
                }

                Touch primary = Input.GetTouch(0);
                InputManager.RecordPointerPosition(primary.position);
                inputItem.OnUpdate();

                if (primary.phase == TouchPhase.Began && !IsTouchOverUI(primary.fingerId))
                {
                    var glove = inputItem as Input_Glove;
                    bool hadGrabbedPlant = glove?.HasGrabbedPlant == true;
                    inputItem.MouseLeftDown(this);
                    if (!hadGrabbedPlant && glove?.HasGrabbedPlant == true)
                        ArmTouchDrag(primary.fingerId, primary.position);
                }
                return;
            }

            inputItem.OnUpdate();

            if (Input.GetMouseButtonDown(0))
            {
                if (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject())
                    inputItem.MouseLeftDown(this);
            }
            if (Input.GetMouseButtonDown(1))
            {
                inputItem.MouseRightDown(this);
            }
        }

        private void DispatchTouchRelease(Vector2 screenPosition)
        {
            if (inputItem is Input_Planting ip)
                ip.PlaceAtScreenPoint(this, screenPosition);
            else if (inputItem is Input_Planting_zombie ipz)
                ipz.PlaceAtScreenPoint(this, screenPosition);
            else if (inputItem is Input_FusionShortcut ifs)
                ifs.PlaceAtScreenPoint(this, screenPosition);
            else if (inputItem is Input_Tool it)
                it.ClickAt(this, screenPosition);
        }

        private static bool IsTouchOverUI(int fingerId)
        {
            return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(fingerId);
        }

        private static InputItem CreateInputItem(InputType inputType)
        {
            return inputType switch
            {
                InputType.Planting => new Input_Planting(),
                InputType.Planting_zombie => new Input_Planting_zombie(),
                InputType.Shovel => new Input_Shovel(),
                InputType.Glove => new Input_Glove(),
                InputType.Fertilizer => new Input_Fertilizer(),
                InputType.FusionShortcut => new Input_FusionShortcut(),
                _ => new Input_None(),
            };
        }
    }
}
